# Contributing to BCU Dark

Use the [fork issue tracker](https://github.com/ObnubiladO/Bulk-Crap-Uninstaller/issues) for bug reports and feature requests. For bugs, include steps to reproduce, release version, package type, Windows version, scale and theme. Review logs and screenshots for private data before sharing.

## Changes

Start from `bcu-dark`. Open a pull request against that branch with one fix or feature, a brief explanation and the checks you ran. See the [build instructions](README.md#building-and-testing) and [validation guide](doc/BCU-Dark-Validation.md) for tool requirements and safe testing.

## Translations

Translations live in culture-specific .resx files alongside the default resources. Use the existing language code, preserve format placeholders and keyboard shortcuts, and avoid changing designer layout values unnecessarily. Test long labels in both themes. For the dark mode preference, check Settings → Interface and the restart prompt. A screenshot or a report of clipping at your display scale helps reviewers.

## Project structure

The codebase is split into the user interfaces (BCU-Console and BulkCrapUninstaller), libraries that do the actual work (UninstallTools), and small helper applications (SteamHelper, WinUpdateHelper).

The helpers adapt different kinds of applications into something that BCUninstaller can easily digest, and decouple highly specialized code from the main application. All of the helpers use CLI to talk with the UninstallTools library, and can be freely used by themselves in batch scripts and such.

See the simplified UninstallTools class diagram below.

![preview](./doc/SimplifiedClassDiagram.png)
