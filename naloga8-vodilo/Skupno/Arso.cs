using System.Globalization;
using System.Xml.Linq;
using Skupno;

// Branje zadnjih urnih meritev z ARSO (isto kot pri nalogah 5 in 7)
public static class Arso
{
    const string ARSO_XML = "https://www.arso.gov.si/xml/zrak/ones_zrak_urni_podatki_zadnji.xml";
    static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

    public static async Task<List<Meritev>> Preberi()
    {
        string xml = await http.GetStringAsync(ARSO_XML);
        var dokument = XDocument.Parse(xml);

        var meritve = new List<Meritev>();
        foreach (var postaja in dokument.Descendants("postaja"))
        {
            var meritev = new Meritev
            {
                Postaja = postaja.Element("merilno_mesto")?.Value ?? "",
                Cas = postaja.Element("datum_do")?.Value ?? "",
                Pm10 = Stevilo(postaja.Element("pm10")),
                Pm25 = Stevilo(postaja.Element("pm2.5")),
                No2 = Stevilo(postaja.Element("no2")),
                O3 = Stevilo(postaja.Element("o3"))
            };
            meritev.Ocena = Oceni(meritev);
            meritve.Add(meritev);
        }
        return meritve;
    }

    // Groba ocena kakovosti zraka po PM10 in NO2 (meji 50 in 200 µg/m³)
    static string Oceni(Meritev m)
    {
        if (m.Pm10 > 50 || m.No2 > 200)
            return "slaba";
        if (m.Pm10 > 25 || m.No2 > 100)
            return "sprejemljiva";
        return "dobra";
    }

    // Element manjka ali je prazen = ni meritve (-1). "<2" shranim kot 2.
    static double Stevilo(XElement? element)
    {
        if (element == null)
            return -1;

        string besedilo = element.Value.Trim().Replace("<", "");
        if (double.TryParse(besedilo, NumberStyles.Float, CultureInfo.InvariantCulture, out var vrednost))
            return vrednost;
        return -1;
    }
}
