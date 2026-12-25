# Släktforskning

En Windows-baserad startmeny för en portabel samling
av äldre svenska släktforskningsprogram.

Projektet utvecklades av Mikael Gustafsson under
december 2026, ursprungligen som en personlig
julklapp till hans far Olle.

## Funktioner

- Gemensam grafisk startmeny.
- Stöd för åtta släktforskningsprogram.
- Kontroll av programmens tillgänglighet.
- Start direkt från USB-minne eller lokal katalog.
- Integritetskontroll med SHA256.
- Verifiering av säkerhetskopior.
- Säker kopiering av samlingen till lokal lagring.
- Verifiering av kopierade filer.
- Frivillig skrivbordsgenväg.
- Förloppsindikatorer och säker avbrytning.
- Svensk illustrerad användarmanual.

## Program som stöds

### Sveriges befolkning

- Sveriges befolkning 1880
- Sveriges befolkning 1890
- Sveriges befolkning 1910
- Sveriges befolkning 1970
- Sveriges befolkning 1980
- Sveriges befolkning 1990

### Sveriges dödbok

- Sveriges dödbok 1860–2017
- Sveriges dödbok 1901–2013

## Systemkrav

Den färdigpublicerade applikationen är avsedd för
Windows x64 och innehåller sin egen .NET-runtime.

Ingen separat installation av Visual Studio eller
.NET SDK krävs för slutanvändaren.

Version 1.0.0 har verifierats under Windows 10
och Windows 11.

## Teknisk plattform

- C#
- .NET 10
- Windows Forms
- MSTest
- PowerShell
- SHA256
- JSON-baserad programkonfiguration

## Kompilering

Kompilera applikationen från repositoryts rot:

    dotnet build .\Slaktforskning.csproj

Kör automatiserade enhetstester:

    dotnet test .\tests\Slaktforskning.Tests\Slaktforskning.Tests.csproj --filter "TestCategory!=Integration"

## Repositoryts innehåll

    Assets/           Grafiska resurser
    Configuration/    Programkonfiguration
    Controls/         Anpassade Windows Forms-kontroller
    Forms/            Applikationens fönster
    Models/           Datamodeller och resultattyper
    Services/         Tjänster för applikationens funktionalitet
    Theme/            Färgpalett och designprofil
    docs/             Teknisk dokumentation
    scripts/          PowerShell-skript
    tests/            Automatiserade tester

## Externa program

Repositoryt innehåller startmenyn och dess tillhörande
resurser, men inte de externa släktforskningsprogrammen,
deras databaser eller ursprungliga ZIP-arkiv.

Dessa måste tillhandahållas separat med erforderliga
användnings- och distributionsrättigheter.

## Kompatibilitet

Vissa äldre släktforskningsprogram kan få problem
med långa katalog- och filsökvägar.

En kort sökväg nära enhetsroten rekommenderas.

## Version 1.0.0

Första fullständiga release: 25 december 2026.

Versionen har genomgått:

- 102 godkända automatiserade enhetstester.
- Integrationstester mot den faktiska samlingen.
- Oberoende SHA256-verifiering av 774 releasefiler.
- Fullständigt kapacitetstest av leveransens USB-minne.
- 42 godkända slutliga manuella kontrollmoment.
- Funktionstest under Windows 11 som standardanvändare.
- Verifierad lokal kopiering.

## Dokumentation

Se katalogen `docs` för tekniska instruktioner.

Slutanvändarens svenska användarmanual finns i
`Läs mig.pdf`.

## Licens

Startmenyns egen källkod licensieras under MIT License.

Se `LICENSE.txt` för licensvillkoren.

Externa släktforskningsprogram, databaser, bibliotek
och annat tredjepartsmaterial omfattas inte automatiskt
av projektets MIT-licens.

Se `docs/THIRD-PARTY.md` för ytterligare information.