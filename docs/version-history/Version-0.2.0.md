# Släktforskning 0.2.0

Delta från 0.1.1. Packa upp i projektroten efter säkerhetskopiering eller Git-commit. Befintliga Assets, JSON, testprogram och arkiv behålls. CollectionService innehåller den godkända korrigeringen för enhetsrot (BUG-002).

## Bygg och kör

Stäng startmenyn och de gamla programmen. Kör `dotnet build` i `src/Slaktforskning`. Kör därefter `T:\Slaktforskning.exe` via den befintliga subst-kopplingen till Debug/net10.0-windows. Använd inte den långa utvecklingssökvägen vid test av äldre program (BUG-001).

## Testprotokoll

- V01: Samtliga åtta kort visas och går att starta från T:, inklusive sökning och flera program samtidigt.
- V02: Rundade kort, större bilder, årtal, avdelare, sidhuvud, statusrad och Avsluta längst till höger.
- V03: Muspekare, Tab, Enter/blanksteg och fokusmarkering; prova minsta fönsterstorlek och 125/150 procent bildskärmsskalning.
- V04: Om programmen: välj alla åtta, kontrollera version, datum, status, öppna befintliga manualer. PDF-filer upptäcks i respektive programkatalog.
- V05: Hjälp: öppna programkatalogen; säkerhetskopior och användarmanual är inaktiverade om de saknas. Ingen fellogg ännu är normalt.
- V06: Om samlingen: kontrollera plats och ledigt utrymme. På subst-enheten visas underliggande lagringsutrymme om Windows rapporterar det.
- V07: Flytta och ändra storlek på huvudfönstret, avsluta och starta om. Inställningar sparas under %LOCALAPPDATA%/Slaktforskning/Settings.json.
- V08: Byt tillfälligt namn på en programkatalog när programmen är stängda. Starta menyn och kontrollera att kortet är inaktiverat. Återställ namnet innan nästa test.
- V09: Byt tillfälligt namn på en PNG i testmiljön och verifiera att kortet fortfarande fungerar. Återställ filen.

## Begränsningar

Ingen kompilering eller Windows-körning i leveransmiljön. Layout och DPI behöver praktiskt verifieras. Personlig julhälsning och användarmanual är ännu inte färdigställda. SHA256-kontroller och kopiering i gränssnittet tillkommer i 0.3.0. Inga ändringar i gamla program, arkiv eller JSON-konfiguration. Fel loggas lokalt; inga sökningar eller startstatistik loggas. Sökvägskontrollen är lexikal, inte en säkerhetsgräns mot avsiktligt skapade symboliska länkar.
