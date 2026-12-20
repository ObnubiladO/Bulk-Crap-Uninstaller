# Only run against an isolated runner with no prior BCU Dark installation.
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'Requires disposable CI host' }
$key = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{bd2701c8-212e-4559-b736-60a013658365}_is1'
if (Test-Path -LiteralPath $key) { throw 'Existing installation' }
$dir = Join-Path ([IO.Directory]::CreateTempSubdirectory('BCU Dark é ')).FullName 'Installed'
$setup = (Resolve-Path 'bin/distribution/BCU-Dark-Setup-x64.exe').Path
function Invoke-SetupCheck([string]$File, [string]$Extra) {
    $proc = Start-Process -FilePath $File -ArgumentList "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART $Extra" -WindowStyle Hidden -PassThru
    if (!$proc.WaitForExit(120000) -or $proc.ExitCode -ne 0) { throw "Failed $File, exit $($proc.ExitCode)" }
}
# Refuse to overwrite an unrelated BCU installation, even in silent mode.
$other = Join-Path (Split-Path $dir) 'Other'
New-Item $other -ItemType Directory | Out-Null
Set-Content "$other\BCUninstaller.exe" 'original'
$blocked = Start-Process -FilePath $setup -ArgumentList ('/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR="' + $other + '"') -WindowStyle Hidden -PassThru
if (!$blocked.WaitForExit(60000) -or $blocked.ExitCode -eq 0 -or (Test-Path $key) -or
    (Get-Content "$other\BCUninstaller.exe") -ne 'original') { throw 'Failed to protect unrelated installation' }
foreach ($pass in 1,2) {
    Invoke-SetupCheck $setup ('/DIR="' + $dir + '"')
    $installed = Get-ItemProperty -LiteralPath $key
    if ($installed.InstallLocation.TrimEnd('\') -ne $dir -or !(Test-Path "$dir\BCUDark.install")) { throw 'Wrong installation' }
    foreach ($item in Get-ChildItem bin/package -File -Recurse) {
        $path = [IO.Path]::GetRelativePath((Resolve-Path bin/package).Path, $item.FullName)
        if ((Get-FileHash $item.FullName).Hash -ne (Get-FileHash "$dir\$path").Hash) { throw "Mismatch $path" }
    }
    if ($pass -eq 1) { Set-Content "$dir\BCUDark.settings" 'preserve' }
    if ((Get-Content "$dir\BCUDark.settings") -ne 'preserve') { throw 'Lost settings' }
}
Invoke-SetupCheck "$dir\unins000.exe" ''
if ((Test-Path -LiteralPath $key) -or (Test-Path "$dir\BCUninstaller.exe") -or
    !(Test-Path "$dir\BCUDark.settings")) { throw 'Uninstall failed' }
Write-Host 'Install, payload hashes, in-place reinstall, uninstall and settings retention passed.'
