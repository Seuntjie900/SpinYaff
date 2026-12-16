# Building SpinYaff

SpinYaff is a fork of YAF.NET; the full build instructions for YAF.NET v4 in the YAF.NET wiki mostly apply:

- [Build with the command line](https://github.com/YAFNET/YAFNET/wiki/Build-with-Command-Line)
- [Build with Visual Studio](https://github.com/YAFNET/YAFNET/wiki/Build-with-Visual-Studio)

## Quick start

Prerequisites: the [.NET 11.0 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and [Node.js](https://nodejs.org/).

```bash
cd yafsrc/SpinYaff
npm install
npm run build                           # compile the JS and CSS files (build.js)

cd ..
dotnet build SpinYaff-SqlServer.slnx    # or SpinYaff-MySql / -PostgreSQL / -Sqlite / -SqliteData
```

The data layer is EF Core: `yafsrc/SpinYaff.Data/SpinYaff.Data.EF` and one provider project per database (`SpinYaff.Data.EF.SqlServer`, `.MySql`, `.PostgreSQL`, `.Sqlite`). `SpinYaff.Data.Legacy` holds the upgrade from versions before the EF baseline (it still uses the OrmLite code in `yafsrc/ServiceStack`).

The two SQLite solutions build the same application: `SpinYaff-Sqlite.slnx` and `SpinYaff-SqliteData.slnx` both run on Microsoft.Data.Sqlite (also on ARM64, e.g. Windows on ARM, Apple silicon, Raspberry Pi) and only differ in their `appsettings.json`: `ConnectionProviderName` `System.Data.SQLite` or `Microsoft.Data.Sqlite` (see `appsettings-Sqlite.json` and `appsettings-SqliteData.json`), both names work with the same database file.

How to run the unit and UI tests is described in the [tests README](yafsrc/Tests/README.md).

## Releasing

A release starts when a new version reaches `master`: the release workflow (`.github/workflows/release-master.yml`) reads the version of `yafsrc/SpinYaff/package.json` and, when there is no GitHub release of it yet, builds the zips, creates the release with the notes of the version's section in `CHANGES.md` and pushes the NuGet packages. The UI packages (`SpinYaff.RazorPages`, `SpinYaff.UI.Chat`) are published by the `release-ui` workflow, started by hand.

Nothing increments the version for you. Set it before merging, with the script (Windows PowerShell or PowerShell 7):

```powershell
.\tools\set-version.ps1 5.0.1            # -WhatIf lists the files without changing them
```

A pre-release version has a suffix: `.\tools\set-version.ps1 5.0.3-beta`. The packages and `package.json` get the full version, `AssemblyVersion` and `FileVersion` only the numbers (`5.0.3`), the MySQL package keeps its own `-preview` after it (`5.0.3-beta-preview`), and the release workflow creates a GitHub pre-release, which is not the latest release, so the forums don't offer it as an update.

It writes the version into every file that holds it (`package.json`, `package-lock.json`, the `Directory.Build.props`, every nuspec and its `SpinYaff.*` dependencies, the RazorPages and Chat projects, the release date `AppVersionDate` of `BoardInfo.cs`, which the admin dashboard compares with the latest GitHub release), adds an empty section `# SpinYaff v5.0.1` at the top of `CHANGES.md` and, for a new major version, changes the major version the release workflow accepts. The new version must be higher than the current one, and the script changes nothing if a file does not have the current version. Then fill in the section of `CHANGES.md` (the release fails without it), commit and merge.
