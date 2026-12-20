# BCU Dark

BCU Dark is an independent Windows fork of [Bulk Crap Uninstaller 6.3](https://github.com/BCUninstaller/Bulk-Crap-Uninstaller). It finds installed software, queues uninstallers and lets you review leftover files and registry entries before removal. New profiles start in dark mode.

## Download for Windows x64

| Package | Getting started |
| --- | --- |
| [Portable ZIP](https://github.com/ObnubiladO/Bulk-Crap-Uninstaller/releases/latest/download/BCU-Dark-Portable-x64.zip) | Extract the entire archive into a new folder you control. Run `BCUninstaller.exe`. |
| [Installer](https://github.com/ObnubiladO/Bulk-Crap-Uninstaller/releases/latest/download/BCU-Dark-Setup-x64.exe) | Run Setup and use the separate BCU Dark installation directory. Open BCU Dark from Start. |

Both packages include the .NET 10 Desktop runtime and require administrator access. The first release is unsigned. Compare the output of `Get-FileHash .\BCU-Dark-Portable-x64.zip -Algorithm SHA256` or the equivalent installer command with [SHA256SUMS.txt](https://github.com/ObnubiladO/Bulk-Crap-Uninstaller/releases/latest/download/SHA256SUMS.txt). See the [release notes](https://github.com/ObnubiladO/Bulk-Crap-Uninstaller/releases/latest) for tested environments and limitations.

Use **Settings → Interface → Use dark mode** and restart to switch themes. Windows contrast themes take priority. Windows dialogs, third-party uninstallers and some legacy content can retain their own colors.

## Using the fork

- Keep BCU Dark separate from upstream BCU and older test packages. The executable keeps its original name for compatibility. The fork uses its own installer identity and saves `BCUDark.settings` beside the executable. Settings and other user data can remain after uninstall.
- Review selected applications and leftovers carefully. Back up important data first. Quiet uninstallers can run without further prompts. Preview the paths and registry keys before deletion.
- Automatic update checks start disabled. Check this fork's releases for updates, including bundled runtime fixes. Close the app before upgrading. Run the new installer over a previous BCU Dark installation or extract a new portable copy to a clean folder and transfer your BCU Dark settings.
- Ratings stay local. The fork disables upstream usage and crash reporting. See the [privacy notice](PrivacyPolicy.txt).
- The bundled [upstream manual](doc/BCU_manual.html) covers general workflows. Some translations, help and donation links still refer to the original project. Please report issues with these builds [here](https://github.com/ObnubiladO/Bulk-Crap-Uninstaller/issues), including your Windows version, display scale, theme and reproduction steps. Remove private paths and software lists before sharing logs.

## Building and testing

Use a clean checkout of `bcu-dark`, Visual Studio 2026 with .NET desktop development and Windows SDK, .NET 10 SDK, PowerShell 7 and Inno Setup 6. Run `publish.bat` from a Visual Studio developer shell. Full MSBuild imports the Windows COM references. Packaging writes to `bin\package` and `bin\distribution` and refuses to reuse those output directories.

[Windows CI](.github/workflows/ci.yaml) builds, tests and packages the same binaries. Read the [validation notes](doc/BCU-Dark-Validation.md) before running tests. Several checks require a disposable Windows machine.

## Credits and license

Based on the work of Marcin Szeniak and the Bulk Crap Uninstaller contributors. BCU Dark is maintained independently. See [NOTICE](NOTICE) and the [Apache 2.0 license](Licence.txt).
