# Windows PowerShell, on a fresh elevated Windows Actions runner only.
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'Requires disposable CI host' }
if (!(New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator)) { throw 'Expected an elevated runner' }
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$root = [System.Windows.Automation.AutomationElement]::RootElement
$stage = "$PWD\bin\lifecycle"
Expand-Archive bin\distribution\BCU-Dark-Portable-x64.zip $stage
$exe = Join-Path $stage BCUninstaller.exe
$config = Join-Path $stage BCUDark.settings
$version = [Reflection.AssemblyName]::GetAssemblyName("$stage\BCUninstaller.dll").Version
@"
<Settings><MiscVersion>$version</MiscVersion><Language>en-US</Language>
<MiscFirstRun>False</MiscFirstRun><MiscFeedbackNagNeverShow>True</MiscFeedbackNagNeverShow>
<MiscCheckForUpdates>False</MiscCheckForUpdates><AdvancedSimulate>True</AdvancedSimulate>
<ScanWinUpdates>False</ScanWinUpdates><ScanWinFeatures>False</ScanWinFeatures>
<ScanRegistry>False</ScanRegistry><ScanPreDefined>True</ScanPreDefined>
<ScanChocolatey>False</ScanChocolatey><ScanOculus>False</ScanOculus><ScanScoop>False</ScanScoop>
<ScanDrives>False</ScanDrives><ScanSteam>False</ScanSteam><ScanStoreApps>False</ScanStoreApps>
</Settings>
"@ | Set-Content $config -Encoding UTF8

function Wait-Element([int]$ProcessId,[string]$AutomationId,[string]$Name = '') {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    $processFilter = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ProcessIdProperty,$ProcessId)
    $idFilter = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::AutomationIdProperty,$AutomationId)
    $nameFilter = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty,$Name)
    while ($timer.Elapsed.TotalSeconds -lt 180) {
        Start-Sleep -Milliseconds 600
        $windows = $root.FindAll([System.Windows.Automation.TreeScope]::Children, $processFilter)
        foreach ($window in $windows) {
            try {
                $control = $window.FindFirst([System.Windows.Automation.TreeScope]::Subtree, $idFilter)
                if (!$control -and $Name) {
                    $control = $window.FindFirst([System.Windows.Automation.TreeScope]::Subtree, $nameFilter)
                }
                if ($control -and $control.Current.IsEnabled -and !$control.Current.IsOffscreen) {
                    Write-Host "Found $AutomationId $($control.Current.Name)"
                    return $control
                }
            } catch [System.Windows.Automation.ElementNotAvailableException] { }
        }
    }
    foreach ($window in $windows) {
        Write-Host "Window $($window.Current.Name)"
        $window.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition) |
            Select-Object -First 55 | ForEach-Object { Write-Host "$($_.Current.AutomationId) $($_.Current.Name) enabled=$($_.Current.IsEnabled) offscreen=$($_.Current.IsOffscreen)" }
    }
    throw "Timeout waiting for $AutomationId"
}

# WinForms toolbar Invoke holds the UIA provider while its modal dialog is open.
# Post the click to the visible control and observe the resulting dialog via UIA.
Add-Type -AssemblyName WindowsBase
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class WindowClick {
    [StructLayout(LayoutKind.Sequential)] public struct Point { public int x, y; }
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] public static extern bool ScreenToClient(IntPtr hwnd, ref Point p);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr wp, IntPtr lp);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr hwnd, uint flag);
    public static bool TryClick(int x, int y, int processId, IntPtr target) {
        var p = new Point { x = x, y = y };
        var h = WindowFromPoint(p);
        uint owner;
        GetWindowThreadProcessId(h, out owner);
        if (owner != processId || h != target) {
            GetWindowThreadProcessId(target, out owner);
            if (owner == processId) SetForegroundWindow(GetAncestor(target, 2));
            return false;
        }
        if (!ScreenToClient(h, ref p)) return false;
        var pos = new IntPtr((p.y << 16) | (p.x & 65535));
        if (!PostMessage(h, 0x200, IntPtr.Zero, pos) || !PostMessage(h, 0x201, new IntPtr(1), pos)
            || !PostMessage(h, 0x202, IntPtr.Zero, pos)) throw new Exception("Click failed");
        return true;
    }
}
'@
function Invoke-Button($Control) {
    # ToolStrip items share the toolbar HWND. Wait for the intended window to
    # become unobscured after startup rather than clicking a transient overlay.
    $native = $Control
    while (!$native.Current.NativeWindowHandle) {
        $native = [System.Windows.Automation.TreeWalker]::RawViewWalker.GetParent($native)
        if (!$native -or $native.Current.ProcessId -ne $Control.Current.ProcessId) { throw 'No target window' }
    }
    for ($attempt = 0; $attempt -lt 60; $attempt++) {
        Start-Sleep -Milliseconds 500
        $bounds = $Control.Current.BoundingRectangle
        if ([WindowClick]::TryClick(($bounds.X + $bounds.Width/2), ($bounds.Y + $bounds.Height/2),
                $Control.Current.ProcessId, [IntPtr]$native.Current.NativeWindowHandle)) { return }
    }
    throw "Target still obscured: $($Control.Current.Name)"
}

# UI Automation must see the real main window on the disposable runner.
$proc = [Diagnostics.Process]::Start($exe)
foreach ($expected in 'On','Off','On') {
    $null = Wait-Element $proc.Id 'uninstallerObjectListView'
    if ($expected -eq 'On' -and !(Test-Path "$stage\checked")) {
        $other = Start-Process $exe -WorkingDirectory $stage -WindowStyle Hidden -PassThru
        if (!$other.WaitForExit(20000) -or $proc.HasExited) { throw 'Second instance failed' }
        Set-Content "$stage\checked" 'checked'
    }
    Invoke-Button (Wait-Element $proc.Id 'toolStripButton7' 'Settings')
    $tab = Wait-Element $proc.Id 'InterfaceTab' 'Interface'
    $tab.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    $box = Wait-Element $proc.Id 'checkBoxDarkMode'
    $toggle = $box.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern)
    if ($toggle.Current.ToggleState.ToString() -ne $expected) { throw 'Unexpected preference' }
    $final = $expected -eq 'On' -and (Test-Path "$stage\second")
    if (!$final) { $toggle.Toggle() }
    if (!$final) {
        Start-Sleep -Milliseconds 500
        if ($toggle.Current.ToggleState.ToString() -eq $expected) { throw 'Checkbox did not toggle' }
    }
    Invoke-Button (Wait-Element $proc.Id 'button2' 'Close')
    if ($final) {
        Start-Sleep -Seconds 1
        if (!$proc.CloseMainWindow() -or !$proc.WaitForExit(30000)) { throw 'Close failed' }
        break
    }
    if ($expected -eq 'Off') { Set-Content "$stage\second" 'checked' }
    Invoke-Button (Wait-Element $proc.Id 'buttonMiddle' 'Yes')
    if (!$proc.WaitForExit(30000)) { throw 'Previous process did not close' }
    $proc = $null
    for ($i = 0; !$proc -and $i -lt 60; $i++) {
        Start-Sleep -Milliseconds 500
        $proc = Get-Process BCUninstaller -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }
    }
    if (!$proc) { throw 'Relaunch failed' }
    Write-Host "Relaunched as $($proc.Id)"
}
if (([xml](Get-Content $config -Raw)).Settings.WindowUseDarkMode -ne 'True') { throw 'Final preference missing' }
Write-Host 'Elevated app host, single instance, accessible toggle and two restarts passed.'
