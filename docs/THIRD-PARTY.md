# Externa program och komponenter

## Projektets egen applikation

Släktforskning är en egenutvecklad startmeny.

Projektets egen källkod licensieras enligt MIT License.

Se LICENSE.txt.

## Externa släktforskningsprogram

Startmenyn stöder följande externa program:

| Program | Version |
|---|---|
| Sveriges befolkning 1880 | 1.00 |
| Sveriges befolkning 1890 | 1.04 |
| Sveriges befolkning 1910 | 1.00 |
| Sveriges befolkning 1970 | 1.04 |
| Sveriges befolkning 1980 | 1.02 |
| Sveriges befolkning 1990 | 1.00 |
| Sveriges dödbok 1860–2017 | 7.20 |
| Sveriges dödbok 1901–2013 | 6.00 |

Versionsuppgifterna ovan motsvarar konfigurationen
för version 1.0.0 av startmenyn.

De externa programmen och tillhörande databaser
är separata från startmenyns egen källkod.

## Externa programbibliotek

De äldre programmen använder bland annat
bundlade LEADTOOLS-bibliotek.

Biblioteken har inte utvecklats inom detta projekt.

Deras respektive licensvillkor ska respekteras.

## Microsoft .NET

Startmenyn använder Microsoft .NET 10
och Windows Forms.

Den färdiga självständiga distributionen inkluderar
de runtime-komponenter som behövs för att köra
startmenyn.

Externa komponenters licenser och tillhörande
licensmeddelanden ska bevaras där de krävs.

## Testverktyg

Projektets automatiserade tester använder MSTest.

H2testw användes för kvalitetssäkring av det
USB-minne som tillhandahölls vid releasen 1.0.0.

H2testw ingår inte i startmenyn.

## Distribution och repository

Repositoryt ska inte innehålla externa
släktforskningsdatabaser, ursprungliga ZIP-arkiv
eller externa programinstallationer.

Projektets MIT-licens innebär inte att tredje
parts program, databaser, bibliotek eller manualer
kan distribueras under MIT.

Den som skapar en släktforskningssamling ansvarar
för att erforderliga rättigheter och tillstånd finns.

De fullständiga licensvillkoren för samtliga externa
program har inte kartlagts inom detta projekt.