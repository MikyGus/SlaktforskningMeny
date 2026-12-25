# Applikationsarkitektur

## Översikt

Släktforskning är en Windows Forms-applikation
som fungerar som gemensam start- och administrationsmeny
för en samling äldre släktforskningsprogram.

Applikationen ersätter eller modifierar inte de externa
programmens interna sökfunktioner eller databasformat.

## Arkitektur

```mermaid
flowchart TD
    A[Användare] --> B[Windows Forms]
    B --> C[Programkonfiguration]
    B --> D[Programstart]
    B --> E[Integritetskontroll]
    B --> F[Lokal kopiering]
    C --> G[LauncherPrograms.json]
    D --> H[Externa program]
    E --> I[SHA256-manifest]
    F --> J[Verifierad lokal samling]
    H --> K[Släktforskningsdatabaser]
    E --> L[ZIP-säkerhetskopior]
```

## Katalogstruktur

| Katalog | Ansvar |
|---|---|
| Assets | Logotyp, illustrationer och ikon |
| Configuration | JSON-baserad programkonfiguration |
| Controls | Anpassade grafiska kontroller |
| Forms | Fönster och användarinteraktion |
| Models | Datamodeller, tillstånd och resultat |
| Services | Applikationens funktionella tjänster |
| Theme | Gemensam designprofil |
| tests | Automatiserade tester |

## Användargränssnitt

### MainForm

Applikationens huvudsakliga startmeny.

Visar släktforskningsprogram, tillgänglighet,
programkategorier och navigering till övriga funktioner.

### HeritageButton

Anpassad grafisk kontroll för programmen
som visas i startmenyn.

### InfoForms

Informationsfönster för programinformation,
hjälp och information om samlingen.

### IntegrityForm

Användargränssnitt för integritetskontroll.

Visar kontrollområden, aktuell fil,
förloppsinformation och verifieringsresultat.

### CollectionCopyForm

Användargränssnitt för lokal kopiering.

Hanterar val av destination, validering,
kopieringsförlopp, avbrytning och slutresultat.

## Tjänster

| Tjänst | Funktion |
|---|---|
| CollectionService | Hantering av programsamlingen |
| ManifestReader | Läsning av manifestfiler |
| ManifestVerificationService | Verifiering mot filmanifest |
| ArchiveVerificationService | Verifiering av ZIP-arkiv |
| CollectionVerificationService | Samordnad verifiering av samlingen |
| CollectionCopyPlanner | Planering av lokal kopiering |
| CollectionCopyService | Kopiering och verifiering |
| CopyDestinationValidator | Validering av målkatalog |
| WindowsPathResolver | Hantering av Windows-sökvägar |
| DesktopShortcutService | Skapande av skrivbordsgenvägar |
| LocalState | Hantering av lokala applikationsinställningar |

## Programkonfiguration

Programkonfigurationen finns i källkoden under:

    Configuration/LauncherPrograms.json

Vid kompilering och publicering placeras den som:

    LauncherPrograms.json

Konfigurationen använder relativa sökvägar
och innehåller bland annat:

- Programidentifierare.
- Programnamn.
- Programversion.
- Katalog.
- Körbar programfil.
- Obligatoriska underkataloger.
- Ändringsbara konfigurationsfiler.
- Illustration.
- Ursprungligt ZIP-arkiv.

Konfigurationen ska lagras med UTF-8-kodning.

## Integritetskontroll

Integritetskontrollen använder SHA256.

Programfiler verifieras mot respektive programs
SHA256SUMS.csv.

ZIP-arkiv verifieras mot ZIP-SHA256.csv.

Konfigurationsfiler som uttryckligen markerats
som ändringsbara hanteras separat från oföränderliga
program- och databasfiler.

Saknade, skadade och oläsbara filer ska rapporteras.

Verifiering kan omfatta:

- Programfiler.
- Säkerhetskopior.
- Hela samlingen.

## Lokal kopiering

Kopieringsfunktionen ska:

1. Planera vilka filer som ska kopieras.
2. Validera destinationen.
3. Förhindra överlappande käll- och målkataloger.
4. Förhindra överskrivning av befintlig destination.
5. Kopiera filer till en tillfällig målkatalog.
6. Verifiera kopierade filer.
7. Utföra slutlig manifestverifiering.
8. Färdigställa målkatalogen.
9. Vid behov skapa en skrivbordsgenväg.

Säker avbrytning ska förhindra att en ofullständig
samling presenteras som en lyckad kopiering.

## Distribution

Startmenyn publiceras som en självständig
Windows x64-applikation med inkluderad .NET-runtime.

Konfiguration, illustrationer, manual och externa
släktforskningsprogram finns separat från den
körbara startmenyn.

Se BUILD.md och DEPLOYMENT.md.