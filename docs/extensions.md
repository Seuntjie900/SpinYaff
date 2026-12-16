# Building a forum extension

An extension adds pages, menu entries, texts, policies, settings and services to SpinYaff without changing the
forum. It is a class that implements `IForumExtension` (`SpinYaff.Core.Extensibility`), registered in the website's
`Program.cs`:

```csharp
builder.Services.AddYafCore(builder.Configuration, "/")
       .AddForumExtension<ContentExtension>();
```

The registration is explicit: the extension's assembly does not need a `SpinYaff*.dll` file name. Its assembly is
scanned like the assemblies of the forum, so `[ExportService]` classes, Autofac modules, page security rules and
navigation contributors in it are registered.

## The extension class

```csharp
public sealed class ContentExtension : IForumExtension
{
    // the prefix of the page keys, language pages, settings and tables of the extension
    public string Name => "Content";

    public Version Version => new(1, 0);

    // optional: services for Microsoft DI (Autofac takes them over)
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IContentStore, ContentStore>();
    }

    // optional: Autofac registrations
    public void ConfigureContainer(ContainerBuilder builder)
    {
    }

    // the parts of the extension
    public void ConfigureForum(IForumExtensionBuilder forum)
    {
        forum.AddPages(typeof(ContentExtension).Assembly)
             .AddNavigation<ContentNavigation>()
             .AddLanguageResources(typeof(ContentExtension).Assembly, "Content.Languages")
             .AddPolicies(o => o.AddPolicy("Content.Review", p => p.AddRequirements(new ForumRoleRequirement("Reviewers"))))
             .AddSettings<ContentSettings>()
             .AddPageSecurityRule<ContentClosedRule>();
    }

    // optional: the first start for a board, and later versions
    public async Task InstallAsync(IForumExtensionContext context) { /* create a category, a group, ... */ }

    public async Task UpgradeAsync(IForumExtensionContext context, Version from) { }
}
```

`ConfigureServices` gets the configuration of the website when the host registered it as an instance (the
default of `WebApplication.CreateBuilder`); otherwise it is `null`.

## The plugins folder

An extension can also be installed without changing `Program.cs`: copy its class library (with its dependencies) into
a sub folder of the `Plugins` folder of the website (`BoardConfiguration:PluginsFolder`, a relative path is relative
to the application folder) and restart the application. Every library in the folder that references a `SpinYaff.*`
assembly is loaded, and its public `IForumExtension` classes with a constructor without parameters are registered
like `AddForumExtension`. An extension that is also registered in `Program.cs` is registered once. The `wwwroot`
folder next to the library is served at `/plugins/<assembly name>/` (the static web assets of a Razor class library,
`_content/...`, only work for a library the website references).

A library in the folder runs with the rights of the forum: only the host should be able to write to the folder.

## Pages

Razor pages with a `[ForumPageDescriptor("Content/Review")]` attribute (see the 30-01 page registry) become forum
pages: links (`LinkBuilder`), short routes, the active menu entry and the page security
(`Audience`, `RequiredRoles`, `RequiredForumRight`, `Policy`) work like for the forum's own pages. Pages in a
Razor class library (RCL) are added as an application part by `AddPages` (unless the website references the
library already and ASP.NET Core found it), and the assembly is added to the forum's page registry. The pages of
an RCL are compiled with the library's own `Pages/_ViewImports.cshtml`, not the website's: add the tag helpers
there (`@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers`, `@addTagHelper SpinYaff.Web.TagHelpers.*, SpinYaff.Web`). The
layout of the forum (`_ViewStart`) applies. Put the pages where the forum's pages are: `Pages/` for a forum at the
root, `Areas/Forums/Pages/` for a forum in an area. See `yafsrc/samples/SpinYaff.Sample.Extension`.

## Menu entries

An `INavigationContributor` returns `NavItem`s for `NavMenu.Main`, `User`, `Admin`, `Host` or `Footer`. The forum
shows only the entries the user may see (audience of the page, `Policy`, `Visible`).

## Texts

`AddLanguageResources(assembly, prefix)` reads the embedded resources `<prefix>.<language>.json` (the forum's
language file format); `AddLanguageFiles(directory)` reads files from a folder. The pages of an extension are
added to the forum's pages; a page name the forum already has is skipped with a warning, so use the extension name
as the page prefix (`CONTENT_REVIEW`). An extension without a file of the board's language falls back to its
`english.json`.

## Policies and authorization

`AddPolicies` adds ASP.NET Core authorization policies; the forum's requirements (`ForumRoleRequirement`,
`ForumModeratorRequirement`, `ForumRightRequirement`, `OwnerRequirement`, ...) are evaluated for the forum user of
the request. Use them on pages (`Policy`), on controllers (`[ForumSecurity]`) and with `IAuthorizationService`.

## Settings

`AddSettings<TSettings>()` registers a class with public read/write properties of a simple type (string, int,
long, bool, double, decimal, enum, and their nullable forms). `IExtensionSettingsService` reads and writes them:

```csharp
var settings = this.Get<IExtensionSettingsService>().Get<ContentSettings>();   // the current board
this.Get<IExtensionSettingsService>().Save(settings);
```

They are stored in the `Registry` table as `<extension>.<property>` (lower case). A value of the board overrides
a value of all boards (`BoardID` null); a stored value that can't be converted keeps the default of the class.

## Notifications

`AddNotificationTypes(...)` registers the notification types of the extension (or `AddNotificationTypes<T>()` with
an `INotificationTypeProvider`). Prefix the key with the extension (`Hello.Waved`). A type says which channels it
supports (`InApp`, `Email`, `Push`), which are on by default and which a user can't switch off; the users change
the others in their notification settings, and the admins can switch a channel off for the board.

```csharp
public static NotificationType Waved => new()
    {
        Key = "Hello.Waved",
        Category = "Hello",
        Supported = NotificationChannels.InApp | NotificationChannels.Push,
        DefaultEnabled = NotificationChannels.InApp,
        TextPage = "HELLO",
        TitleTag = "NOTIFY_WAVED",           // the name of the type in the settings
        InboxTextTag = "NOTIFY_WAVED_MSG",   // "{0} waved at you: {1}"
        Icon = "hand-sparkles",
        PayloadType = typeof(WavePayload)
    };
```

Send one with `INotificationService`:

```csharp
await this.Get<INotificationService>().SendAsync(new NotificationRequest
    {
        TypeKey = "Hello.Waved",
        Recipients = RecipientSpec.Admins(),
        FromUserId = this.PageBoardContext.PageUserID,
        Entity = new EntityRef("Hello.Page", "Public"),
        Url = this.Url.Page("/Hello/Public"),
        Payload = new WavePayload { Title = "Hello" }
    });
```

- The recipients are users (`User`, `Users`), a role (`Role`, `Admins`), the moderators or watchers of a forum or
  topic, an e-mail address (`Email`), a resolver of the extension (`Custom`) or a `Union` of them.
- The notification list shows `InboxTextTag` with the sender (`{0}`) and the payload's `Title` linked to `Url`
  (`{1}`). For another text, set `RendererType` to an `INotificationRenderer` of the extension. Only links on the
  forum (`/...`) and http(s) links are used.
- `MarkReadAsync(userId, entity)` marks the notifications of the user about the entity as read, for example when the
  user opens the page it links to.
- An e-mail needs a template (`EmailTemplate`) in the `TEMPLATES` page of the language files. An extension can't add
  texts to the forum's pages, so for now its types use the in-app and push channels only.

## Install and upgrade

On the first request after the start, once the forum is installed and upgraded, each extension is installed or
upgraded for each board. The installed version is stored in the board's registry as `ext.<name>.version`:

- no version: `InstallAsync`;
- a lower version: `UpgradeAsync(context, from)`;
- an exception is logged and the version is not stored, so the next start tries again.

The context has the `BoardId`, a `SystemActor` for the board (for the forum's services that need an actor) and the
service locator (`context.Get<IGroupAdminService>()`, `context.Get<IForumAdminService>()`, ...). A board created
later gets the extension at the next start of the application.

## Tables of the extension

An extension with its own data has an EF Core context on the forum's database (50-15). Reference
`SpinYaff.Data.EF`, and for the migrations `Microsoft.EntityFrameworkCore.Design` and `SpinYaff.Data.EF.Sqlite`, both
with `PrivateAssets="all"`. The sample extension (`Data/HelloDbContext.cs`) and the chat (`SpinYaff.UI.Chat`) show it.

```csharp
public sealed class ContentDbContext(DbContextOptions<ContentDbContext> options) : YafExtensionDbContext(options)
{
    public DbSet<Submission> Submissions => this.Set<Submission>();

    public DbSet<User> Users => this.Set<User>();   // a forum table to join, read-only

    protected override void OnExtensionModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Submission>(s => s.ToTable("Submission"));
    }
}

// in ConfigureForum
forum.AddDbContext<ContentDbContext>();
```

- The tables of the extension get the qualifier and the name of the extension: `yaf_Content_Submission`. The forum
  entities the context uses (as a `DbSet`, or as the target of a navigation or foreign key) map to the forum's
  tables and are never changed by the extension's migrations; the other forum entities are not in its model.
- The migrations are in the extension's assembly, with their own history table (`yaf___EFMigrationsHistory_Content`).
  Generate them with a design-time factory on SQLite, then change the base class of each migration to
  `YafExtensionMigration`, which adapts the column types to the forum's database when it runs, so one set of
  migrations works on SQL Server, MySQL, PostgreSQL and SQLite:

  ```csharp
  internal class ContentDesignTimeFactory : IDesignTimeDbContextFactory<ContentDbContext>
  {
      public ContentDbContext CreateDbContext(string[] args) =>
          new(SqliteYafDesignTime.CreateOptions<ContentDbContext>("Content"));
  }
  ```

  ```cmd
  dotnet ef migrations add Initial -p <extension project> -s <extension project>
  ```

  Raw SQL in a migration (`migrationBuilder.Sql`) is not adapted: write it for every database.
- The migrations run on every start, after the forum's own install or upgrade and before `InstallAsync` /
  `UpgradeAsync` of the extension. If they fail, the error is logged and the extension is not installed or upgraded
  until the next start.
- Create a context per operation with `IYafExtensionDbContextFactory<ContentDbContext>` (`CreateDbContext()`, then
  dispose it). Like the forum's contexts they don't track the entities they read: write with `Add`, `Update`,
  `Remove` or `ExecuteUpdate` / `ExecuteDelete`.
- A foreign key to a forum table works, but the forum deletes its rows (a user, a topic) without knowing the
  extension's tables: use `OnDelete(DeleteBehavior.Cascade)`, or no foreign key (the chat joins on the user id).
- `ForumTable("ChatMessage")` gives the delimited name of a table with the qualifier for raw SQL,
  `ForumTableExistsAsync(name)` whether it exists.

**One transaction for the forum and the extension.** `IYafUnitOfWork.ExecuteAsync` runs an action in one
transaction: the forum's stores and repositories and the extension contexts created inside it share its connection
and transaction, commit together when the action returns and roll back when it throws.

```csharp
await this.Get<IYafUnitOfWork>().ExecuteAsync(async token =>
{
    // a write of the forum: a service, or a repository
    await this.GetRepository<Registry>().InsertAsync(new Registry { Name = "content.last", Value = "1", BoardID = 1 }, token: token);

    // a write of the extension
    await using var db = this.Get<IYafExtensionDbContextFactory<ContentDbContext>>().CreateDbContext();
    db.Submissions.Add(submission);
    await db.SaveChangesAsync(token);
});
```

The action may run more than once (a retry of the database connection, e.g. on PostgreSQL), so it should do nothing
outside the database it can't repeat. The forum's events and cache updates of the writes happen at once, also when
the transaction is rolled back later.

## Static files

Put CSS, scripts and images in the `wwwroot` folder of a Razor class library. ASP.NET Core serves them at
`_content/<assembly name>/...`, for example `~/_content/Content.Forum/css/content.css`.

## A mail provider

By default the forum sends its mails to the mail server of the `MailConfiguration` section (SMTP). To send them
another way, e.g. with the HTTP API of a mail service, implement `IMailSender` (`SpinYaff.Types.Interfaces.Services`)
and register it in `Program.cs` or in `ConfigureServices` of an extension:

```csharp
builder.Services.AddYafCore(builder.Configuration, "/")
       .AddForumMailSender<ApiMailSender>();
```

The provider is a single instance (thread safe), created with the services it needs. The mail queue stays the same:
the mails are queued, sent in batches of 50 by `SendAsync`, sent again later after a temporary error, and the limit
per hour (`MailConfiguration:MaxMailsPerHour`) and the Host > Mail Queue page still apply. `SendAsync` reports a
`MailSendResult` for every mail it tried:

```csharp
public sealed class ApiMailSender(HttpClient http) : IMailSender
{
    public DateTimeOffset? PausedUntil => null;

    public async Task SendAsync(
        IReadOnlyList<MimeMessage> messages,
        Func<int, MailSendResult, Task> onResult,
        CancellationToken cancellationToken = default)
    {
        for (var i = 0; i < messages.Count; i++)
        {
            var response = await http.PostAsync("send", ToContent(messages[i]), cancellationToken);

            await onResult(i, response.StatusCode switch
            {
                _ when response.IsSuccessStatusCode => new MailSendResult(MailSendOutcome.Sent),
                HttpStatusCode.TooManyRequests => new MailSendResult(MailSendOutcome.Throttled),
                HttpStatusCode.BadRequest => new MailSendResult(MailSendOutcome.Permanent, new Exception("refused")),
                _ => new MailSendResult(MailSendOutcome.Temporary, new Exception($"{response.StatusCode}"))
            });

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                return; // the other mails are sent after the pause
            }
        }
    }
}
```

`Throttled` stops the sending for an hour, or until `PausedUntil` when the provider tells it. The mails it did not
report are released and sent later.

## Telemetry and logging

The forum logs with Serilog and can export traces and logs with OpenTelemetry (OTLP), e.g. to SigNoz: see
[telemetry.md](telemetry.md). An extension logs through `ILogger` as usual; its log entries are exported with the
ones of the forum. For spans of its own it starts activities on its own `ActivitySource` and adds the source with
`builder.Services.ConfigureOpenTelemetryTracerProvider(t => t.AddSource("MyExtension"))`.

## What you can use

The public API of the forum is what an extension or a custom page compiles against. Every supported type, with its
public and protected members, is listed in [`docs/api/public-api.txt`](api/public-api.txt); a test compares that file
with the assemblies, so every change to the API shows up there.

**Supported namespaces** (all public types in them, except the ones marked `[EditorBrowsable(Never)]`):

- `SpinYaff.Types.Attributes`, `SpinYaff.Types.Constants`, `SpinYaff.Types.Flags`, `SpinYaff.Types.Models`, `SpinYaff.Types.Navigation`,
  `SpinYaff.Types.Notifications`, `SpinYaff.Types.Pages`
- `SpinYaff.Types.Interfaces`, `SpinYaff.Types.Interfaces.Events`, `SpinYaff.Types.Interfaces.Services` (the services, see the
  [services catalogue](refactor-plan/services-catalogue.md))
- `SpinYaff.Types.Objects`, `SpinYaff.Types.Objects.Commands.Accounts`, `.Admin`, `.Posting`, `.Profiles`,
  `SpinYaff.Types.Objects.Language`, `SpinYaff.Types.Objects.Model`
- `SpinYaff.Core.Extensibility` (`IForumExtension` and its context), `SpinYaff.Core.Security.Authorization` (the policies)

**Supported types of the extension data** (`SpinYaff.Data.EF`, `SpinYaff.Data.EF.Sqlite`): `YafExtensionDbContext`,
`IYafExtensionDbContextFactory<T>`, `AddDbContext<T>()` (`ForumExtensionBuilderDataExtensions`), `YafExtensionMigration`,
`IYafUnitOfWork` and `SqliteYafDesignTime`. The rest of these assemblies is unsupported.

**Supported types in other namespaces:** the page base classes `ForumPage` and `CustomForumPage`, `BoardContext`
and `UserPageBase` (without the members marked `[EditorBrowsable(Never)]`), `BoardSettings`, the page security
contracts (`ForumSecurityAttribute`, `IPageSecurityRule`, `PageSecurityContext`), the language sources
(`EmbeddedLanguageResourceSource`, `FileLanguageResourceSource`), `ISettingsAdminService` with
`SaveBoardSettingsCommand`, the startup extensions (`AddYafCore`, `UseYafCore`, ...), the event proxies an extension
handles (`PostPublishedEvent`, `UserRegisteredEvent`, ...), and the HTML and tag helpers used in custom pages
(`DisplayDateTime`, `Icon`, `LocalizedText`, `UserLink`; the `<alert>` tag helper, the button helper on `<button>`
and `<a>`, and the forum page link `<a yaf-page="...">`). `public-api.txt` has
the full list.

**Implement or call.** The interfaces an extension implements are the extension points: `IForumExtension`,
`INavigationContributor`, `IPageSecurityRule`, `IForumRequirement`, `ILanguageResourceSource`,
`INotificationTypeProvider`, `INotificationChannel`, `IRecipientResolver`, `INotificationRenderer`,
`IExternalLinkRenderer` and `IHandleEvent<T>` / `IHandleEventAsync<T>`. The other interfaces, the services above all,
are implemented by the forum only: call them, don't implement them.

## Versioning

The forum's packages (`SpinYaff.Types`, `SpinYaff.Configuration`, `SpinYaff.Core`, `SpinYaff.Web`, the `SpinYaff.Data.*`
providers, `SpinYaff.RazorPages`, `SpinYaff.UI.Chat`) share one version and depend on each other's exact version; update
them together. The supported API follows semantic versioning:

- **Major**: a breaking change to the supported API.
- **Minor**: new supported API, extension points, settings; schema migrations that only add.
- **Patch**: fixes without API changes.

**Breaking** (only in a major release): removing or renaming a supported type, member, parameter or enum value;
changing a signature, return type, base type or generic constraint; sealing a type; making a property read only;
adding a member without a default implementation to an extension point (the interfaces above); changing behaviour
callers rely on (the access checks of a service, the failure it returns, the events it raises, the meaning of a page
key or route, the defaults of a notification type); removing or renaming a column of a supported model or a board
setting.

**Not breaking**: new types, members and overloads; new members of interfaces that only the forum implements; new
optional parameters at the end of methods that only the forum implements; new enum values (except in `[Flags]` enums
an extension stores); new settings and columns.

**Deprecation.** A supported member that goes away is marked `[Obsolete("Use X; removed in N.0")]` for at least one
minor release and removed in the next major.

The unsupported types (below) can change in a minor release; the internal types in any release.

## Unsupported namespaces

An extension compiles against the public API: the supported namespaces and types, listed with their members in
[`docs/api/public-api.txt`](api/public-api.txt). Everything else is public only because the forum's own assemblies,
its views or a framework need it. It can change or become `internal` in any release, without notice.

Types marked `[EditorBrowsable(EditorBrowsableState.Never)]` are unsupported, even in a supported namespace.
IntelliSense hides them when the forum comes from the NuGet packages.

The public types of these namespaces are unsupported, except the supported types `public-api.txt` lists from them
(for example `CustomForumPage`, `ForumPage`, `BoardContext`, `BoardSettings` and the tag and HTML helpers):

- `SpinYaff.Configuration`, `SpinYaff.Configuration.Pattern`
- `SpinYaff.Core.BBCode`, `SpinYaff.Core.BasePages`, `SpinYaff.Core.Context`, `SpinYaff.Core.Controllers`, `SpinYaff.Core.Controllers.Modals`,
  `SpinYaff.Core.Extensions`, `SpinYaff.Core.Filters`, `SpinYaff.Core.Helpers`, `SpinYaff.Core.Hubs`,
  `SpinYaff.Core.Model`, `SpinYaff.Core.Notifications`, `SpinYaff.Core.Pages`, `SpinYaff.Core.Security`, `SpinYaff.Core.Tasks`,
  `SpinYaff.Core.Utilities` and its sub-namespaces
- `SpinYaff.Core.Services` and its sub-namespaces: the implementations. Use the service interfaces of
  `SpinYaff.Types.Interfaces.Services` instead.
- `SpinYaff.Types`, `SpinYaff.Types.EventProxies`, `SpinYaff.Types.Exceptions`, `SpinYaff.Types.Extensions`,
  `SpinYaff.Types.Extensions.Data`, `SpinYaff.Types.InputModels`, `SpinYaff.Types.Interfaces.CheckForSpam`,
  `SpinYaff.Types.Interfaces.Data`, `SpinYaff.Types.Interfaces.Identity`, `SpinYaff.Types.Interfaces.Tasks`, `SpinYaff.Types.Modals`,
  `SpinYaff.Types.Models.Identity`
- `SpinYaff.Web.BBCodes`, `SpinYaff.Web.Extensions`, `SpinYaff.Web.HtmlHelpers`, `SpinYaff.Web.TagHelpers`
- all of the `SpinYaff.Data.*` assemblies (the database providers, the EF context and the stores), except the
  extension data types of `SpinYaff.Data.EF` and `SpinYaff.Data.EF.Sqlite` (see above)

`Architecture/PublicApiTests` checks that every namespace of `SpinYaff.Types`, `SpinYaff.Configuration`, `SpinYaff.Core`,
`SpinYaff.Web`, `SpinYaff.Data.EF` and `SpinYaff.Data.EF.Sqlite` is in one of the two lists.
