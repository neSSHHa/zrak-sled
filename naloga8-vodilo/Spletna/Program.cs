using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Skupno;

// Spletna aplikacija:
//  - ob kliku na "Preveri" pošlje sporočilo v vrsto "zrak-zahtevki"
//  - posluša na vrsti "zrak-rezultati" in rezultat prek Server-Sent Events
//    pošlje v brskalnik, brez osveževanja strani

var app = WebApplication.Create(args);
app.UseDefaultFiles();
app.UseStaticFiles();

var tovarna = new ConnectionFactory { HostName = "localhost" };
var povezava = await tovarna.CreateConnectionAsync();
var kanal = await povezava.CreateChannelAsync();

await kanal.QueueDeclareAsync(Vrste.ZAHTEVKI, durable: false, exclusive: false, autoDelete: false);
await kanal.QueueDeclareAsync(Vrste.REZULTATI, durable: false, exclusive: false, autoDelete: false);

// sem pridejo rezultati iz RabbitMQ, od tu jih bere /api/dogodki
var rezultati = Channel.CreateUnbounded<string>();

var poslusalec = new AsyncEventingBasicConsumer(kanal);
poslusalec.ReceivedAsync += async (sender, dogodek) =>
{
    string json = Encoding.UTF8.GetString(dogodek.Body.ToArray());
    Console.WriteLine("rezultat: " + json);
    await rezultati.Writer.WriteAsync(json);
};
await kanal.BasicConsumeAsync(Vrste.REZULTATI, autoAck: true, consumer: poslusalec);

// seznam postaj za izbiro na strani
app.MapGet("/api/postaje", async () =>
{
    var meritve = await Arso.Preberi();
    return meritve.Select(m => m.Postaja).Distinct().ToList();
});

// klik na "Preveri": sporočilo gre v vrsto, odgovor pride kasneje prek /api/dogodki
app.MapPost("/api/preveri", async (Zahtevek zahtevek) =>
{
    zahtevek.Id = Guid.NewGuid().ToString("N")[..8];

    byte[] telo = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(zahtevek));
    await kanal.BasicPublishAsync(exchange: "", routingKey: Vrste.ZAHTEVKI, body: telo);

    Console.WriteLine("poslan zahtevek za " + zahtevek.Postaja);
    return zahtevek;
});

// Server-Sent Events: stran tu čaka na rezultate
app.MapGet("/api/dogodki", async (HttpContext http) =>
{
    http.Response.ContentType = "text/event-stream";
    try
    {
        await foreach (var json in rezultati.Reader.ReadAllAsync(http.RequestAborted))
        {
            await http.Response.WriteAsync("data: " + json + "\n\n");
            await http.Response.Body.FlushAsync();
        }
    }
    catch (OperationCanceledException)
    {
        // uporabnik je zaprl stran
    }
});

app.Run("http://localhost:5000");
