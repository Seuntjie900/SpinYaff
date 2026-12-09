# Building YAF.NET

The full build instructions for YAF.NET v4 are in the wiki:

- [Build with the command line](https://github.com/YAFNET/YAFNET/wiki/Build-with-Command-Line)
- [Build with Visual Studio](https://github.com/YAFNET/YAFNET/wiki/Build-with-Visual-Studio)

## Quick start

Prerequisites: the [.NET 11.0 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and [Node.js](https://nodejs.org/).

```bash
cd yafsrc/YetAnotherForum.NET
npm install
npm run build                           # compile the JS and CSS files (build.js)

cd ..
dotnet build YAF.NET-SqlServer.slnx     # or YAF.NET-MySql / -PostgreSQL / -Sqlite / -SqliteData
```

The data layer is EF Core: `yafsrc/YAFNET.Data/YAFNET.Data.EF` and one provider project per database (`YAFNET.Data.EF.SqlServer`, `.MySql`, `.PostgreSQL`, `.Sqlite`). `YAFNET.Data.Legacy` holds the upgrade from versions before the EF baseline (it still uses the OrmLite code in `yafsrc/ServiceStack`).

The two SQLite solutions build the same application: `YAF.NET-Sqlite.slnx` and `YAF.NET-SqliteData.slnx` both run on Microsoft.Data.Sqlite (also on ARM64, e.g. Windows on ARM, Apple silicon, Raspberry Pi) and only differ in their `appsettings.json`: `ConnectionProviderName` `System.Data.SQLite` or `Microsoft.Data.Sqlite` (see `appsettings-Sqlite.json` and `appsettings-SqliteData.json`), both names work with the same database file.

How to run the unit and UI tests is described in the [tests README](yafsrc/Tests/README.md).
