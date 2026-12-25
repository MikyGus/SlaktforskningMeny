param([string]$ArchiveRoot = 'C:\Slaktforskningsarkiv', [string]$Destination)
$ErrorActionPreference = 'Stop'
$Project = Split-Path $PSScriptRoot -Parent
if (-not $Destination) { $Destination = Join-Path $Project 'bin\Debug\net10.0-windows' }
$ConfigPath = Join-Path $Destination 'LauncherPrograms.json'
if (-not (Test-Path -LiteralPath $ConfigPath -PathType Leaf)) { throw 'Build the launcher first.' }
$Config = Get-Content -LiteralPath $ConfigPath -Raw -Encoding UTF8 | ConvertFrom-Json
$Hashes = Import-Csv -LiteralPath (Join-Path $ArchiveRoot 'ZIP-SHA256.csv') -Encoding UTF8
Add-Type -AssemblyName System.IO.Compression.FileSystem
$Jobs = foreach ($Category in $Config.categories) { foreach ($P in $Category.programs) {
    $Name = Split-Path $P.backupArchive -Leaf
    $Zip = Join-Path (Join-Path $ArchiveRoot 'Program') $Name
    $Target = Join-Path $Destination $P.directory
    $Expected = @($Hashes | Where-Object Path -eq $Name)
    if ($Expected.Count -ne 1) { throw "Missing or ambiguous archive hash: $Name" }
    if (Test-Path -LiteralPath $Target) { throw "Destination already exists: $Target" }
    if ((Get-FileHash -LiteralPath $Zip -Algorithm SHA256).Hash -ne $Expected[0].Hash) { throw "ZIP hash mismatch: $Zip" }
    [pscustomobject]@{Zip=$Zip; Target=$Target; Exe=$P.executable}
} }
foreach ($Job in $Jobs) {
    $Parent = Split-Path $Job.Target -Parent
    New-Item -ItemType Directory -Path $Parent -Force | Out-Null
    $Temp = Join-Path $Parent ([guid]::NewGuid().ToString())
    try {
        [IO.Compression.ZipFile]::ExtractToDirectory($Job.Zip,$Temp)
        if (-not (Test-Path -LiteralPath (Join-Path $Temp $Job.Exe) -PathType Leaf)) { throw "EXE missing in archive: $($Job.Zip)" }
        Move-Item -LiteralPath $Temp -Destination $Job.Target
        Write-Host "Ready: $($Job.Target)"
    } finally { if (Test-Path -LiteralPath $Temp) { Remove-Item -LiteralPath $Temp -Recurse -Force } }
}
