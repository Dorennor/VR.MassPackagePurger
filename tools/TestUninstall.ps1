<#
.SYNOPSIS
    Real uninstall test on this PC with our own test app (Tests\UninstallTestApp), nothing else.

.DESCRIPTION
    For each installer kind (Inno Setup, NSIS, MSI built with WiX 3; a kind whose compiler is missing is skipped) packs the
    test app twice ("MPP Test App", "MPP Test App Two": same publisher, similar names), installs both and removes them with a copy of MPP-console:
      dry    - simulates the removal of the first: its leftovers are listed, nothing may change
      quiet  - removes the first quietly with its leftovers; the second and its data must stay untouched
      cancel - answers No in the uninstaller's own window; the app must stay
      loud   - answers Yes in the window; the app must be gone
    The console is only told "yes" when it matched exactly the expected app and when every leftover path is one of ours;
    otherwise it gets "no" and the test stops. At the end everything the test made is removed, and the uninstall keys,
    Program Files folders and autostart entries of everything else must be the same as before.

.EXAMPLE
    .\tools\TestUninstall.ps1
    .\tools\TestUninstall.ps1 -Kinds Nsis
#>
param(
    [string] $Configuration = 'Debug',

    [ValidateSet('Inno', 'Nsis', 'Msi')]
    [string[]] $Kinds = @('Inno', 'Nsis', 'Msi'),

    # A missing compiler is an error (CI).
    [switch] $RequireAll
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot
$framework = 'net10.0-windows10.0.18362.0'
$publisher = 'MPP Test Publisher'
$first = 'MPP Test App'
$second = 'MPP Test App Two'
$ids = @{ $first = '7E1B4C52-90D3-4B6E-A1F7-3C5D8E2A6B01'; $second = '7E1B4C52-90D3-4B6E-A1F7-3C5D8E2A6B02' }
$work = Join-Path $env:TEMP ('MppUninstallTest_' + [guid]::NewGuid().ToString('N'))
$localLow = Join-Path (Split-Path $env:LOCALAPPDATA) 'LocalLow'
$sourceDir = "$repo\Tests\UninstallTestApp\bin\$Configuration\$framework"
$script:failures = 0
$script:kind = 'Inno'

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type -Namespace Mpp -Name Native -MemberDefinition '[DllImport("user32.dll")] public static extern bool PostMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);'

function Assert-That([bool] $condition, [string] $what) {
    if ($condition) { Write-Output "  ok    $what"; return }

    Write-Output "  FAIL  $what"
    $script:failures++
}

function Get-UninstallKeyName([string] $product) {
    switch ($script:kind) {
        'Inno' { return "{$($ids[$product])}_is1" }
        'Nsis' { return "MppTest-$($ids[$product])" }
        'Msi' { return "{$($ids[$product])}" }
    }
}

function Get-Traces([string] $product) {
    return [ordered] @{
        'program folder' = Join-Path $env:ProgramFiles "$publisher\$product"
        'uninstall key'  = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\$(Get-UninstallKeyName $product)"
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

# Path of the compiler of an installer kind (in PATH or installed), or nothing.
function Find-Compiler([string] $installerKind) {
    $names = @{ Inno = 'ISCC.exe'; Nsis = 'makensis.exe'; Msi = 'candle.exe' }
    $command = Get-Command $names[$installerKind] -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }

    $programs = ${env:ProgramFiles(x86)}
    switch ($installerKind) {
        'Inno' { $candidates = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "$programs\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe" }
        'Nsis' { $candidates = "$programs\NSIS\makensis.exe", "$env:ProgramFiles\NSIS\makensis.exe" }
        'Msi' { $candidates = @("$programs\WiX Toolset v3.14\bin\candle.exe"); if ($env:WIX) { $candidates += "$env:WIX\bin\candle.exe" } }
    }

    return $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
}

function Get-SetupPath([string] $product) {
    $extension = 'exe'
    if ($script:kind -eq 'Msi') { $extension = 'msi' }

    return Join-Path $work "$($script:kind)$($product.Replace(' ', '')).$extension"
}

function Build-Setup([string] $compiler, [string] $product) {
    $setup = Get-SetupPath $product
    $source = "$repo\Tests\UninstallTestApp\UninstallTestApp"
    $id = $ids[$product]

    switch ($script:kind) {
        'Inno' { & $compiler /Q "/DProduct=$product" "/DProductId=$id" "/DSourceDir=$sourceDir" "/DOutputDir=$work" "/DOutputName=$([IO.Path]::GetFileNameWithoutExtension($setup))" "$source.iss" }
        'Nsis' { & $compiler /V2 "/DProduct=$product" "/DProductId=$id" "/DSourceDir=$sourceDir" "/DOutput=$setup" "$source.nsi" }
        'Msi' {
            & $compiler -nologo -arch x64 "-dProduct=$product" "-dProductId=$id" "-dSourceDir=$sourceDir" -out "$setup.wixobj" "$source.wxs"
            if ($LASTEXITCODE -eq 0) { & (Join-Path (Split-Path $compiler) 'light.exe') -nologo -sval -spdb -out $setup "$setup.wixobj" }
        }
    }

    if ($LASTEXITCODE -ne 0) { throw "Building the $($script:kind) setup of $product failed: $LASTEXITCODE" }
}

function Install-TestApp([string] $product) {
    $setup = Get-SetupPath $product
    switch ($script:kind) {
        'Inno' { $process = Start-Process $setup '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait -PassThru }
        'Nsis' { $process = Start-Process $setup '/S' -Wait -PassThru }
        'Msi' { $process = Start-Process msiexec.exe "/i `"$setup`" /qn /norestart" -Wait -PassThru }
    }
    if ($process.ExitCode -ne 0) { throw "Setup of $product failed: $($process.ExitCode)" }

    $seed = Start-Process (Join-Path (Get-Traces $product)['program folder'] 'MppTestApp.exe') "--seed `"$product`"" -Wait -PassThru
    if ($seed.ExitCode -ne 0) { throw "Seeding $product failed: $($seed.ExitCode)" }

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
    # The first scan on a fresh GitHub machine alone takes 2.5 minutes or more.
    $deadline = (Get-Date).AddSeconds(420)

    while ($true) {
        if ((Get-Date) -gt $deadline) { $console.Kill(); Get-UninstallerProcesses | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }; throw "Timed out. Output:`n$($lines -join "`n")" }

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
    if ($lines -notcontains 'Uninstall task finished.') { throw "The console ended with $($console.ExitCode) before the task did. Output:`n$($lines -join "`n")" }

    return $lines
}

# Running uninstallers of the test app: the command line names our folder or our product code.
function Get-UninstallerProcesses {
    return @(Get-CimInstance Win32_Process -Filter "Name <> 'MPP-console.exe' AND Name <> 'powershell.exe'" |
        Where-Object { $_.CommandLine -match "\\$publisher\\|7E1B4C52-90D3-4B6E-A1F7-3C5D8E2A6B0" -and $_.Name -match 'unins|^_|^Un|msiexec' })
}

function Invoke-UninstallerButton([string] $buttonId) {
    # Windows Installer numbers the Yes / No of its question differently.
    if ($script:kind -eq 'Msi') { $buttonId = @{ '6' = '3001'; '7' = '3002' }[$buttonId] }

    foreach ($process in Get-UninstallerProcesses) {
        $byProcess = New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::ProcessIdProperty), ([int] $process.ProcessId)
        $noHandle = New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::NativeWindowHandleProperty), 0
        $hasHandle = New-Object Windows.Automation.NotCondition $noHandle

        foreach ($window in [Windows.Automation.AutomationElement]::RootElement.FindAll('Children', $byProcess)) {
            $buttons = @($window.FindAll('Descendants', $hasHandle) | Where-Object { $_.Current.ClassName -match 'Button' })
            $button = $buttons | Where-Object { $_.Current.AutomationId -match "(^|_)$buttonId$" } | Select-Object -First 1

            # Inno's last message has only an OK button. (Elsewhere such an id is the Cancel button of the progress window.)
            if (-not $button -and $script:kind -eq 'Inno') { $button = $buttons | Where-Object { $_.Current.AutomationId -match '(^|_)[12]$' } | Select-Object -First 1 }

            # BM_CLICK: the old dialogs do not support UI Automation's Invoke.
            if ($button) { [Mpp.Native]::PostMessage([IntPtr] $button.Current.NativeWindowHandle, 0xF5, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null }
        }
    }
}

function Remove-TestData {
    foreach ($product in $first, $second) {
        $traces = Get-Traces $product
        if (Test-Path -LiteralPath $traces['uninstall key']) {
            $folder = $traces['program folder']
            switch ($script:kind) {
                'Inno' { Start-Process "$folder\unins000.exe" '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait }
                'Nsis' { Start-Process "$folder\uninst.exe" "/S _?=$folder" -Wait }
                'Msi' { Start-Process msiexec.exe "/x {$($ids[$product])} /qn /norestart" -Wait }
            }
        }

        foreach ($path in $traces.Values) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Recurse -Force } }
        Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name $product -ErrorAction SilentlyContinue
    }

    Get-ChildItem "$env:windir\Prefetch" -Filter 'MPPTESTAPP*.pf' -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue

    foreach ($path in "$env:ProgramFiles\$publisher", "$env:LOCALAPPDATA\$publisher", "$localLow\$publisher", "HKCU:\Software\$publisher") {
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Recurse -Force }
    }
}

# Everything the test must not touch.
function Get-OtherState {
    $keys = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall', 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall', 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall'
    foreach ($key in $keys) { Get-ChildItem $key -ErrorAction SilentlyContinue | ForEach-Object { $_.Name } }

    Get-ChildItem $env:ProgramFiles, ${env:ProgramFiles(x86)} -Directory | ForEach-Object { $_.FullName }
    $run = Get-Item 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -ErrorAction SilentlyContinue
    if ($run) { $run.GetValueNames() | ForEach-Object { "Run: $_" } }
}

function Test-Kind([string] $compiler) {
    foreach ($product in $first, $second) {
        Build-Setup $compiler $product
        Install-TestApp $product
    }

    Write-Output "dry: '$first' is only simulated"
    $output = Invoke-Uninstall $first '/N /Q /J=Good'
    Assert-That (@($output -match '^\[').Count -gt 0) 'the dry run lists leftovers'
    foreach ($product in $first, $second) {
        foreach ($trace in (Get-Traces $product).GetEnumerator()) { Assert-That (Test-Path -LiteralPath $trace.Value) "$product`: $($trace.Key) is still there" }
        Assert-That (Test-RunEntry $product) "$product`: autostart entry is still there"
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
    $last = @($output -match '^Running: ')[-1]
    Assert-That ($last -like 'Running: 0, Waiting: 0, Finished: 0*') 'a cancelled uninstall is not reported as finished'

    Write-Output "loud: Yes in the uninstaller of '$second'"
    $output = Invoke-Uninstall $second '/J=Good' '6'
    $output | Where-Object { $_ -match '^\[|^Removed|^Failed|^Skipped' } | ForEach-Object { "        $_" }
    foreach ($trace in (Get-Traces $second).GetEnumerator()) { Assert-That (-not (Test-Path -LiteralPath $trace.Value)) "$second`: $($trace.Key) is gone" }
    foreach ($path in "$env:ProgramFiles\$publisher", "$env:LOCALAPPDATA\$publisher", "$localLow\$publisher", "HKCU:\Software\$publisher") {
        # Not offered yet (Documentation/Plan.md, "Empty parent cleanup"): turn into an assert when it is built.
        if (Test-Path -LiteralPath $path) { Write-Output "  known the empty publisher entry stays: $path" }
    }
}

New-Item -ItemType Directory $work | Out-Null

try {
    # A copy, so the user's settings, logs and backups next to the real exe stay as they are.
    robocopy (Join-Path $repo "App\VR.MassPackagePurger.UI\bin\$Configuration\$framework\win-x64") (Join-Path $work 'app') /E /XD Logs Backups /XF Settings.json /NFL /NDL /NJH /NJS /NP | Out-Null

    # Not needed here, and on a fresh machine the Windows Update service can take minutes.
    [IO.File]::WriteAllText((Join-Path $work 'app\Settings.json'), '{ "SetupDone": true, "Scan": { "WindowsUpdates": false } }')

    # What an interrupted run may have left.
    foreach ($installerKind in 'Inno', 'Nsis', 'Msi') {
        $script:kind = $installerKind
        Remove-TestData
    }

    $before = @(Get-OtherState)

    foreach ($installerKind in $Kinds) {
        $script:kind = $installerKind
        $compiler = Find-Compiler $installerKind
        if (-not $compiler) {
            if ($RequireAll) { throw "No compiler for $installerKind." }
            Write-Output "=== $installerKind skipped: its compiler is not installed"
            continue
        }

        Write-Output "=== $installerKind"
        try { Test-Kind $compiler }
        finally { Remove-TestData }
    }

    $changes = @(Compare-Object $before @(Get-OtherState))
    $changes | ForEach-Object { "        $($_.SideIndicator) $($_.InputObject)" }
    Assert-That ($changes.Count -eq 0) 'other apps, Program Files folders and autostart entries are untouched'
}
finally {
    Remove-Item -LiteralPath $work -Recurse -Force
}

Write-Output "$($script:failures) failures."
if ($script:failures -gt 0) { exit 1 }
exit 0
