namespace Skupno;

// Sporočila, ki potujejo po poimenovani cevi (vsako kot ena vrstica JSON).
// Datoteko uporabljata oba projekta (Streznik in Odjemalec).

public static class Cev
{
    public const string IME = "zrak-sled-cev";
}

// Odjemalec -> strežnik
public class Zahtevek
{
    public string Ukaz { get; set; } = "";          // "postaje", "meritev" ali "najslabse"
    public string Postaja { get; set; } = "";       // za ukaz "meritev"
    public string Onesnazevalo { get; set; } = "";  // za ukaz "najslabse": pm10, pm25, no2, o3
    public int Stevilo { get; set; }                // za ukaz "najslabse": koliko postaj
}

// Strežnik -> odjemalec
public class Odgovor
{
    public bool Uspeh { get; set; }
    public string Napaka { get; set; } = "";
    public List<string> Postaje { get; set; } = new();
    public List<Meritev> Meritve { get; set; } = new();
    public string Prebrano { get; set; } = "";      // kdaj je strežnik prebral ARSO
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
    public string Ocena { get; set; } = "";         // dobra / sprejemljiva / slaba (izračuna strežnik)
}
