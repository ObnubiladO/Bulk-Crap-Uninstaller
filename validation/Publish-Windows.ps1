# Run from the repository root in a Visual Studio 2026 developer shell.
$ErrorActionPreference = 'Stop'
$root = (Get-Location).Path
$out = Join-Path $root 'bin\package'
$dest = Join-Path $root 'bin\distribution'
if ((Test-Path $out) -or (Test-Path $dest)) { throw 'Use a fresh build directory.' }
New-Item -ItemType Directory -Path $out,$dest | Out-Null
$projects = 'BulkCrapUninstaller','BCU-console','OculusHelper','ScriptHelper','SteamHelper',
    'StoreAppHelper','UninstallerAutomatizer','UniversalUninstaller','WinUpdateHelper'
foreach ($name in $projects) {
    msbuild "source\$name\$name.csproj" /restore /t:Publish /p:Configuration=Release /p:Platform=x64 /p:RuntimeIdentifier=win-x64 /p:SelfContained=true "/p:PublishDir=$out" /verbosity:minimal
    if ($LASTEXITCODE) { throw "Publish failed for $name" }
}
$required = 'BCUninstaller.exe','es.exe','coreclr.dll','System.Windows.Forms.dll','hostfxr.dll',
    'Interop.Scripting.dll','Interop.UIAutomationClient.dll','Interop.WUApiLib.dll',
    'Licence.txt','PrivacyPolicy.txt','NOTICE','BCU_manual.html','fr\BCUninstaller.resources.dll'
foreach ($file in $required + ($projects[1..8] | ForEach-Object { "$_.exe" })) {
    if (!(Test-Path "$out\$file" -PathType Leaf)) { throw "Missing $file" }
}
if (Get-ChildItem $out -Recurse -Include '*.settings','*.log','*Tests.dll','*TestApp.exe','*.pdb') {
    throw 'Unexpected development or user files'
}
[IO.Compression.ZipFile]::CreateFromDirectory($out, "$dest\BCU-Dark-Portable-x64.zip")
$iscc = Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'
if (!(Test-Path $iscc)) { throw 'Install Inno Setup 6' }
& $iscc /Qp "/DInputDir=$out" "/O$dest" installer\BcuSetup.iss
if ($LASTEXITCODE) { throw 'Installer compilation failed' }
