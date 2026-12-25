# Kända begränsningar och kompatibilitetsproblem

## 1. Långa sökvägar

Flera äldre släktforskningsprogram har uppvisat problem
när de startats från långa katalogstrukturer.

Observerade symptom under projektets utveckling:

- Access violation.
- Out of system resources.
- Out of memory.
- Grafiska problem vid upprepade sökningar.

Problemen kunde även uppstå när programmen startades
utan den egna startmenyn.

### Verifierad lösning

En kortare sökväg löste problemen för de program
som undersöktes under felsökningen.

En enhetsbeteckning skapad med SUBST användes
under utvecklingen för att förkorta sökvägen.

Exempel på lämpliga placeringar:

    E:\
    T:\
    C:\Slaktforskning
    D:\Slaktforskning

Den färdiga USB-distributionen placeras därför
direkt i USB-minnets rot.

Vid framtida kompatibilitetsproblem bör sökvägens
längd kontrolleras innan programfiler ändras.

## 2. Ändringsbara konfigurationsfiler

Äldre program kan skriva till sina INI-filer.

Därför kan dessa filer avvika från de ursprungliga
SHA256-värdena efter normal användning.

Tillåtna ändringsbara filer definieras individuellt
i LauncherPrograms.json genom mutableFiles.

Ändringar i andra filer ska inte automatiskt betraktas
som godtagbara.

## 3. Standardanvändare och lokal kopiering

Applikationen har verifierats under Windows 11
med standardanvändarkonto.

En standardanvändare kan dock sakna skrivbehörighet
för vissa lokala kataloger.

Om den föreslagna destinationen inte är skrivbar
ska en annan skrivbar destination väljas.

Startmenyn behöver normalt inte köras som administratör.

## 4. SUBST-enheter

En SUBST-enhet kan representera en katalog på en
annan fysisk enhet.

Olika enhetsbokstäver betyder därför inte nödvändigtvis
att två kataloger är oberoende av varandra.

Destinationsvalidering och sökvägsupplösning
ska bevaras vid framtida ändringar av kopieringsfunktionen.

## 5. Svenska tecken i PowerShell

Äldre Windows PowerShell kan visa felaktiga svenska
tecken vid läsning av UTF-8-kodade filer utan att
filerna faktiskt är skadade.

Exempel:

    SlÃ¤ktforskning

Kontrollera filen med uttrycklig UTF-8-kodning:

```powershell
Get-Content .\Configuration\LauncherPrograms.json -Encoding UTF8
```

Ändra inte programmets JSON-konfiguration enbart
på grund av felaktig visning i PowerShell.

## 6. Externa program

De äldre släktforskningsprogrammen underhålls
inte som en del av detta repository.

Framtida Windows-versioner kan påverka deras
kompatibilitet även om startmenyn fungerar korrekt.

## 7. Status för version 1.0.0

Inga blockerande fel identifierades i de genomförda
slutliga acceptanstesterna.

Detta innebär inte att alla framtida Windows-versioner,
maskinvarukonfigurationer eller användningsfall
har verifierats.