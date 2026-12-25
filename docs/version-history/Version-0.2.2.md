# Version 0.2.2

Delta ovanpå 0.2.0/0.2.1. Stäng startmenyn innan uppdatering.

- BUG-003: DesignerSerializationVisibility.Hidden för Artwork och Subtitle.
- Mjuk övergång från mörkblått till landskapsbild.
- Bredare navigeringsknappar och mindre invändig marginal.
- Pilnavigation efter programkortens position, utan radbrytning vid vänster/höger. Tab och Enter oförändrade.
- Stäng separat längst ned till höger i informationsfönstren, Escape stänger.
- Utforskaren öppnas explicit. SUBST-sökvägar översätts till underliggande katalog för just Utforskaren, inte vid programstart.
- Versionsnummer hämtas från assembly.

Bygg med dotnet build och starta via T:\Slaktforskning.exe. Testa även vid 125/150 procent DPI. Ingen ompackning av program behövs. Koden är inte byggtestad i Windows.
