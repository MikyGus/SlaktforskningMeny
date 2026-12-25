# Underhåll och felsökning

## Första åtgärd vid rapporterade problem

1. Kontrollera vilken version av startmenyn som används.
2. Kontrollera Windows-versionen.
3. Kontrollera om samlingen körs från USB eller lokal dator.
4. Kontrollera samlingens sökväg.
5. Genomför applikationens integritetskontroll.
6. Dokumentera eventuella felmeddelanden.

Ändra inte databaser, bibliotek eller programfiler
innan problemet har identifierats.

## Om ett äldre program inte startar

Kontrollera:

- Att den körbara programfilen finns.
- Att obligatoriska underkataloger finns.
- Att programfilerna klarar integritetskontrollen.
- Att sökvägen inte är onödigt lång.
- Att programmet även kan startas utan startmenyn.

Jämför resultatet med en tidigare fungerande samling.

Se KNOWN-ISSUES.md.

## Om integritetskontrollen rapporterar fel

Kontrollera vilken fil som avviker.

Ändrade konfigurationsfiler kan vara normala
om de uttryckligen tillåts i LauncherPrograms.json.

För andra filer krävs undersökning och eventuell
återställning från en tidigare verifierad kopia.

Skapa inte ett nytt referensmanifest enbart för
att få en skadad fil att godkännas.

## Säkerhetskopiering

Följande ska bevaras separat:

- Git-repository.
- Originalarkiv för externa program.
- Verifierad portabel programsamling.
- Senaste godkända release.
- SHA256-manifest.
- Release- och verifieringsrapporter.
- Originalbilder och designmaterial.
- Redigerbart källmaterial för användarmanualen.

En säkerhetskopia bör finnas på en annan fysisk
lagringsenhet än den primära samlingen.

USB-minnet får inte vara den enda kopian av samlingen.

## Uppdatering av programkonfiguration

Programkonfigurationen finns i:

    Configuration/LauncherPrograms.json

Vid ändringar ska följande granskas:

- Program-ID.
- Katalognamn.
- Körbar fil.
- Obligatoriska underkataloger.
- Ändringsbara filer.
- Illustration.
- ZIP-arkiv.

Efter ändringar ska berörda enhetstester,
integrationstester och manuella funktionstester köras.

## Uppdatering av applikationen

1. Utgå från en dokumenterad version i Git.
2. Skapa en utvecklingsgren vid större ändringar.
3. Genomför ändringar.
4. Kompilera och kör automatiserade tester.
5. Kör relevanta integrationstester.
6. Uppdatera versionsnumret i Slaktforskning.csproj.
7. Uppdatera versionshistoriken.
8. Publicera till en ny releasekatalog.
9. Utför manuellt funktionstest.
10. Skapa och verifiera release-manifest.
11. Skapa versionstagg när releasen är godkänd.

En tidigare godkänd release ska inte skrivas över.

## Byte av USB-minne

Använd ett tillförlitligt USB-minne med tillräcklig
lagringskapacitet.

Genomför ett fullständigt kapacitetstest,
exempelvis med H2testw.

Kopiera den verifierade samlingen till USB-minnet.

Mata ut USB-minnet säkert och anslut det igen.

Verifiera samtliga releasefiler med referensmanifestet
innan programmen startas.

Genomför därefter ett funktionstest under Windows.

## Avinstallation

En lokalt kopierad samling kan normalt tas bort
genom att radera den aktuella samlingskatalogen
och tillhörande skrivbordsgenväg.

Kontrollera först om katalogen innehåller egna filer,
resultat eller inställningar som behöver bevaras.

Separata användarinställningar eller filer som äldre
program skapat utanför samlingen kan behöva hanteras
individuellt.
