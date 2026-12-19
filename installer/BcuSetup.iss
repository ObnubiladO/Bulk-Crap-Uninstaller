#ifndef InputDir
  #error InputDir must point to a clean self-contained win-x64 publish directory
#endif
#define AppVersion GetVersionNumbersString(InputDir + "\BCUninstaller.exe")
#define Repository "https://github.com/ObnubiladO/Bulk-Crap-Uninstaller"

[Setup]
AppId={{bd2701c8-212e-4559-b736-60a013658365}
AppName=BCU Dark
AppVersion={#AppVersion}
AppPublisher=BCU Dark contributors
AppPublisherURL={#Repository}
AppSupportURL={#Repository}/issues
AppUpdatesURL={#Repository}/releases/latest
AppMutex=Global\BCUDark-singleinstance
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.18362
DefaultDirName={autopf}\BCU Dark
DisableProgramGroupPage=yes
PrivilegesRequired=admin
WizardStyle=modern
SetupIconFile=assets\logo.ico
UninstallDisplayIcon={app}\BCUninstaller.exe
LicenseFile={#InputDir}\Licence.txt
Compression=lzma2
SolidCompression=yes
OutputBaseFilename=BCU-Dark-Setup-x64
VersionInfoVersion={#AppVersion}
CloseApplications=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "pl"; MessagesFile: "compiler:Languages\Polish.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "sl"; MessagesFile: "compiler:Languages\Slovenian.isl"
Name: "nl"; MessagesFile: "compiler:Languages\Dutch.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "bpt"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "hu"; MessagesFile: "compiler:Languages\Hungarian.isl"
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "vi"; MessagesFile: "lang\Vietnamese.isl"
Name: "uk"; MessagesFile: "lang\Ukrainian.isl"
Name: "hi"; MessagesFile: "lang\Hindi.isl"
Name: "zh_cn"; MessagesFile: "lang\ChineseSimplified.isl"

[Files]
Source: "BCUDark.install"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#InputDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Icons]
Name: "{autoprograms}\BCU Dark"; Filename: "{app}\BCUninstaller.exe"
Name: "{autodesktop}\BCU Dark"; Filename: "{app}\BCUninstaller.exe"; Tasks: desktopicon

[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Target: String;
begin
  Target := ExpandConstant('{app}\');
  if (FileExists(Target + 'BCUninstaller.exe') or FileExists(Target + 'unins000.exe')) and
     not FileExists(Target + 'BCUDark.install') then
    Result := 'Choose a separate folder for BCU Dark. This folder contains another installation.';
end;
