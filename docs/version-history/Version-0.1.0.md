# Släktforskning – utvecklingsversion 0.1.0

Packa upp paketet i projektroten så att `src` och `scripts` sammanfogas med befintliga kataloger. Befintliga Program.cs och Slaktforskning.csproj ersätts. Form1.cs och Form1.Designer.cs kan ligga kvar tills vidare; de används inte. Säkerhetskopiera egna ändringar före uppackning.

Bygg från src/Slaktforskning med `dotnet build`. Kör därefter scripts/Prepare-TestCollection.ps1 från projektroten med Windows PowerShell. Skriptet verifierar ZIP-filer mot ZIP-SHA256.csv och packar upp till bin/Debug/net10.0-windows/Program. Det skriver inte över befintliga programkataloger. Om en tidigare körning delvis lyckats, flytta undan testkatalogen Program innan en ny körning. Det krävs cirka 7,1 GiB ledigt utrymme för testkopiorna.

Kör `dotnet run --no-build` från src/Slaktforskning.

Versionen innehåller konfigurationsstyrda programkort, illustrationer från godkänd designskiss, ikon, enkel tillgänglighetskontroll och direktstart med korrekt arbetskatalog. Om programmen visar en enkel versionslista. Fullständiga informationsfönster, manualer, inställningar, loggning, integritetskontroll i GUI och kopiering är kommande etapper. Inga databaser ingår. Koden är inte kompilerad eller körtestad i Windows av leverantören.
