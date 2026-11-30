# Naloga 7: Poimenovane cevi

Komunikacija med dvema procesoma prek poimenovane cevi (`System.IO.Pipes`) v C# (.NET 8).

- **Streznik** je konzolni proces, ki odpre cev `zrak-sled-cev` (`NamedPipeServerStream`) in v zanki streže odjemalcem. Za vsak zahtevek prebere zadnje urne meritve z ARSO (XML), izračuna oceno kakovosti zraka in vrne odgovor.
- **Odjemalec** je konzolna aplikacija z menijem, ki se prek `NamedPipeClientStream` poveže na strežnik, pošlje zahtevek in rezultat prikaže v tabeli.
- **Skupno/Sporocila.cs** vsebuje razrede `Zahtevek`, `Odgovor` in `Meritev`. Uporabljata ju oba projekta.

## Protokol

Vsako sporočilo je ena vrstica JSON. Odjemalec se za vsak zahtevek na novo poveže, pošlje `Zahtevek` in prebere `Odgovor`.

| Ukaz | Parametri | Odgovor |
|---|---|---|
| `postaje` | – | seznam vseh ARSO postaj |
| `meritev` | `Postaja` | zadnja meritev postaje (PM10, PM2,5, NO2, O3) z oceno |
| `najslabse` | `Onesnazevalo`, `Stevilo` | N postaj z najvišjo vrednostjo izbranega onesnaževala |

Primer:

```json
{"Ukaz":"najslabse","Postaja":"","Onesnazevalo":"pm10","Stevilo":3}
```

`Odgovor` vsebuje `Uspeh`, `Napaka`, `Postaje`, `Meritve` in `Prebrano` (kdaj je strežnik prebral ARSO). Vrednost `-1` pomeni, da postaja tega onesnaževala ne meri. Oceno (`dobra`, `sprejemljiva`, `slaba`) izračuna strežnik iz PM10 in NO2.

## Ko strežnik ni na voljo

- Odjemalec se poskuša povezati 3-krat, vsakič čaka največ 2 sekundi (`ConnectAsync(timeout)`). Nato izpiše, da strežnik ni dosegljiv, meni pa ostane na voljo, zato lahko strežnik zaženeš kasneje in poskusiš znova.
- Na odgovor čaka največ 15 sekund, tako da aplikacija ne obvisi.
- Če se povezava med prenosom prekine (`IOException`), odjemalec poskusi znova.
- Če ARSO ni dosegljiv ali postaja ne obstaja, strežnik ne pade, ampak vrne `Uspeh = false` s sporočilom napake, ki ga odjemalec prikaže.

## Zagon

V dveh terminalih:

```powershell
cd naloga7-cevi/Streznik
dotnet run
```

```powershell
cd naloga7-cevi/Odjemalec
dotnet run
```

Odjemalec lahko zaženeš tudi pred strežnikom. V tem primeru izpiše, da strežnik ni na voljo.
