using System.IO.Pipes;
using System.Text.Json;
using Skupno;

// Odjemalec: konzolna aplikacija z menijem. Za vsak zahtevek se poveže na
// poimenovano cev strežnika, pošlje JSON in prikaže odgovor.
// Če strežnik ni zagnan, aplikacija ne obvisi in ne pade: večkrat poskusi znova
// in nato izpiše sporočilo, meni pa ostane na voljo.

const int POSKUSI = 3;
const int CAKANJE_MS = 2000; // koliko čakamo na povezavo pri enem poskusu

while (true)
{
    Console.WriteLine();
    Console.WriteLine("=== zrak-sled (poimenovane cevi) ===");
    Console.WriteLine("1 - seznam ARSO postaj");
    Console.WriteLine("2 - meritev izbrane postaje");
    Console.WriteLine("3 - postaje z najslabšim zrakom");
    Console.WriteLine("0 - izhod");
    Console.Write("Izbira: ");
    string? izbira = Console.ReadLine();

    var zahtevek = new Zahtevek();
    switch (izbira)
    {
        case "1":
            zahtevek.Ukaz = "postaje";
            break;
        case "2":
            zahtevek.Ukaz = "meritev";
            Console.Write("Ime postaje (npr. MB Titova): ");
            zahtevek.Postaja = Console.ReadLine() ?? "";
            break;
        case "3":
            zahtevek.Ukaz = "najslabse";
            Console.Write("Onesnaževalo (pm10, pm25, no2, o3): ");
            zahtevek.Onesnazevalo = (Console.ReadLine() ?? "pm10").Trim().ToLower();
            Console.Write("Koliko postaj: ");
            int.TryParse(Console.ReadLine(), out int stevilo);
            zahtevek.Stevilo = stevilo;
            break;
        case "0":
            return;
        default:
            Console.WriteLine("Neznana izbira.");
            continue;
    }

    Odgovor? odgovor = await Poslji(zahtevek);
    if (odgovor != null)
        Prikazi(odgovor);
}

// Pošlje zahtevek po cevi. Vrne null, če strežnik ni dosegljiv.
static async Task<Odgovor?> Poslji(Zahtevek zahtevek)
{
    for (int poskus = 1; poskus <= POSKUSI; poskus++)
    {
        try
        {
            using var cev = new NamedPipeClientStream(".", Cev.IME, PipeDirection.InOut);
            await cev.ConnectAsync(CAKANJE_MS);

            var pisalec = new StreamWriter(cev) { AutoFlush = true };
            var bralec = new StreamReader(cev);

            await pisalec.WriteLineAsync(JsonSerializer.Serialize(zahtevek));

            // strežnik bere ARSO, zato odgovoru damo največ 15 sekund
            var branje = bralec.ReadLineAsync();
            if (await Task.WhenAny(branje, Task.Delay(15000)) != branje)
            {
                Console.WriteLine("Strežnik se ni odzval pravočasno.");
                return null;
            }

            string? vrstica = await branje;
            if (vrstica == null)
            {
                Console.WriteLine("Strežnik je zaprl povezavo brez odgovora.");
                return null;
            }

            return JsonSerializer.Deserialize<Odgovor>(vrstica);
        }
        catch (TimeoutException)
        {
            Console.WriteLine($"Strežnik ni na voljo (poskus {poskus}/{POSKUSI}) ...");
        }
        catch (IOException)
        {
            Console.WriteLine($"Povezava s strežnikom prekinjena (poskus {poskus}/{POSKUSI}) ...");
        }
    }

    Console.WriteLine("Strežnik ni dosegljiv. Zaženi Streznik in poskusi znova.");
    return null;
}

static void Prikazi(Odgovor odgovor)
{
    if (!odgovor.Uspeh)
    {
        Console.WriteLine("Napaka strežnika: " + odgovor.Napaka);
        return;
    }

    Console.WriteLine($"(podatki prebrani z ARSO ob {odgovor.Prebrano})");

    if (odgovor.Postaje.Count > 0)
    {
        Console.WriteLine($"Postaje ({odgovor.Postaje.Count}):");
        foreach (var postaja in odgovor.Postaje)
            Console.WriteLine("  - " + postaja);
    }

    if (odgovor.Meritve.Count > 0)
    {
        Console.WriteLine($"{"Postaja",-22} {"Čas",-17} {"PM10",6} {"PM2,5",6} {"NO2",6} {"O3",6}  Ocena");
        foreach (var m in odgovor.Meritve)
        {
            Console.WriteLine($"{m.Postaja,-22} {m.Cas,-17} {Izpis(m.Pm10),6} {Izpis(m.Pm25),6} {Izpis(m.No2),6} {Izpis(m.O3),6}  {m.Ocena}");
        }
    }
}

static string Izpis(double vrednost)
{
    return vrednost < 0 ? "-" : vrednost.ToString("0");
}
