![SpinYaff logo](https://raw.githubusercontent.com/Seuntjie900/SpinYaff/master/yafsrc/SpinYaff/wwwroot/images/Logos/YAFLogo.svg)

[![License](https://img.shields.io/github/license/Seuntjie900/SpinYaff)](https://github.com/Seuntjie900/SpinYaff/blob/master/LICENSE.md)
[![NuGet](https://img.shields.io/nuget/v/SpinYaff.Core.svg)](https://www.nuget.org/packages/SpinYaff.Core)

**SpinYaff** is an open source forum for ASP.NET Core. This package is one of the libraries that make up SpinYaff 4.x.

SpinYaff is a fork of [YAF.NET (YetAnotherForum.NET)](https://github.com/YAFNET/YAFNET) by Ingo Herbote, modified to use EF Core for its data layer. See a live YAF.NET forum at the [YAF.NET community support forum](https://yetanotherforum.net/Forums).

## Packages

| Package | Description |
|---------|-------------|
| [SpinYaff.RazorPages](https://www.nuget.org/packages/SpinYaff.RazorPages) | The forum UI (Razor Pages Class Library). Start here to add SpinYaff to your application. |
| [SpinYaff.Core](https://www.nuget.org/packages/SpinYaff.Core) | Core library: services, events, mail, search, ... |
| [SpinYaff.Web](https://www.nuget.org/packages/SpinYaff.Web) | Web helpers, controllers and tag helpers |
| [SpinYaff.Types](https://www.nuget.org/packages/SpinYaff.Types) | Models, interfaces and constants |
| [SpinYaff.Configuration](https://www.nuget.org/packages/SpinYaff.Configuration) | Configuration library |
| [SpinYaff.Data.EF](https://www.nuget.org/packages/SpinYaff.Data.EF) | EF Core data layer, used by the provider packages |
| [SpinYaff.Data.EF.SqlServer](https://www.nuget.org/packages/SpinYaff.Data.EF.SqlServer) | Data provider for Microsoft SQL Server |
| [SpinYaff.Data.EF.MySql](https://www.nuget.org/packages/SpinYaff.Data.EF.MySql) | Data provider for MySQL / MariaDB |
| [SpinYaff.Data.EF.PostgreSQL](https://www.nuget.org/packages/SpinYaff.Data.EF.PostgreSQL) | Data provider for PostgreSQL |
| [SpinYaff.Data.EF.Sqlite](https://www.nuget.org/packages/SpinYaff.Data.EF.Sqlite) | Data provider for SQLite (Microsoft.Data.Sqlite, also runs on ARM64) |
| [SpinYaff.Data.Legacy](https://www.nuget.org/packages/SpinYaff.Data.Legacy) | Upgrade of databases from versions before the EF Core baseline, needed by every application |

The optional chat UI is the forum extension SpinYaff.UI.Chat (see its README; it replaces the YAF.NET package YAFNET.UI.Chat and copies its messages).

## Getting started

Install the forum UI, one data provider and the upgrade package:

```cmd
dotnet add package SpinYaff.RazorPages
dotnet add package SpinYaff.Data.EF.SqlServer
dotnet add package SpinYaff.Data.Legacy
```

Then register the forum in your `Program.cs` as described in the [SpinYaff.RazorPages readme](https://www.nuget.org/packages/SpinYaff.RazorPages#readme-body-tab).

## Documentation

- [Source code](https://github.com/Seuntjie900/SpinYaff)
- The YAF.NET documentation mostly applies: [installation](https://github.com/YAFNET/YAFNET/wiki#getting-started), [upgrade from YAF.NET 3.x or older](https://github.com/YAFNET/YAFNET/wiki/Upgrade-to-YAF-v4), [troubleshooting](https://github.com/YAFNET/YAFNET/wiki/Troubleshooting)

## Support

- Report bugs and request features of SpinYaff in the [issue tracker of the fork](https://github.com/Seuntjie900/SpinYaff/issues), not at YAF.NET.

## License

SpinYaff, like YAF.NET, is licensed under the [Apache License 2.0](https://github.com/Seuntjie900/SpinYaff/blob/master/LICENSE.md).
