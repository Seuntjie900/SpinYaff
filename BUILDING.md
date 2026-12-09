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
