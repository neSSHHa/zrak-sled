# Naloga 8: Dogodkovno vodilo (RabbitMQ)

Komponente spletne aplikacije komunicirajo prek RabbitMQ (paket `RabbitMQ.Client`, C# .NET 8). RabbitMQ teče v Dockerju.

- **Spletna** (`http://localhost:5000`): uporabnik izbere ARSO postajo in klikne **Preveri**. Strežnik objavi sporočilo v vrsto `zrak-zahtevki`. Hkrati posluša na vrsti `zrak-rezultati` in rezultat prek Server-Sent Events pošlje v brskalnik, kjer se prikaže brez osveževanja strani.
- **Obdelovalec** (konzola): posluša na vrsti `zrak-zahtevki`, prebere zadnjo meritev postaje z ARSO in rezultat objavi v `zrak-rezultati`.
- **Skupno**: razreda `Zahtevek` in `Rezultat` (sporočila v JSON), imena vrst in branje ARSO.

Uporabljena je privzeta (direct) izmenjava: sporočilo gre z `routingKey` = ime vrste neposredno v vrsto. Obdelovalec ima `prefetch = 1` in sporočilo potrdi (`BasicAck`) šele, ko je obdelano. Če obdelovalec ni zagnan, zahtevki počakajo v vrsti.

## Zagon

```powershell
cd naloga8-vodilo
docker compose up -d
```

V dveh terminalih:

```powershell
cd naloga8-vodilo/Obdelovalec
dotnet run
```

```powershell
cd naloga8-vodilo/Spletna
dotnet run
```

Odpri `http://localhost:5000`. Vrste so vidne tudi na `http://localhost:15672` (guest / guest).
