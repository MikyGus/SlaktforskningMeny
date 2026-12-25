# Testning och kvalitetssäkring

## Teststrategi

Projektet använder en kombination av:

- Automatiserade enhetstester.
- Integrationstester.
- Manuella grafiska funktionstester.
- Kompatibilitetstester.
- Regressionstester.
- Negativa tester.
- Oberoende SHA256-verifiering.
- Test av fysisk lagringsenhet.

Automatiserade tester använder MSTest.

## Enhetstester

Testprojekt:

    tests/Slaktforskning.Tests/

Kör enhetstester:

```powershell
dotnet test .\tests\Slaktforskning.Tests\Slaktforskning.Tests.csproj `
    --filter "TestCategory!=Integration"
```

## Release-testning

```powershell
dotnet build .\tests\Slaktforskning.Tests\Slaktforskning.Tests.csproj `
    --no-incremental `
    --configuration Release

dotnet test .\tests\Slaktforskning.Tests\Slaktforskning.Tests.csproj `
    --no-build `
    --configuration Release `
    --filter "TestCategory!=Integration"
```

Version 1.0.0 hade 102 godkända enhetstester.

## Integrationstester

Integrationstester kräver tillgång till en
förberedd extern programsamling.

Exempel på miljövariabler:

```powershell
$env:SLAKTFORSKNING_TEST_ROOT = "T:\"

$env:SLAKTFORSKNING_TEST_ARCHIVES = "T:\Säkerhetskopior"

$env:SLAKTFORSKNING_TEST_ARCHIVE_MANIFEST = `
    "T:\Säkerhetskopior\ZIP-SHA256.csv"
```

Kör integrationstester:

```powershell
dotnet test .\tests\Slaktforskning.Tests\Slaktforskning.Tests.csproj `
    --filter "TestCategory=Integration" `
    --logger "console;verbosity=detailed"
```

Rensa miljövariablerna efter genomfört test:

```powershell
Remove-Item Env:\SLAKTFORSKNING_TEST_ROOT `
    -ErrorAction SilentlyContinue

Remove-Item Env:\SLAKTFORSKNING_TEST_ARCHIVES `
    -ErrorAction SilentlyContinue

Remove-Item Env:\SLAKTFORSKNING_TEST_ARCHIVE_MANIFEST `
    -ErrorAction SilentlyContinue
```

## Manuell regressionstestning

Samtliga externa program ska kunna:

- Startas från startmenyn.
- Genomföra en sökning.
- Genomföra efterföljande sökningar.
- Presentera sökresultat korrekt.
- Avslutas utan att startmenyn avslutas.

Flera program ska även kunna köras samtidigt.

## Grafiska tester

Kontrollera:

- Illustrationer och logotyp.
- Ändring av fönsterstorlek.
- Läsbarhet och textklippning.
- Musnavigering.
- Tab och Enter.
- Pilnavigation.
- Informationsfönster.
- Escape och stängningsknappar.
- Förloppsindikatorer.
- Korrekt versionsnummer.

## Integritetskontroll

Kontrollera separat:

1. Programfiler.
2. ZIP-säkerhetskopior.
3. Hela samlingen.

Version 1.0.0 omfattar:

| Kontrollområde | Antal |
|---|---:|
| Externa program | 8 |
| Manifestlistade programfiler | 744 |
| Manifestlistade ZIP-arkiv | 8 |
| Totalt manifestlistade filer | 752 |

Ändringsbara konfigurationsfiler får endast
accepteras enligt programkonfigurationen.

## Lokal kopiering

Kontrollera:

- Giltig destination.
- Befintlig destination.
- Destination inom källsamlingen.
- Överlappning via olika enhetsbokstäver.
- Tillgängligt lagringsutrymme.
- Kopiering och verifiering.
- Säker avbrytning.
- Skapande av skrivbordsgenväg.
- Funktion utan ansluten källsamling.

## Releaseskript

Följande skript kontrollerades manuellt den
25 december 2026:

- Publish-Release.ps1
- New-ReleaseManifest.ps1
- Test-ReleaseManifest.ps1

| ID | Kontroll | Resultat |
|---|---|---|
| DOC-C01 | Skapa manifest | Godkänt |
| DOC-C02 | Relativa sökvägar | Godkänt |
| DOC-C03 | Filstorlekar | Godkänt |
| DOC-C04 | SHA256 | Godkänt |
| DOC-C05 | Giltig samling | Godkänt |
| DOC-C06 | Verifieringsrapport | Godkänt |
| DOC-C07 | Hashavvikelse | Godkänt |
| DOC-C08 | Storleksavvikelse | Godkänt |
| DOC-C09 | Saknad fil | Godkänt |
| DOC-C10 | Felrapportering | Godkänt |
| DOC-C11 | Skydd av befintligt manifest | Godkänt |
| DOC-C12 | Avvisa manifest inom källan | Godkänt |
| DOC-C13 | Felaktigt filantal | Godkänt |
| DOC-C14 | Skydd av befintlig rapport | Godkänt |
| DOC-C15 | Ogiltig relativ sökväg | Godkänt |
| DOC-C16 | Publicering | Godkänt |
| DOC-C17 | Publiceringsresurser | Godkänt |
| DOC-C18 | Skydd av befintlig publicering | Godkänt |

Totalt: 18 av 18 godkända kontrollmoment.

Skripten är avsedda att vara kompatibla med
Windows PowerShell 5.1 och PowerShell 7.

Det manuella testet omfattar den Windows-miljö
som användes vid projektets avslut.
Separat testning under båda PowerShell-versionerna
är inte dokumenterad.

Prepare-TestCollection.ps1 har anpassats till sin
nya placering i repositoryt, men en ny fullständig
arkivextraktion efter denna flytt har inte dokumenterats.

## Slutligt acceptanstest

Genomförs på en Windows-dator utanför den
ordinarie utvecklingsmiljön.

Kontrollera även användning med ett vanligt
standardanvändarkonto.

Resultatet dokumenteras i versionshistoriken.