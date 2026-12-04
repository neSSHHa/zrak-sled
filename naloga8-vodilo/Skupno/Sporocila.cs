namespace Skupno;

// Sporočila, ki potujejo po RabbitMQ (vsako kot JSON).
// Datoteko uporabljata oba projekta (Spletna in Obdelovalec).

public static class Vrste
{
    public const string ZAHTEVKI = "zrak-zahtevki";     // Spletna -> Obdelovalec
    public const string REZULTATI = "zrak-rezultati";   // Obdelovalec -> Spletna
}

// Dogodek ob kliku na gumb "Preveri" na spletni strani
public class Zahtevek
{
    public string Id { get; set; } = "";
    public string Postaja { get; set; } = "";
}

// Rezultat, ki ga obdelovalec pošlje nazaj
public class Rezultat
{
    public string Id { get; set; } = "";
    public string Postaja { get; set; } = "";
    public bool Uspeh { get; set; }
    public string Napaka { get; set; } = "";
    public Meritev? Meritev { get; set; }
}

// Meritev ene ARSO postaje, vrednosti v µg/m³ (-1 = postaja tega ne meri)
public class Meritev
{
    public string Postaja { get; set; } = "";
    public string Cas { get; set; } = "";
    public double Pm10 { get; set; }
    public double Pm25 { get; set; }
    public double No2 { get; set; }
    public double O3 { get; set; }
    public string Ocena { get; set; } = "";     // dobra / sprejemljiva / slaba
}
