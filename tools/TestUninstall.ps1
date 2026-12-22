<#
.SYNOPSIS
    Real uninstall test on this PC with our own test app (Tests\UninstallTestApp), nothing else.

.DESCRIPTION
    Packs the test app twice with Inno Setup ("MPP Test App", "MPP Test App Two": same publisher, similar names), installs
    both and removes them with a copy of MPP-console:
      quiet  - removes the first quietly with its leftovers; the second and its data must stay untouched
      cancel - answers No in the uninstaller's own window; the app must stay
      loud   - answers Yes in the window; the app must be gone
    The console is only told "yes" when it matched exactly the expected app and when every leftover path is one of ours;
    otherwise it gets "no" and the test stops. At the end everything the test made is removed.

.EXAMPLE
    .\tools\TestUninstall.ps1
#>
param([string] $Configuration = 'Debug')

$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot
$framework = 'net10.0-windows10.0.18362.0'
$publisher = 'MPP Test Publisher'
$first = 'MPP Test App'
$second = 'MPP Test App Two'
$ids = @{ $first = '7E1B4C52-90D3-4B6E-A1F7-3C5D8E2A6B01'; $second = '7E1B4C52-90D3-4B6E-A1F7-3C5D8E2A6B02' }
$work = Join-Path $env:TEMP ('MppUninstallTest_' + [guid]::NewGuid().ToString('N'))
$localLow = Join-Path (Split-Path $env:LOCALAPPDATA) 'LocalLow'
$script:failures = 0

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes

function Assert-That([bool] $condition, [string] $what) {
    if ($condition) { Write-Output "  ok    $what"; return }

    Write-Output "  FAIL  $what"
    $script:failures++
}

function Get-Traces([string] $product) {
    return [ordered] @{
        'program folder' = Join-Path $env:ProgramFiles "$publisher\$product"
        'uninstall key'  = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{$($ids[$product])}_is1"
        'shortcut'       = Join-Path ([Environment]::GetFolderPath('CommonPrograms')) "$product.lnk"
        'Local data'     = Join-Path $env:LOCALAPPDATA "$publisher\$product"
        'LocalLow data'  = Join-Path $localLow "$publisher\$product"
        'Roaming data'   = Join-Path $env:APPDATA $product
        'registry data'  = "HKCU:\Software\$publisher\$product"
    }
}

function Test-RunEntry([string] $product) {
    return $null -ne (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name $product -ErrorAction SilentlyContinue)
}

function Install-TestApp([string] $product) {
    $setup = Join-Path $work ($product.Replace(' ', '') + '.exe')
    $process = Start-Process $setup '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait -PassThru
    if ($process.ExitCode -ne 0) { throw "Setup of $product failed: $($process.ExitCode)" }

    foreach ($trace in (Get-Traces $product).GetEnumerator()) {
        if (-not (Test-Path -LiteralPath $trace.Value)) { throw "$product did not create its $($trace.Key)" }
    }
}

# Runs MPP-console for one app. $Click = automation id of the button to press in the uninstaller's window (6 = Yes, 7 = No).
function Invoke-Uninstall([string] $product, [string] $switches, [string] $Click) {
    $list = Join-Path $work 'list.bcul'
    @"
<UninstallList><Filters><Filter><Name>test</Name><ComparisonEntries><FilterCondition><ComparisonMethod>Equals</ComparisonMethod><FilterText>$product</FilterText><TargetPropertyId>DisplayName</TargetPropertyId></FilterCondition></ComparisonEntries></Filter></Filters></UninstallList>
"@ | Set-Content $list -Encoding UTF8

    $start = New-Object System.Diagnostics.ProcessStartInfo (Join-Path $work 'app\MPP-console.exe'), "uninstall `"$list`" $switches"
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardInput = $true
    $start.RedirectStandardOutput = $true
    $start.StandardOutputEncoding = [Text.Encoding]::UTF8
    $console = [Diagnostics.Process]::Start($start)
    $lines = New-Object Collections.Generic.List[string]
    $next = $console.StandardOutput.ReadLineAsync()
    $deadline = (Get-Date).AddSeconds(90)

    while ($true) {
        if ((Get-Date) -gt $deadline) { $console.Kill(); throw "Timed out. Output:`n$($lines -join "`n")" }

        if (-not $next.Wait(300)) {
            if ($Click) { Invoke-UninstallerButton $Click }
            continue
        }

        $line = $next.Result
        if ($null -eq $line) { break }
        $lines.Add($line)

        if ($line.StartsWith('Do you want to continue?')) {
            $isSafe = $false
            $junkStart = $lines.IndexOf('The following junk items will be deleted:')

            if ($junkStart -ge 0) {
                $items = @($lines | Select-Object -Skip ($junkStart + 1) | Where-Object { $_.StartsWith('[') })
                $foreign = @($items | Where-Object { ($_ -replace '^\[\w+\] [^:]+: ', '') -notmatch 'MPP Test|MppTest|7E1B4C52-90D3-4B6E-A1F7-3C5D8E2A6B0' })
                $isSafe = $items.Count -gt 0 -and $foreign.Count -eq 0
            }
            else {
                $isSafe = $lines -ccontains "1 application(s) were matched by the list: $product"
            }

            if ($isSafe) { $console.StandardInput.WriteLine('y') }
            else {
                $console.StandardInput.WriteLine('n')
                $console.WaitForExit(10000) | Out-Null
                throw "Unexpected target, answered no. Output:`n$($lines -join "`n")"
            }
        }

        $next = $console.StandardOutput.ReadLineAsync()
    }

    $console.WaitForExit()

    return $lines
}

# Only windows of a running Inno uninstaller of the test app (its second phase runs from a temp copy with another name).
function Invoke-UninstallerButton([string] $buttonId) {
    $processes = @(Get-CimInstance Win32_Process -Filter "CommandLine LIKE '%unins000%'" | Where-Object { $_.CommandLine -like "*$publisher*" })
    foreach ($process in $processes) {
        $byProcess = New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::ProcessIdProperty), ([int] $process.ProcessId)
        $byType = New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::ControlTypeProperty), ([Windows.Automation.ControlType]::Button)

        foreach ($window in [Windows.Automation.AutomationElement]::RootElement.FindAll('Children', $byProcess)) {
            $buttons = @($window.FindAll('Descendants', $byType))
            $button = $buttons | Where-Object { $_.Current.AutomationId -match "(^|_)$buttonId$" } | Select-Object -First 1

            # The last message has only an OK button.
            if (-not $button) { $button = $buttons | Where-Object { $_.Current.AutomationId -match '(^|_)[12]$' } | Select-Object -First 1 }

            if ($button) { $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke() }
        }
    }
}

function Remove-TestData {
    foreach ($product in $first, $second) {
        $traces = Get-Traces $product
        $uninstaller = Join-Path $traces['program folder'] 'unins000.exe'
        if (Test-Path -LiteralPath $uninstaller) { Start-Process $uninstaller '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait }

        foreach ($path in $traces.Values) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Recurse -Force } }
        Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name $product -ErrorAction SilentlyContinue
    }

    Get-ChildItem "$env:windir\Prefetch" -Filter 'MPPTESTAPP*.pf' -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue

    foreach ($path in "$env:ProgramFiles\$publisher", "$env:LOCALAPPDATA\$publisher", "$localLow\$publisher", "HKCU:\Software\$publisher", $work) {
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Recurse -Force }
    }
}

$iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 is not installed.' }

try {
    # A copy, so the user's settings, logs and backups next to the real exe stay as they are.
    New-Item -ItemType Directory $work | Out-Null
    robocopy (Join-Path $repo "VR.MassPackagePurger.UI\bin\$Configuration\$framework\win-x64") (Join-Path $work 'app') /E /XD Logs Backups /XF Settings.json /NFL /NDL /NJH /NJS /NP | Out-Null

    foreach ($product in $first, $second) {
        & $iscc /Q "/DProduct=$product" "/DProductId=$($ids[$product])" "/DSourceDir=$repo\Tests\UninstallTestApp\bin\$Configuration\$framework" "/DOutputDir=$work" "/DOutputName=$($product.Replace(' ', ''))" "$repo\Tests\UninstallTestApp\UninstallTestApp.iss"
        if ($LASTEXITCODE -ne 0) { throw "ISCC failed: $LASTEXITCODE" }
        Install-TestApp $product
    }

    Write-Output "quiet: '$first' with its leftovers, '$second' stays"
    $output = Invoke-Uninstall $first '/Q /J=Good'
    $output | Where-Object { $_ -match '^\[|^Removed|^Failed|^(Skipped|Invalid)' } | ForEach-Object { "        $_" }
    foreach ($trace in (Get-Traces $first).GetEnumerator()) { Assert-That (-not (Test-Path -LiteralPath $trace.Value)) "$first`: $($trace.Key) is gone" }
    Assert-That (-not (Test-RunEntry $first)) "$first`: autostart entry is gone"
    foreach ($trace in (Get-Traces $second).GetEnumerator()) { Assert-That (Test-Path -LiteralPath $trace.Value) "$second`: $($trace.Key) is still there" }
    Assert-That (Test-RunEntry $second) "$second`: autostart entry is still there"

    Write-Output "cancel: No in the uninstaller of '$second'"
    $output = Invoke-Uninstall $second '' '7'
    $output | Where-Object { $_ -match '^Running|^Failed|^Skipped' } | ForEach-Object { "        $_" }
    Assert-That (Test-Path -LiteralPath (Get-Traces $second)['uninstall key']) "$second`: is still installed"
    Assert-That (-not ($output -match 'Finished: 1')) 'a cancelled uninstall is not reported as finished'

    Write-Output "loud: Yes in the uninstaller of '$second'"
    $output = Invoke-Uninstall $second '/J=Good' '6'
    $output | Where-Object { $_ -match '^\[|^Removed|^Failed|^Skipped' } | ForEach-Object { "        $_" }
    foreach ($trace in (Get-Traces $second).GetEnumerator()) { Assert-That (-not (Test-Path -LiteralPath $trace.Value)) "$second`: $($trace.Key) is gone" }
    foreach ($path in "$env:ProgramFiles\$publisher", "$env:LOCALAPPDATA\$publisher", "$localLow\$publisher", "HKCU:\Software\$publisher") {
        # Not offered yet (Documentation/Plan.md, "Empty parent cleanup"): turn into an assert when it is built.
        if (Test-Path -LiteralPath $path) { Write-Output "  known the empty publisher entry stays: $path" }
    }
}
finally {
    Remove-TestData
}

Write-Output "$($script:failures) failures."
if ($script:failures -gt 0) { exit 1 }
exit 0
