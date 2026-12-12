<p align="center">
  <img src="https://raw.githubusercontent.com/Seuntjie900/SpinYaff/master/docs/images/SpinYaffLogo.png" alt="SpinYaff logo" width="320">
</p>

<p align="center">
  <a href="LICENSE.md"><img src="https://img.shields.io/github/license/Seuntjie900/SpinYaff" alt="license"></a>
  <a href="https://github.com/Seuntjie900/SpinYaff/actions/workflows/build.yml"><img src="https://github.com/Seuntjie900/SpinYaff/actions/workflows/build.yml/badge.svg" alt="build status"></a>
</p>

**SpinYaff** is a forum for ASP.NET Core that is made to be built on. It is a fork of
[YAF.NET (YetAnotherForum.NET)](https://github.com/YAFNET/YAFNET), reworked so a website can use the forum as its base:
your own pages, tables, services and notifications sit next to the forum's, use its users, permissions and data, and
survive forum upgrades.

> [!IMPORTANT]
> **Just want a forum? Use the official [YAF.NET](https://github.com/YAFNET/YAFNET).** It is the mature, supported
> product, with its own releases, documentation and community. SpinYaff is for developers who build a website or an
> application on top of a forum and need the extension points described below.
>
> **The YAF.NET community and its [support forum](https://yetanotherforum.net/Forums) can't help with SpinYaff.** The
> code has changed too much. Please don't ask about SpinYaff there; use the
> [SpinYaff issue tracker](https://github.com/Seuntjie900/SpinYaff/issues) instead.

## Contents

- [What is different from YAF.NET](#what-is-different-from-yafnet)
- [What stays the same](#what-stays-the-same)
- [Versions and databases](#versions-and-databases)
- [Quick start with Docker](#quick-start-with-docker)
- [Installation and upgrade](#installation-and-upgrade)
- [Building from source](#building-from-source)
- [Support](#support)
- [Security](#security)
- [License](#license)

## What is different from YAF.NET

YAF.NET is a complete forum. Its pages, controllers and views read the database directly, and adding your own
features means changing the forum's code. SpinYaff turns it into a base you can build on without forking it again:

| Change | Why |
|---|---|
| **A service layer.** Pages, controllers and views no longer touch the database; they call services (`ITopicQueryService`, `IPostingService`, `IModerationService`, the admin services, ...). A layering test fails the build if a page or view reads the database directly. | Your code uses the same services as the forum, with the same permission checks, caching and events, instead of copying SQL. |
| **A supported public API.** The types you may use are listed in [docs/api/public-api.txt](docs/api/public-api.txt) and checked by a test; everything else is internal. | You know what won't break when SpinYaff is upgraded. |
| **Forum extensions.** One `IForumExtension` class adds pages, menu entries, texts, policies, settings and services ([docs/extensions.md](docs/extensions.md)). | Your features live in your own project, not in a patched copy of the forum. |
| **Page security for custom pages.** Extension pages, controllers and services use the forum's access rules (roles, moderators, forum rights, ownership) as ASP.NET Core authorization policies. | Your pages are protected like the built-in ones. |
| **Custom notifications.** Extensions define their own notification types, shown in the bell and on the notification page and sent by e-mail and push. | Your features can notify members like the forum does. |
| **EF Core instead of OrmLite.** The data layer is EF Core on SQL Server, MySQL/MariaDB, PostgreSQL and SQLite. Extensions get their own `DbContext` on the forum's database, with their own migrations, read-only joins to forum tables and one transaction across both. | A mainstream, documented data layer for your own tables. The [benchmark](docs/perf/ormlite-vs-efcore.md) found EF Core as fast as OrmLite or faster. |
| **System.Text.Json** instead of Newtonsoft.Json for the forum's own JSON. | The serializer ASP.NET Core itself uses. |
| **Telemetry and logging.** Serilog logs, and OpenTelemetry traces and logs exported over OTLP (e.g. to SigNoz): a span for every service call, request and database command, with exceptions recorded ([docs/telemetry.md](docs/telemetry.md)). | You can see what the forum and your code do in production. Nothing is exported unless you configure an endpoint. |
| **Chat as an extension.** The chat is the extension `SpinYaff.UI.Chat`, with its own table. | It is a working example of an extension with its own data. |
| **New name and packages.** Projects, namespaces and NuGet packages are `SpinYaff.*` instead of `YAF.*`/`YAFNET.*`, with a new logo. | The packages can't be confused with the official YAF.NET ones. |

## What stays the same

- **The forum itself**: boards, forums, topics, posts, private messages, polls, attachments, albums, reputation,
  achievements, moderation, the admin control panel, themes and the 25 languages.
- **The database**: the tables of a YAF.NET 4 forum. A YAF.NET database can be upgraded to SpinYaff, including
  databases from YAF.NET 1.x, 2.x and 3.x (SQL Server).
- **The configuration keys** (`BoardConfiguration`, connection strings), cookies and URLs.
- **The license**: Apache License 2.0, with the copyright of YAF.NET kept.

Release notes are in [CHANGES.md](CHANGES.md).

## Versions and databases

| Version | Platform | Branch | Status |
|---|---|---|---|
| SpinYaff 5.x | ASP.NET Core / .NET 10 or 11 | [`master`](https://github.com/Seuntjie900/SpinYaff) | in development |

Databases:

- Microsoft SQL Server
- MySQL / MariaDB
- PostgreSQL
- SQLite with Microsoft.Data.Sqlite. The connection provider name can be one of two:
  - `System.Data.SQLite` (`SpinYaff-Sqlite.slnx`, release package `SpinYaff.Sqlite`)
  - `Microsoft.Data.Sqlite` (`SpinYaff-SqliteData.slnx`, release package `SpinYaff.SqliteData`), which also runs on
    ARM64 (e.g. Windows on ARM, Apple silicon, Raspberry Pi)

  Both use the same database file format, so a forum can switch between them.

The CMS integrations of YAF.NET (Umbraco, DNN, mojoPortal) are not available for SpinYaff.

## Quick start with Docker

The Docker Compose files in `yafsrc` build the image, one file per database. From the `yafsrc` folder:

```bash
docker compose -f docker-compose-SqlServer.yml up -d
```

Then open <http://localhost:8001>. On the first start the installation wizard creates the database tables and the
admin account.

> [!IMPORTANT]
> Change the default database password `MyPass@word` in the compose file before starting the stack.

The compose files still name the image `yafnet/yafnet`. The prebuilt images of that name on Docker Hub are YAF.NET's,
not SpinYaff's: build the image yourself.

## Installation and upgrade

Installing and upgrading work like in YAF.NET 4, so most of the
[YAF.NET wiki](https://github.com/YAFNET/YAFNET/wiki) applies: [new installation](https://github.com/YAFNET/YAFNET/wiki#getting-started)
(IIS, Linux with nginx, Docker), [upgrade from YAF.NET 3.x or older](https://github.com/YAFNET/YAFNET/wiki/Upgrade-to-YAF-v4)
and [troubleshooting](https://github.com/YAFNET/YAFNET/wiki/Troubleshooting). Questions about SpinYaff go to the
[SpinYaff issue tracker](https://github.com/Seuntjie900/SpinYaff/issues), not to YAF.NET.

### Install without the wizard

The values of the install wizard can come from the configuration (section `BoardConfiguration:Install`). When they are
set, the forum installs itself on the first request, and nobody can use the wizard before. Like every setting, they can
be in the `appsettings.json`, in the user secrets (development) or in environment variables:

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

The values are only used while no forum is installed: remove the password after the first start. If a value is
missing or the install fails, the error is logged and the install wizard is shown.

## Building from source

Prerequisites: the [.NET 11.0 SDK](https://dotnet.microsoft.com/download) and [Node.js](https://nodejs.org/).

```bash
cd yafsrc/SpinYaff
npm install
npm run build                           # compile the JS and CSS files (build.js)

cd ..
dotnet build SpinYaff-SqlServer.slnx    # or SpinYaff-MySql / -PostgreSQL / -Sqlite / -SqliteData
```

See [BUILDING.md](BUILDING.md) for the full instructions, and the [tests README](yafsrc/Tests/README.md) for the unit,
integration and UI tests. To build on SpinYaff, start with [docs/extensions.md](docs/extensions.md) and the sample
extension in `yafsrc/samples`.

## Support

- Bugs, questions and feature requests: the [SpinYaff issue tracker](https://github.com/Seuntjie900/SpinYaff/issues).
- The YAF.NET support forum and issue tracker are for YAF.NET only. They can't help with SpinYaff.

## Security

Please do **not** report security vulnerabilities in public issues. See [SECURITY.md](SECURITY.md) for how to report
them.

## License

SpinYaff, like YAF.NET, is licensed under the [Apache License 2.0](LICENSE.md). YAF.NET is © Ingo Herbote and the
YAF.NET contributors; the copyright headers of the source files are kept.
