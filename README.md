<p align="center">
  <img src="https://raw.githubusercontent.com/Seuntjie900/SpinYaff/master/yafsrc/SpinYaff/wwwroot/images/Logos/YAFLogo.svg" alt="SpinYaff logo" width="400">
</p>

<p align="center">
  <a href="LICENSE.md"><img src="https://img.shields.io/github/license/Seuntjie900/SpinYaff" alt="license"></a>
  <a href="https://github.com/Seuntjie900/SpinYaff/actions/workflows/build.yml"><img src="https://github.com/Seuntjie900/SpinYaff/actions/workflows/build.yml/badge.svg" alt="build status"></a>
</p>

**SpinYaff** is an open source forum for ASP.NET Core.

> [!NOTE]
> This project is a fork of [YAF.NET (YetAnotherForum.NET)](https://github.com/YAFNET/YAFNET) by Ingo Herbote and the YAF.NET contributors, licensed under the Apache License 2.0. It is modified: the data layer uses EF Core instead of OrmLite (the OrmLite code remains only for upgrading old databases), and the projects, namespaces and packages are renamed from `YAF`/`YAFNET` to `SpinYaff`. The database tables, the configuration keys and the upgrade from YAF.NET databases stay compatible.

See a live YAF.NET forum in action at the [YAF.NET community support forum](https://yetanotherforum.net/Forums).

## Contents

- [Versions](#versions)
- [Quick start with Docker](#quick-start-with-docker)
- [Installation & upgrade](#installation--upgrade)
- [Building from source](#building-from-source)
- [Screenshots](#screenshots)
- [Support](#support)
- [Security](#security)
- [License](#license)

## Versions

| Version   | Platform                       | Branch                                                 | Status         |
|-----------|--------------------------------|--------------------------------------------------------|----------------|
| SpinYaff 4.x   | ASP.NET Core / .NET 10 or 11   | [`master`](https://github.com/Seuntjie900/SpinYaff)      | in development |
| YAF.NET 3.2.x  | ASP.NET / .NET Framework 4.8.1 | [`netfx` of YAF.NET](https://github.com/YAFNET/YAFNET/tree/netfx) | upstream |

SpinYaff supports the following databases:

- Microsoft SQL Server
- MySQL / MariaDB
- PostgreSQL
- SQLite with Microsoft.Data.Sqlite; the connection provider name can be one of two:
  - `System.Data.SQLite` (`SpinYaff-Sqlite.slnx`, release package `YAF.Sqlite`)
  - `Microsoft.Data.Sqlite` (`SpinYaff-SqliteData.slnx`, release package `YAF.SqliteData`), which also runs on ARM64 (e.g. Windows on ARM, Apple silicon, Raspberry Pi)

  Both use the same database file format, so a forum can switch between them.

YAF.NET 4.x can run inside an **Umbraco** 18 site: the [YAF.Umbraco.Plugins.Forums project](https://github.com/YAFNET/YAF.Umbraco.Plugins.Forums) (NuGet package [`YAFNET.Umbraco.Forums`](https://www.nuget.org/packages/YAFNET.Umbraco.Forums)) serves the forum under `/Forums`, with single sign-on through Umbraco Members.

YAF.NET 3.x is also available as a module for these CMSs:

- **DNN** (DotNetNuke): see the [YAFNET-DNN project](https://github.com/YAFNET/YAFNET-DNN).
- **mojoPortal**: see the [YAFNET-mojoPortal project](https://github.com/YAFNET/YAFNET-mojoPortal).

Release notes are in [CHANGES.md](CHANGES.md).

## Quick start with Docker

The Docker Compose files build or use the image `yafnet/yafnet` (the prebuilt images on [Docker Hub](https://hub.docker.com/r/yafnet/yafnet) are those of YAF.NET), with a Docker Compose file for each database provider. From the `yafsrc` folder:

```bash
docker compose -f docker-compose-SqlServer.yml up -d
```

Then open <http://localhost:8001>. On the first start you are taken to the installation wizard, which creates the database tables and the admin account.

> [!IMPORTANT]
> Change the default database password `MyPass@word` in the compose file before starting the stack.

Compose files for MySQL, PostgreSQL and SQLite, configuration via environment variables, mail setup and data volumes are described in the [Docker guide](https://github.com/YAFNET/YAFNET/wiki/Docker).

## Installation & upgrade

The YAF.NET documentation mostly applies to SpinYaff:

- [New installation](https://github.com/YAFNET/YAFNET/wiki#getting-started) (IIS, Linux with nginx, Docker)
- [Upgrade YAF.NET v4 to a newer v4 version](https://github.com/YAFNET/YAFNET/wiki/Upgrade-YAF.NET-v4.x.x) (IIS, Linux, Docker, NuGet)
- [Upgrade from YAF.NET 3.x or older](https://github.com/YAFNET/YAFNET/wiki/Upgrade-to-YAF-v4)
- [Troubleshooting](https://github.com/YAFNET/YAFNET/wiki/Troubleshooting)

### Install without the wizard

The values of the install wizard can come from the configuration (section `BoardConfiguration:Install`): when they are set, the forum installs itself on the first request (also a request of the install wizard), nobody can use the wizard before. Like every setting, they can be in the `appsettings.json`, in the user secrets (development) or in environment variables:

| Key | |
| --- | --- |
| `ForumName`, `ForumEmail` | needed |
| `AdminUserName`, `AdminEmail`, `AdminPassword` | needed, the host admin |
| `ForumDescription` | optional |
| `Culture` | optional, default `en-US` |
| `ForumBaseUrlMask` | optional, default the address of the first request |

```bash
# environment variables (e.g. in the docker-compose file), "__" separates the sections
BoardConfiguration__Install__ForumName="My Forum"
BoardConfiguration__Install__ForumEmail=forum@example.com
BoardConfiguration__Install__AdminUserName=Admin
BoardConfiguration__Install__AdminEmail=admin@example.com
BoardConfiguration__Install__AdminPassword=...

# or user secrets (development)
cd yafsrc/SpinYaff
dotnet user-secrets set "BoardConfiguration:Install:AdminPassword" "..." --project SpinYaff-SqlServer.csproj
```

The values are only used while no forum is installed: remove the password after the first start. If a value is missing or the install fails, the error is logged and the install wizard is shown.

More documentation can be found in the [YAF.NET GitHub wiki](https://github.com/YAFNET/YAFNET/wiki).

## Building from source

Prerequisites: the [.NET 11.0 SDK](https://dotnet.microsoft.com/download) and [Node.js](https://nodejs.org/).

```bash
cd yafsrc/SpinYaff
npm install
npm run build                           # compile the JS and CSS files (build.js)

cd ..
dotnet build SpinYaff-SqlServer.slnx    # or SpinYaff-MySql / -PostgreSQL / -Sqlite / -SqliteData
```

See [BUILDING.md](BUILDING.md) and the YAF.NET wiki for the full instructions: [command line](https://github.com/YAFNET/YAFNET/wiki/Build-with-Command-Line) and [Visual Studio](https://github.com/YAFNET/YAFNET/wiki/Build-with-Visual-Studio). How to run the unit and UI tests is described in the [tests README](yafsrc/Tests/README.md).

## Screenshots

**Board index**

![Board index](https://raw.githubusercontent.com/YAFNET/YAFNET/master/yafsrc/YetAnotherForum.NET/wwwroot/assets/main.webp)

**Forum**

![Forum](https://raw.githubusercontent.com/YAFNET/YAFNET/master/yafsrc/YetAnotherForum.NET/wwwroot/assets/forum.webp)

**Topic**

![Topic](https://raw.githubusercontent.com/YAFNET/YAFNET/master/yafsrc/YetAnotherForum.NET/wwwroot/assets/topic.webp)

**Admin control panel**

![Admin control panel](https://raw.githubusercontent.com/YAFNET/YAFNET/master/yafsrc/YetAnotherForum.NET/wwwroot/assets/admin.webp)

## Support

- Report bugs and request features of SpinYaff in the [issue tracker of the fork](https://github.com/Seuntjie900/SpinYaff/issues), not at YAF.NET.
- For YAF.NET itself: the [YAF.NET support forum](https://yetanotherforum.net/Forums) and the [YAF.NET issue tracker](https://github.com/YAFNET/YAFNET/issues).
- Read the [YAF.NET wiki](https://github.com/YAFNET/YAFNET/wiki) for documentation.

## Security

Please do **not** report security vulnerabilities in public issues. See [SECURITY.md](SECURITY.md) for how to report them.

## License

SpinYaff, like YAF.NET, is licensed under the [Apache License 2.0](LICENSE.md). YAF.NET is © Ingo Herbote and the YAF.NET contributors; the copyright headers of the source files are kept.
