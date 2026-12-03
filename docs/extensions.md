# Building a forum extension

An extension adds pages, menu entries, texts, policies, settings and services to YAF.NET without changing the
forum. It is a class that implements `IForumExtension` (`YAF.Core.Extensibility`), registered in the website's
`Program.cs`:

```csharp
builder.Services.AddYafCore(builder.Configuration, "/")
       .AddForumExtension<ContentExtension>();
```

The registration is explicit: the extension's assembly does not need a `YAF*.dll` file name. Its assembly is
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

## Pages

Razor pages with a `[ForumPageDescriptor("Content/Review")]` attribute (see the 30-01 page registry) become forum
pages: links (`LinkBuilder`), short routes, the active menu entry and the page security
(`Audience`, `RequiredRoles`, `RequiredForumRight`, `Policy`) work like for the forum's own pages. Pages in a
Razor class library (RCL) are added as an application part by `AddPages` (unless the website references the
library already and ASP.NET Core found it), and the assembly is added to the forum's page registry. The pages of
an RCL are compiled with the library's own `Pages/_ViewImports.cshtml`, not the website's: add the tag helpers
there (`@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers`, `@addTagHelper YAF.Web.TagHelpers.*, YAF.Web`). The
layout of the forum (`_ViewStart`) applies. Put the pages where the forum's pages are: `Pages/` for a forum at the
root, `Areas/Forums/Pages/` for a forum in an area. See `yafsrc/samples/YAFNET.Sample.Extension`.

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

## Install and upgrade

On the first request after the start, once the forum is installed and upgraded, each extension is installed or
upgraded for each board. The installed version is stored in the board's registry as `ext.<name>.version`:

- no version: `InstallAsync`;
- a lower version: `UpgradeAsync(context, from)`;
- an exception is logged and the version is not stored, so the next start tries again.

The context has the `BoardId`, a `SystemActor` for the board (for the forum's services that need an actor) and the
service locator (`context.Get<IGroupAdminService>()`, `context.Get<IForumAdminService>()`, ...). A board created
later gets the extension at the next start of the application.

## Static files

Put CSS, scripts and images in the `wwwroot` folder of a Razor class library. ASP.NET Core serves them at
`_content/<assembly name>/...`, for example `~/_content/Content.Forum/css/content.css`.
