# Release 1.0.0

## Projektinformation

| Egenskap | Värde |
|---|---|
| Projekt | Släktforskning |
| Version | 1.0.0 |
| Releasedatum | 2026-12-25 |
| Utvecklare | Mikael Gustafsson |
| Ursprungligt ändamål | Personlig släktforskningssamling |
| Plattform | Windows x64 |
| Ramverk | .NET 10 / Windows Forms |
| SDK | 10.0.405 |
| Distribution | Self-contained |
| Källkodsbaslinje | 161abc3 |

## Releaseinnehåll

| Egenskap | Antal |
|---|---:|
| Släktforskningsprogram | 8 |
| ZIP-säkerhetskopior | 8 |
| Manifestlistade programfiler | 744 |
| Manifestlistade ZIP-arkiv | 8 |
| Manifestlistade filer totalt | 752 |
| Samtliga releasefiler | 774 |
| Underkataloger | 23 |
| Datamängd i byte | 13783043138 |
| Datamängd i GiB | 12,836 |
| Slaktforskning.exe i byte | 116459692 |

## Fysisk leverans

| Egenskap | Värde |
|---|---|
| Tillverkare | Kingston |
| Modell | DataTraveler 3.0 |
| Nominell kapacitet | 128 GB |
| Rapporterad kapacitet i GiB | 115,47 |
| Partitionstabell | MBR |
| Filsystem | NTFS |
| Allokeringsenhet | 4096 byte |
| Volymnamn | Släktforskning |

## Kapacitetstest

| Egenskap | Resultat |
|---|---|
| Testprogram | H2testw v1.4 |
| Total kapacitet | 118239 MiB |
| Testad kapacitet | 118146 MiB |
| Testad andel | 99,92 % |
| Skrivhastighet | 14,1 MiB/s |
| Läshastighet | 78,4 MiB/s |
| Upptäckta datafel | 0 |
| Resultat | Godkänt |

Det mindre utrymme som inte kunde testas
motsvarade reserverat filsystemsutrymme.

## Kopiering till USB

| Egenskap | Resultat |
|---|---|
| Kopieringsverktyg | Robocopy |
| Kopierade filer | 774 |
| Misslyckade kopieringar | 0 |
| Storleksavvikelser | 0 |
| Kopieringstid | 00:16:17 |
| Genomsnittlig skrivhastighet | 14112427 byte/s |
| Returkod | 3 |
| Resultat | Godkänt |

Returkod 3 inkluderade en extra katalog
på destinationen, bedömd som Windows
System Volume Information.

## Oberoende SHA256-verifiering

Verifieringen genomfördes efter återanslutning
av USB-minnet och före slutligt funktionstest.

| Egenskap | Resultat |
|---|---:|
| Kontrollerade filer | 774 |
| Godkända filer | 774 |
| Saknade filer | 0 |
| Storleksavvikelser | 0 |
| SHA256-avvikelser | 0 |
| Läsfel | 0 |
| Verifieringstid | 00:03:14 |

Resultat: 100 % godkända manifestlistade filer.

## Automatiserade tester

| Testområde | Resultat |
|---|---|
| Debug-kompilering | Godkänt |
| Release-kompilering | Godkänt |
| Enhetstester | 102 av 102 |
| Programmanifest, integration | Godkänt |
| ZIP-manifest, integration | Godkänt |
| Samordnad verifiering och avbrytning, integration | Godkänt |

Integrationstesterna genomfördes under projektets
utveckling mot den faktiska externa samlingen.

## Slutligt acceptanstest

Genomfördes under Windows 11 den 25 december 2026.

| ID | Kontroll | Resultat |
|---|---|---|
| AF01 | Windows identifierar USB-minnet | Godkänt |
| AF02 | Korrekt volymnamn | Godkänt |
| AF03 | Start från Utforskaren | Godkänt |
| AF04 | Ingen separat .NET-installation | Godkänt |
| AF05 | Ingen administratörsbehörighet krävs | Godkänt |
| AF06 | Illustrationer visas | Godkänt |
| AF07 | Åtta program tillgängliga | Godkänt |
| AF08 | Version 1.0.0 visas | Godkänt |
| AF09 | Julhälsning visas | Godkänt |
| AF10 | Användarmanual öppnas | Godkänt |
| AF11 | Om programmen | Godkänt |
| AF12 | Hjälpfönster | Godkänt |
| AF13 | Om samlingen | Godkänt |
| AF14 | Sveriges befolkning 1880, start och sökning | Godkänt |
| AF15 | Sveriges befolkning 1890, start och sökning | Godkänt |
| AF16 | Sveriges befolkning 1910, start och sökning | Godkänt |
| AF17 | Sveriges befolkning 1970, start och sökning | Godkänt |
| AF18 | Sveriges befolkning 1980, start och sökning | Godkänt |
| AF19 | Sveriges befolkning 1990, start och sökning | Godkänt |
| AF20 | Sveriges dödbok 1860–2017, start och sökning | Godkänt |
| AF21 | Sveriges dödbok 1901–2013, start och sökning | Godkänt |
| AF22 | Integritetsfönster öppnas | Godkänt |
| AF23 | Kontroll av hela samlingen | Godkänt |
| AF24 | Nio kontrollområden | Godkänt |
| AF25 | 752 godtagbara manifestfiler | Godkänt |
| AF26 | Inga skadade eller saknade filer | Godkänt |
| AG01 | Startmeny som standardanvändare | Godkänt |
| AG02 | Äldre program som standardanvändare | Godkänt |
| AG03 | Integritetskontroll | Godkänt |
| AG04 | Kopieringsfönster | Godkänt |
| AG05 | Lokal kopiering | Godkänt |
| AG06 | Verifierad lokal kopia | Godkänt |
| AG07 | Skrivbordsgenväg | Godkänt |
| AG08 | Funktion utan anslutet USB-minne | Godkänt |

Samtliga 34 test-ID:n godkändes.

Då de åtta programtesten innehöll separata
kontroller för start och sökning uppgick
antalet godkända kontrollmoment till 42.

## Kompletterande releaseautomation

Efter att den fysiska leveransen godkänts
kompletterades repositoryt med:

- Teknisk dokumentation.
- SDK-konfiguration.
- Historisk versionsdokumentation.
- Publiceringsskript.
- Manifestgenerering.
- Oberoende releaseverifiering.
- Test- och underhållsinstruktioner.

De tre nya releaseskripten genomgick 18 godkända
manuella kontrollmoment.

Dessa kompletteringar ändrade inte den
redan verifierade applikationsleveransen.

## Arkiverat kontrollunderlag

Följande filer bevaras separat:

- SHA256-1.0.0.csv
- USB-Copy-1.0.0.log
- USB-Verification-1.0.0.csv
- Manuellt acceptansprotokoll
- Godkänd releasekatalog

## Slutbedömning

Inga blockerande fel identifierades i de genomförda
testerna.

Version 1.0.0 är godkänd för användning och
överlämnande.