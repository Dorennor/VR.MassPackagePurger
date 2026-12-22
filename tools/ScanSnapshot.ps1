<#
.SYNOPSIS
    Scan snapshot: the read-only safety net of the legacy rework (Documentation/Legacy_Plan.md, testing layer 6).

.DESCRIPTION
    take    - runs "MPP-console list --format=json" and saves the result to .local\snapshots\<Name>.json
              (.local is git-ignored: the list is the user's installed apps).
    compare - compares two snapshots by application. Size and install date may move between scans and are ignored;
              every other field must stay equal. Exit code 0 = equal, 1 = differences.

    Scanning only reads: nothing is uninstalled or changed.

.EXAMPLE
    .\tools\ScanSnapshot.ps1 take baseline
    .\tools\ScanSnapshot.ps1 take after
    .\tools\ScanSnapshot.ps1 compare baseline after
#>
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidateSet('take', 'compare')]
    [string] $Action,

    [Parameter(Mandatory = $true, Position = 1)]
    [string] $Name,

    [Parameter(Position = 2)]
    [string] $OtherName,

    [string] $Console = (Join-Path $PSScriptRoot '..\App\VR.MassPackagePurger.UI\bin\Debug\net10.0-windows10.0.18362.0\win-x64\MPP-console.exe')
)

$ErrorActionPreference = 'Stop'
$folder = Join-Path $PSScriptRoot '..\.local\snapshots'
$ignored = @('SizeBytes', 'InstallDate')

function Get-SnapshotPath([string] $snapshotName) {
    return Join-Path $folder "$snapshotName.json"
}

function Read-Snapshot([string] $snapshotName) {
    $path = Get-SnapshotPath $snapshotName
    $apps = Get-Content -Raw -Encoding UTF8 $path | ConvertFrom-Json
    $byKey = @{}

    foreach ($app in $apps) {
        # The registry key alone is not unique (Store apps, Steam games ... have none), so name + source join it.
        $key = "$($app.Source)|$($app.RegistryKey)|$($app.Name)"
        $index = 2

        while ($byKey.ContainsKey($key)) {
            $key = "$($app.Source)|$($app.RegistryKey)|$($app.Name)|#$index"
            $index++
        }

        $byKey[$key] = $app
    }

    return $byKey
}

if ($Action -eq 'take') {
    New-Item -ItemType Directory -Force $folder | Out-Null
    $path = Get-SnapshotPath $Name
    $json = & $Console list --format=json
    if ($LASTEXITCODE -ne 0) { throw "MPP-console failed with $LASTEXITCODE" }
    [System.IO.File]::WriteAllText($path, ($json -join "`n"), (New-Object System.Text.UTF8Encoding $false))
    $count = (Read-Snapshot $Name).Count
    Write-Output "Saved $count applications to $path"
    exit 0
}

if (-not $OtherName) { throw 'compare needs two snapshot names.' }

$before = Read-Snapshot $Name
$after = Read-Snapshot $OtherName
$differences = 0

foreach ($key in ($before.Keys | Sort-Object)) {
    if (-not $after.ContainsKey($key)) {
        Write-Output "- missing in ${OtherName}: $key"
        $differences++
        continue
    }

    $old = $before[$key]
    $new = $after[$key]
    $fields = @($old.PSObject.Properties.Name) + @($new.PSObject.Properties.Name) | Sort-Object -Unique

    foreach ($field in $fields) {
        if ($ignored -contains $field) { continue }

        $oldValue = [string] $old.$field
        $newValue = [string] $new.$field

        if ($oldValue -cne $newValue) {
            Write-Output "~ $key"
            Write-Output "    ${field}: '$oldValue' -> '$newValue'"
            $differences++
        }
    }
}

foreach ($key in ($after.Keys | Sort-Object)) {
    if (-not $before.ContainsKey($key)) {
        Write-Output "+ new in ${OtherName}: $key"
        $differences++
    }
}

Write-Output "$($before.Count) vs $($after.Count) applications, $differences differences."

if ($differences -eq 0) { exit 0 }

exit 1
