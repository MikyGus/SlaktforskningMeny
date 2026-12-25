[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$Root,

    [Parameter(Mandatory = $true)]
    [string]$Manifest,

    [string]$Report,

    [ValidateRange(0, 2147483647)]
    [int]$ExpectedCount = 0
)

$ErrorActionPreference = 'Stop'

$rootItem = Get-Item -LiteralPath $Root

if (-not $rootItem.PSIsContainer) {
    throw "Not a directory: $Root"
}

$rootPath = $rootItem.FullName
$prefix = $rootPath.TrimEnd('\') + '\'

$entries = @(Import-Csv `
    -LiteralPath $Manifest `
    -Encoding UTF8)

if ($entries.Count -eq 0) {
    throw 'Manifest is empty.'
}

if ($ExpectedCount -gt 0 -and
    $entries.Count -ne $ExpectedCount) {
    throw 'Unexpected manifest file count.'
}

if ($Report) {
    $Report = $ExecutionContext.SessionState.Path.
        GetUnresolvedProviderPathFromPSPath($Report)

    if (Test-Path -LiteralPath $Report) {
        throw "Report already exists: $Report"
    }

    if ($Report.StartsWith(
            $prefix,
            [StringComparison]::OrdinalIgnoreCase)) {
        throw 'Report must be stored outside the collection.'
    }

    if (-not (Test-Path -LiteralPath (
            Split-Path $Report -Parent
        ) -PathType Container)) {
        throw 'Report parent directory does not exist.'
    }
}

# Validate manifest entries before reading collection files.

$seen = @{}

foreach ($entry in $entries) {
    if ([string]::IsNullOrWhiteSpace($entry.Path)) {
        throw 'Empty manifest path.'
    }

    if ([IO.Path]::IsPathRooted($entry.Path) -or
        $entry.Path -match ':' -or
        $entry.Path -match '(^|[\\/])\.\.?([\\/]|$)') {
        throw "Invalid manifest path: $($entry.Path)"
    }

    $fullPath = [IO.Path]::GetFullPath(
        (Join-Path $rootPath $entry.Path)
    )

    if (-not $fullPath.StartsWith(
            $prefix,
            [StringComparison]::OrdinalIgnoreCase)) {
        throw "Path outside collection: $($entry.Path)"
    }

    if ($seen.ContainsKey($fullPath)) {
        throw "Duplicate manifest path: $($entry.Path)"
    }

    $seen[$fullPath] = $true

    [long]$size = 0

    if (-not [long]::TryParse($entry.Size, [ref]$size) -or
        $size -lt 0) {
        throw "Invalid file size: $($entry.Path)"
    }

    if ($entry.SHA256 -notmatch '^[A-Fa-f0-9]{64}$') {
        throw "Invalid SHA256 value: $($entry.Path)"
    }
}

# Verify the collection.

$timer = [System.Diagnostics.Stopwatch]::StartNew()
$index = 0

$results = @(foreach ($entry in $entries) {
    $index++

    $file = Join-Path $rootPath $entry.Path

    Write-Progress `
        -Activity 'Verifying collection' `
        -Status "$index of $($entries.Count): $($entry.Path)" `
        -PercentComplete (($index / $entries.Count) * 100)

    $actualSize = $null
    $actualHash = $null
    $status = 'ReadError'

    try {
        $item = Get-Item -LiteralPath $file -ErrorAction Stop

        if ($item.PSIsContainer) {
            $status = 'Missing'
        }
        else {
            $actualSize = $item.Length

            if ($actualSize -ne [long]$entry.Size) {
                $status = 'SizeMismatch'
            }
            else {
                $actualHash = (
                    Get-FileHash `
                        -LiteralPath $file `
                        -Algorithm SHA256 `
                        -ErrorAction Stop
                ).Hash

                if ($actualHash -eq $entry.SHA256) {
                    $status = 'Valid'
                }
                else {
                    $status = 'HashMismatch'
                }
            }
        }
    }
    catch {
        if ($_.CategoryInfo.Category -eq 'ObjectNotFound') {
            $status = 'Missing'
        }
        else {
            $status = 'ReadError'
        }
    }

    [PSCustomObject]@{
        Path         = $entry.Path
        Status       = $status
        ExpectedSize = [long]$entry.Size
        ActualSize   = $actualSize
        ExpectedHash = $entry.SHA256
        ActualHash   = $actualHash
    }
})

$timer.Stop()

Write-Progress `
    -Activity 'Verifying collection' `
    -Completed

if ($Report) {
    $results | Export-Csv `
        -LiteralPath $Report `
        -NoTypeInformation `
        -Encoding UTF8 `
        -NoClobber
}

$failed = @($results | Where-Object Status -ne 'Valid')

[PSCustomObject]@{
    Root         = $rootPath
    TotalFiles   = $results.Count
    Valid        = $results.Count - $failed.Count
    Missing      = @($results | Where-Object Status -eq 'Missing').Count
    SizeMismatch = @($results | Where-Object Status -eq 'SizeMismatch').Count
    HashMismatch = @($results | Where-Object Status -eq 'HashMismatch').Count
    ReadError    = @($results | Where-Object Status -eq 'ReadError').Count
    Duration     = $timer.Elapsed.ToString('hh\:mm\:ss')
    Report       = $Report
} | Format-List

if ($failed.Count -gt 0) {
    $failed | Format-List
    throw "Verification failed: $($failed.Count) files."
}

Write-Host 'All manifest files are valid.' -ForegroundColor Green