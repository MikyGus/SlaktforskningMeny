# Distribution av släktforskningssamlingen

## Förutsättningar

En komplett distribution består av startmenyn,
grafiska resurser, programkonfiguration,
användarmanual, externa program och säkerhetskopior.

De externa programmen måste hämtas från en separat
verifierad samling.

Repositoryt innehåller inte dessa program och databaser.

## Steg 1 – Kompilera och testa

Följ instruktionerna i BUILD.md.

Samtliga relevanta automatiserade tester ska godkännas
innan en release färdigställs.

## Steg 2 – Publicera startmenyn

Kör från repositoryts rot:

```powershell
.\scripts\Publish-Release.ps1 `
    -OutputDirectory "D:\SF-Release\1.0.0"
```

Destinationen måste vara ny.

## Steg 3 – Tillför externa program

Nedan används T:\ som exempel på en redan förberedd
och verifierad portabel programsamling.

Kontrollera att rätt källa och destination används.

```powershell
$release = "D:\SF-Release\1.0.0"

robocopy "T:\Program" "$release\Program" `
    /E /COPY:DAT /DCOPY:DAT /R:2 /W:2 /XJ

if ($LASTEXITCODE -ge 8) {
    throw "Program copy failed."
}

robocopy "T:\Säkerhetskopior" "$release\Säkerhetskopior" `
    /E /COPY:DAT /DCOPY:DAT /R:2 /W:2 /XJ

if ($LASTEXITCODE -ge 8) {
    throw "Archive copy failed."
}
```

Kontrollera Robocopys sammanfattning och eventuella
avvikelser även vid returkoder under 8.

## Steg 4 – Kontrollera distributionsstrukturen

    Samling/
    ├── Assets/
    ├── Program/
    ├── Säkerhetskopior/
    ├── LauncherPrograms.json
    ├── Läs mig.pdf
    └── Slaktforskning.exe

## Steg 5 – Funktionstest

Starta applikationen från releasekatalogen.

Kontrollera:

- Samtliga program är tillgängliga.
- Programstart och sökning fungerar.
- Illustrationer visas.
- Manualen öppnas.
- Integritetskontrollen godkänner samlingen.
- Korrekt versionsnummer visas.

Stäng därefter samtliga program.

## Steg 6 – Skapa referensmanifest

```powershell
.\scripts\New-ReleaseManifest.ps1 `
    -Root "D:\SF-Release\1.0.0" `
    -Manifest "D:\SF-Release\SHA256-1.0.0.csv"
```

Referensmanifestet ska sparas utanför releasekatalogen.

## Steg 7 – Förbered USB-minnet

Identifiera USB-minnet och kontrollera dess kapacitet.

Säkerhetskopiera eventuellt befintligt innehåll före
formatering.

För version 1.0.0 användes NTFS med MBR.

Genomför fullständigt kapacitetstest med H2testw.
Alla skrivna data ska kunna läsas tillbaka utan fel.

Ta endast bort H2testw-testfilerna när testet
har godkänts.

## Steg 8 – Kopiera till USB-minnet

Exempel där USB-minnet har enhetsbokstaven E:.

Kontrollera alltid enhetsbokstaven före kopiering.

```powershell
robocopy "D:\SF-Release\1.0.0" "E:\" `
    /E /COPY:DAT /DCOPY:DAT /R:2 /W:2 /XJ /NP `
    /TEE /LOG:"D:\SF-Release\USB-Copy-1.0.0.log"

if ($LASTEXITCODE -ge 8) {
    throw "USB copy failed."
}
```

Använd inte /MIR om befintliga filer på destinationen
ska bevaras.

## Steg 9 – Oberoende verifiering

Mata ut USB-minnet säkert och anslut det igen.

Kontrollera enhetsbokstaven.

```powershell
.\scripts\Test-ReleaseManifest.ps1 `
    -Root "E:\" `
    -Manifest "D:\SF-Release\SHA256-1.0.0.csv" `
    -ExpectedCount 774 `
    -Report "D:\SF-Release\USB-Verification-1.0.0.csv"
```

Antalet 774 gäller release 1.0.0.

Framtida versioner kan innehålla ett annat antal filer.

Samtliga manifestlistade filer ska godkännas.

## Steg 10 – Slutligt acceptanstest

Testa startmenyn på en annan Windows-dator,
helst med ett vanligt standardanvändarkonto.

Kontrollera även:

- Att separat .NET-installation inte krävs.
- Att samtliga äldre program fungerar.
- Att sökfunktioner fungerar.
- Att lokal kopiering fungerar.
- Att den lokala samlingen fungerar efter
  att USB-minnet kopplats bort.

Se TESTING.md.

## Steg 11 – Arkivering

Bevara originalreleasen, referensmanifestet,
kopieringsloggen och verifieringsrapporten.

Dokumentera resultatet i versionshistoriken.

Skapa Git-tagg först när releasen är godkänd.