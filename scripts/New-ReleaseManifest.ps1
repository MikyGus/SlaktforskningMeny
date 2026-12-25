[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$Root,

    [Parameter(Mandatory = $true)]
    [string]$Manifest
)

$ErrorActionPreference = 'Stop'

$rootItem = Get-Item -LiteralPath $Root

if (-not $rootItem.PSIsContainer) {
    throw "Not a directory: $Root"
}

$rootPath = $rootItem.FullName
$prefix = $rootPath.TrimEnd('\') + '\'

$manifestPath = $ExecutionContext.SessionState.Path.
    GetUnresolvedProviderPathFromPSPath($Manifest)

if (Test-Path -LiteralPath $manifestPath) {
    throw "Manifest already exists: $manifestPath"
}

if ($manifestPath.StartsWith(
        $prefix,
        [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Manifest must be stored outside the release.'
}

if (-not (Test-Path -LiteralPath (
        Split-Path $manifestPath -Parent
    ) -PathType Container)) {
    throw 'Manifest parent directory does not exist.'
}

$files = @(Get-ChildItem `
    -LiteralPath $rootPath `
    -Recurse -File -Force |
    Sort-Object FullName)

if ($files.Count -eq 0) {
    throw 'No files found.'
}

$timer = [System.Diagnostics.Stopwatch]::StartNew()
$index = 0

$entries = @(foreach ($file in $files) {
    $index++

    $relative = $file.FullName.Substring($prefix.Length)

    Write-Progress `
        -Activity 'Creating SHA256 manifest' `
        -Status "$index of $($files.Count): $relative" `
        -PercentComplete (($index / $files.Count) * 100)

    [PSCustomObject]@{
        Path   = $relative
        Size   = $file.Length
        SHA256 = (
            Get-FileHash `
                -LiteralPath $file.FullName `
                -Algorithm SHA256 `
                -ErrorAction Stop
        ).Hash
    }
})

Write-Progress `
    -Activity 'Creating SHA256 manifest' `
    -Completed

$entries | Export-Csv `
    -LiteralPath $manifestPath `
    -NoTypeInformation `
    -Encoding UTF8 `
    -NoClobber

$timer.Stop()

[PSCustomObject]@{
    Root       = $rootPath
    Manifest   = $manifestPath
    Files      = $entries.Count
    TotalBytes = ($entries | Measure-Object Size -Sum).Sum
    Duration   = $timer.Elapsed.ToString('hh\:mm\:ss')
} | Format-List