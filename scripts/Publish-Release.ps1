[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path $PSScriptRoot -Parent
$projectFile = Join-Path $projectRoot 'Slaktforskning.csproj'

$output = $ExecutionContext.SessionState.Path.
    GetUnresolvedProviderPathFromPSPath($OutputDirectory)

$projectPrefix = $projectRoot.TrimEnd('\') + '\'

if ($output.StartsWith(
        $projectPrefix,
        [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Publish outside the source repository.'
}

if (Test-Path -LiteralPath $output) {
    throw "Output directory already exists: $output"
}

[xml]$project = Get-Content `
    -LiteralPath $projectFile -Raw -Encoding UTF8

$version = $project.Project.PropertyGroup.Version

Write-Host "Version: $version"
Write-Host "Output:  $output"

New-Item -ItemType Directory -Path $output | Out-Null

Push-Location $projectRoot

try {
    dotnet publish $projectFile `
        --configuration Release `
        --runtime win-x64 `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:PublishTrimmed=false `
        -p:PublishAot=false `
        -p:DebugType=None `
        -p:DebugSymbols=false `
        --output $output

    if ($LASTEXITCODE -ne 0) {
        throw 'Publishing failed. Inspect the output directory.'
    }
}
finally {
    Pop-Location
}

$required = @(
    'Slaktforskning.exe'
    'LauncherPrograms.json'
    'Assets'
)

foreach ($item in $required) {
    $path = Join-Path $output $item

    if (-not (Test-Path -LiteralPath $path)) {
        throw "Missing published item: $item"
    }
}

Write-Host ''
Write-Host 'Publishing completed successfully.' -ForegroundColor Green
Write-Host "Version: $version"
Write-Host "Output:  $output"

Get-ChildItem -LiteralPath $output -Force |
    Select-Object Name, Length |
    Format-Table -AutoSize