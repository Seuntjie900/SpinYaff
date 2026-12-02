# 30-02 – Links, routing and active location for custom pages

Prerequisite: 30-01.

## ILinkBuilder

Add overloads next to the enum ones (`YAFNET.Types/Interfaces/Services/ILinkBuilder.cs`,
`YAFNET.Core/Services/LinkBuilder.cs`):

```csharp
string GetLink(PageKey page, object values = null);
string GetAbsoluteLink(PageKey page, object values = null);
IActionResult Redirect(PageKey page, object values = null);
```

- The enum overloads forward to `GetLink(PageKey.From(page), values)`, so there is one code path.
- Area: `descriptor.Area ?? BoardConfiguration.Area`. Custom pages that live **outside** the
  forum area (for example in the host app root, `/content/123`) set `Area = ""` explicitly.
  Today `GetLink` adds `BoardConfiguration.Area` whenever it is set (LinkBuilder.cs ~line 259).
  Respect an explicit empty area.
- The `name` slug cleaning (`UrlRewriteHelper.CleanStringForUrl`) applies to custom pages as well.

## Short routes

`ShortRouteConvention` reads `ForumRouteHelper.PageSegments`. Extend it to also use
`IPageRegistry` (`descriptor.ShortRouteSegment`). The convention is created at startup in
`ServiceCollectionExtensions` line ~87, before the container exists, so give the registry a
static bootstrap path (build the descriptors from assembly scanning without DI), or register
the convention through `IConfigureOptions<RazorPagesOptions>` resolved from DI.

`LegacyUrlRedirectRule` stays as it is (built-ins only).

## Tag helper

Add a tag helper `<a yaf-page="Content/Submit" yaf-route-id="5">` (in `YAFNET.Web/TagHelpers`)
that calls `ILinkBuilder.GetLink(PageKey, …)`. Custom Razor views then do not need to know the area.

## Active location

`YAFNET.Web/HtmlHelpers/ActiveLocation.cs`: replace the static `PageTags` dictionary with
`descriptor.LocationTextTag` + `descriptor.TranslationPage`. Fill the built-in descriptors
with today's values. A custom page without a tag shows the generic "viewing a page" text, or
its title.

Custom pages that show a **forum entity** (for example a content item with a discussion topic)
should be able to set `PageTopicID` / `PageForumID` so the "users viewing this topic" lists
work. Check how `LoadPageVariablesFromQuery` reads `t`/`f`/`m` from the query. Custom pages can
pass `t=` in the URL, or set it through a new `IPageContextOverride` in their handler before
page load. Because page load runs in a filter before the handler, the simplest option is the
query or route value `t`.

## Tests

Link generation for built-in pages before and after (snapshot all enum values → the URLs must
be identical). Custom page inside the area, custom page at the root. The active location of a
custom page is shown on ActiveUsers.
