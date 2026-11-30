using System.IO.Pipes;
using System.Text.Json;
using Skupno;

// Strežniški proces: odpre poimenovano cev in v zanki streže odjemalcem.
// Vsak odjemalec pošlje en zahtevek (vrstica JSON) in dobi en odgovor (vrstica JSON).

Console.WriteLine($"Strežnik zrak-sled posluša na cevi '{Cev.IME}' (Ctrl+C za izhod) ...");

while (true)
{
    using var cev = new NamedPipeServerStream(Cev.IME, PipeDirection.InOut, 1);

    // čakamo, da se odjemalec poveže
    await cev.WaitForConnectionAsync();

    try
    {
        var bralec = new StreamReader(cev);
        var pisalec = new StreamWriter(cev) { AutoFlush = true };

        string? vrstica = await bralec.ReadLineAsync();
        if (vrstica == null)
            continue; // odjemalec se je odklopil brez zahtevka

        var zahtevek = JsonSerializer.Deserialize<Zahtevek>(vrstica);
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] zahtevek: {vrstica}");

        Odgovor odgovor = await Obdelaj(zahtevek);

        await pisalec.WriteLineAsync(JsonSerializer.Serialize(odgovor));
        if (OperatingSystem.IsWindows())
            cev.WaitForPipeDrain(); // počakamo, da odjemalec prebere odgovor, preden zapremo cev
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] odgovor poslan (uspeh: {odgovor.Uspeh})");
    }
    catch (IOException)
    {
        Console.WriteLine("Odjemalec je prekinil povezavo.");
    }
    catch (JsonException)
    {
        Console.WriteLine("Neveljaven zahtevek (ni JSON).");
    }
}

static async Task<Odgovor> Obdelaj(Zahtevek? zahtevek)
{
    var odgovor = new Odgovor { Prebrano = DateTime.Now.ToString("HH:mm:ss") };

    if (zahtevek == null)
    {
        odgovor.Napaka = "Prazen zahtevek.";
        return odgovor;
    }

    List<Meritev> meritve;
    try
    {
        meritve = await Arso.Preberi();
    }
    catch (Exception napaka)
    {
        odgovor.Napaka = "ARSO ni dosegljiv: " + napaka.Message;
        return odgovor;
    }

    switch (zahtevek.Ukaz)
    {
        case "postaje":
            odgovor.Postaje = meritve.Select(m => m.Postaja).Distinct().ToList();
            odgovor.Uspeh = true;
            break;

        case "meritev":
            var meritev = meritve.FirstOrDefault(m => m.Postaja.Equals(zahtevek.Postaja, StringComparison.OrdinalIgnoreCase));
            if (meritev == null)
            {
                odgovor.Napaka = $"Postaja '{zahtevek.Postaja}' ne obstaja.";
            }
            else
            {
                odgovor.Meritve.Add(meritev);
                odgovor.Uspeh = true;
            }
            break;

        case "najslabse":
            int stevilo = zahtevek.Stevilo > 0 ? zahtevek.Stevilo : 5;
            odgovor.Meritve = meritve
                .Where(m => Vrednost(m, zahtevek.Onesnazevalo) >= 0) // brez postaj, ki tega ne merijo
                .OrderByDescending(m => Vrednost(m, zahtevek.Onesnazevalo))
                .Take(stevilo)
                .ToList();
            odgovor.Uspeh = true;
            break;

        default:
            odgovor.Napaka = $"Neznan ukaz '{zahtevek.Ukaz}'.";
            break;
    }

    return odgovor;
}

static double Vrednost(Meritev m, string onesnazevalo)
{
    switch (onesnazevalo)
    {
        case "pm10": return m.Pm10;
        case "pm25": return m.Pm25;
        case "no2": return m.No2;
        case "o3": return m.O3;
        default: return m.Pm10;
    }
}
