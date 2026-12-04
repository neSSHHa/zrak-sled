using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Skupno;

// Obdelovalec: posluša na vrsti "zrak-zahtevki". Ko pride zahtevek, prebere
// meritev postaje z ARSO in rezultat pošlje v vrsto "zrak-rezultati".

var tovarna = new ConnectionFactory { HostName = "localhost" }; // guest / guest
using var povezava = await tovarna.CreateConnectionAsync();
using var kanal = await povezava.CreateChannelAsync();

await kanal.QueueDeclareAsync(Vrste.ZAHTEVKI, durable: false, exclusive: false, autoDelete: false);
await kanal.QueueDeclareAsync(Vrste.REZULTATI, durable: false, exclusive: false, autoDelete: false);

// prefetch = 1: novo sporočilo dobimo šele, ko potrdimo prejšnje
await kanal.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);

var poslusalec = new AsyncEventingBasicConsumer(kanal);
poslusalec.ReceivedAsync += async (sender, dogodek) =>
{
    string json = Encoding.UTF8.GetString(dogodek.Body.ToArray());
    Console.WriteLine("prejel: " + json);

    var zahtevek = JsonSerializer.Deserialize<Zahtevek>(json)!;
    Rezultat rezultat = await Obdelaj(zahtevek);

    byte[] telo = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(rezultat));
    await kanal.BasicPublishAsync(exchange: "", routingKey: Vrste.REZULTATI, body: telo);
    Console.WriteLine("poslal rezultat za " + zahtevek.Postaja);

    // potrdimo, da je sporočilo obdelano
    await kanal.BasicAckAsync(dogodek.DeliveryTag, multiple: false);
};

await kanal.BasicConsumeAsync(Vrste.ZAHTEVKI, autoAck: false, consumer: poslusalec);

Console.WriteLine("Obdelovalec posluša na vrsti " + Vrste.ZAHTEVKI + ". Enter za izhod.");
Console.ReadLine();

static async Task<Rezultat> Obdelaj(Zahtevek zahtevek)
{
    var rezultat = new Rezultat { Id = zahtevek.Id, Postaja = zahtevek.Postaja };

    try
    {
        var meritve = await Arso.Preberi();
        rezultat.Meritev = meritve.FirstOrDefault(m => m.Postaja == zahtevek.Postaja);
        rezultat.Uspeh = rezultat.Meritev != null;
        if (!rezultat.Uspeh)
            rezultat.Napaka = "Postaja ne obstaja.";
    }
    catch (Exception napaka)
    {
        rezultat.Napaka = "ARSO ni dosegljiv: " + napaka.Message;
    }

    return rezultat;
}
