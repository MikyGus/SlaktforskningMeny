# Kompilering och publicering

## Utvecklingsmiljö

Projektet utvecklas för Windows med .NET 10
och Windows Forms.

SDK-konfigurationen finns i `global.json`.

Version 1.0.0 byggdes med .NET SDK 10.0.405.

Visual Studio kan användas som utvecklingsmiljö.
Projektet kan även kompileras med dotnet CLI.

## Kontrollera utvecklingsmiljön

```powershell
dotnet --list-sdks
dotnet --version
```

## Debug-kompilering

```powershell
dotnet build .\Slaktforskning.csproj
```

## Starta under utveckling

```powershell
dotnet run --project .\Slaktforskning.csproj
```

De externa programmen måste finnas tillgängliga
i en korrekt förberedd test- eller släktforskningssamling.

## Release-kompilering och test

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

## Publicering

Applikationen publiceras som en självständig
Windows x64-applikation med inkluderad .NET-runtime.

Använd en ny och tom destinationskatalog.

```powershell
$release = "D:\SF-Release\1.0.0"

if (Test-Path -LiteralPath $release) {
    throw "Release directory already exists."
}

New-Item -ItemType Directory -Path $release

dotnet publish .\Slaktforskning.csproj `
    --configuration Release `
    --runtime win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:PublishTrimmed=false `
    -p:PublishAot=false `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    --output $release
```

## Förväntad publiceringsstruktur

    Release/
    ├── Assets/
    ├── LauncherPrograms.json
    ├── Läs mig.pdf
    └── Slaktforskning.exe

Programkonfigurationen, PNG-illustrationerna och
användarmanualen publiceras som separata filer.

De externa släktforskningsprogrammen och deras
säkerhetskopior tillförs separat.

Se DEPLOYMENT.md för instruktioner om komplett
distribution och verifiering.