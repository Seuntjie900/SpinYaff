![SpinYaff logo](https://raw.githubusercontent.com/Seuntjie900/SpinYaff/master/yafsrc/SpinYaff/wwwroot/images/Logos/YAFLogo.svg)

SpinYaff Razor Pages Client Library. SpinYaff is a fork of [YAF.NET (YetAnotherForum.NET)](https://github.com/YAFNET/YAFNET) by Ingo Herbote.

## Prerequisites:
* ASP.NET Core 10.0 (SpinYaff v4.x)

# Quick Guide

## Add the SpinYaff Nuget Packages
1. Install the [SpinYaff.RazorPages](https://www.nuget.org/packages/SpinYaff.RazorPages/) Package via Nuget Browser or the console

[![NuGet](https://img.shields.io/nuget/v/SpinYaff.RazorPages.svg)](https://nuget.org/packages/SpinYaff.RazorPages)

``` cmd
> dotnet add package SpinYaff.RazorPages
```

2. Depending on which database you want to use add the data provider package ..

[**SpinYaff.Data.EF.SqlServer**](https://www.nuget.org/packages/SpinYaff.Data.EF.SqlServer/) for Microsoft SQL Server

[![NuGet](https://img.shields.io/nuget/v/SpinYaff.Data.EF.SqlServer.svg)](https://nuget.org/packages/SpinYaff.Data.EF.SqlServer)

``` cmd
> dotnet add package SpinYaff.Data.EF.SqlServer
```

[**SpinYaff.Data.EF.MySql**](https://www.nuget.org/packages/SpinYaff.Data.EF.MySql/) for MySQL / MariaDB

[![NuGet](https://img.shields.io/nuget/v/SpinYaff.Data.EF.MySql.svg)](https://nuget.org/packages/SpinYaff.Data.EF.MySql)

``` cmd
> dotnet add package SpinYaff.Data.EF.MySql
```

[**SpinYaff.Data.EF.PostgreSQL**](https://www.nuget.org/packages/SpinYaff.Data.EF.PostgreSQL/) for PostgreSQL

[![NuGet](https://img.shields.io/nuget/v/SpinYaff.Data.EF.PostgreSQL.svg)](https://nuget.org/packages/SpinYaff.Data.EF.PostgreSQL)

``` cmd
> dotnet add package SpinYaff.Data.EF.PostgreSQL
```

[**SpinYaff.Data.EF.Sqlite**](https://www.nuget.org/packages/SpinYaff.Data.EF.Sqlite/) for SQLite with Microsoft.Data.Sqlite (also runs on ARM64; `"ConnectionProviderName"` can be `System.Data.SQLite` or `Microsoft.Data.Sqlite`)

[![NuGet](https://img.shields.io/nuget/v/SpinYaff.Data.EF.Sqlite.svg)](https://nuget.org/packages/SpinYaff.Data.EF.Sqlite)

``` cmd
> dotnet add package SpinYaff.Data.EF.Sqlite
```

3. Add the [**SpinYaff.Data.Legacy**](https://www.nuget.org/packages/SpinYaff.Data.Legacy/) package, it upgrades databases from versions before the EF Core baseline and every application needs it

``` cmd
> dotnet add package SpinYaff.Data.Legacy
```

## Getting Started

### Program.cs
In the `Program.cs` add the following.

``` csharp
 var builder = WebApplication.CreateBuilder(args);

builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());

builder.Host.ConfigureYafLogging();

builder.Host.ConfigureContainer<ContainerBuilder>(containerBuilder =>
{
    containerBuilder.RegisterYafModules();
});

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AddAreaPageRoute("Forums", "/SiteMap", "/Sitemap.xml");
}).AddYafRazorPages(builder.Environment);

builder.Services.AddYafCore(builder.Configuration, "/Forums");

// only needed for blazor
builder.Services.AddServerSideBlazor();

var app = builder.Build();

....

app.RegisterAutofac();

app.UseAntiXssMiddleware();

app.UseStaticFiles();

app.UseSession();

app.UseYafCore(BoardContext.Current.ServiceLocator, app.Environment);

app.UseRobotsTxt(app.Environment);

app.MapRazorPages();

app.MapAreaControllerRoute(
    name: "default",
    areaName: "Forums",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapControllers();

app.MapHub<NotificationHub>("/NotificationHub");
app.MapHub<ChatHub>("/ChatHub");

await app.RunAsync();
```

Now the Forum is ready and you can add a link to your `_Layout.cshtml`

``` csharp
 <li class="nav-item">
     <a class="nav-link" asp-area="Forums" asp-page="/Index">Forums</a>
 </li>
```


### Host application manages the accounts
If the application has its own login and account pages, set `HostManagesAccounts` in the `BoardConfiguration` section of the `appsettings.json`.

``` json
"BoardConfiguration": {
    "HostManagesAccounts": true
}
```

If the application also sets up ASP.NET Core Identity itself, call `AddYafCore` with `useHostIdentity: true`. The forum then does not add the default identity, the identity options and its authentication cookie. The identity options keep their defaults unless you set them. Add the `Identity.Application` cookie before calling `AddYafCore`, for example with `AddIdentity`, because the forum refreshes and ends sign-ins with it. To keep the accounts in your own tables, register your own `IUserStore<AspNetUsers>` and `IRoleStore<AspNetRoles>`; they replace the forum stores.

``` csharp
builder.Services.AddIdentity<AspNetUsers, AspNetRoles>()
    .AddUserStore<MyUserStore>()
    .AddRoleStore<MyRoleStore>();

builder.Services.AddYafCore(builder.Configuration, "/Forums", useHostIdentity: true);
```

If the application has its own middleware pipeline (e.g. a CMS), use `UseYafCoreForArea` instead of `UseYafCore`. It is called after the routing, authentication and authorization of the application, and the forum middlewares (security headers, session, install check, banned IPs, the forum languages, rate limiter...) only run for the forum requests: the pages of the area and the controllers, pages and hubs of the forum. The static files, forwarded headers and https redirection stay with the application. Middlewares of the application for the forum requests (e.g. to create the forum user of a signed in account) are added with `configureForumRequests`: they run after the install check, with the session, before the forum loads the user of the page.

``` csharp
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.RegisterAutofac();
app.UseYafCoreForArea(BoardContext.Current.ServiceLocator);
```

The login and register links of the forum go to the `Account/Login` and `Account/Register` pages of the forum area (with the `ReturnUrl`), redirect them to the pages of your application.

## Community Support Forum

SpinYaff is based on YAF.NET. See a real live YAF.NET forum by visiting the YetAnotherForum.NET community support forum: https://yetanotherforum.net/forums. Report SpinYaff bugs in the issue tracker of the fork: https://github.com/Seuntjie900/SpinYaff/issues.

## License

SpinYaff, like Yet Another Forum.NET, is licensed under the Apache 2.0 license.
