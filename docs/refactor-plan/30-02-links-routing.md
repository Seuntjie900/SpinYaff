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

## Implementation notes

1. **`ILinkBuilder`**: `GetLink`/`GetAbsoluteLink`/`Redirect(PageKey, object values = null)` next to the enum
   overloads (adjacent, Sonar S4136). In `LinkBuilder` the enum overloads `GetLink(ForumPages, values)` and
   `Redirect(ForumPages, values)` forward to the key ones, so there is one code path. The area is the descriptor's
   `Area` when it is not null (an empty area is added as `area=""`, so a root page is not put into the ambient forum
   area), else `BoardConfiguration.Area` when set. As before, a link keeps an `area` the caller passed and a redirect
   replaces it. An unknown key gets the forum area (no exception: a link to an unregistered page still works).
2. **Short routes**: the built-in descriptors carry the segments of `ForumRouteHelper.PageSegments` (the table stays
   for `LegacyUrlRedirectRule`/`GetShortPath`, built-ins only). `ShortRouteConvention(IPageRegistry)` takes the segment
   of the descriptor of the routed page (the parameterless ctor keeps the built-in table). It is registered through
   `ShortRouteConventionSetup : IConfigureOptions<RazorPagesOptions>` (resolved from the Autofac container, which has
   the registry), in place of `services.Configure<RazorPagesOptions>(...)` at the same position.
3. **Tag helper**: `ForumPageLinkTagHelper`, `<a yaf-page="Content/Submit" yaf-route-id="5">` → `ILinkBuilder.GetLink`.
   It is in `YAF.Web.TagHelpers`, which `_ViewImports.cshtml` already imports.
4. **Active location**: the `PageTags` table moved to the built-in descriptors (`LocationTextTag`, the upper-case enum
   name when the table has no entry, as before; `BuiltInPageDescriptorProvider.Get(page)` is a cached lookup for the
   static helper). For a **custom page** (`TryGet(key)` finds a non-built-in descriptor) the location is: admin task for
   `Kind` Admin/HostAdmin unless host admin, moderate for `Kind` Moderate unless admin (like the built-ins), the topic
   when the request had `t`/`f` (route or query, `LoadPageVariablesFromQuery` already reads both, so no
   `IPageContextOverride` was needed), else `GetText(TranslationPage, LocationTextTag ?? "TITLE")`, else the key.
   Deviation: a custom page's `LocationTextTag` is a tag of its own translation page, not of `ACTIVELOCATION` (an
   extension can't add to that core page, see 30-06).
5. **Tests**: `LinkBuilderTests` (every enum value with and without an area gives the same link through the enum and
   the key, custom page in the area / at the root / with an explicit area, redirect), `ShortUrlTests` (the convention
   with the registry gives the same templates; a custom page's segment, also in an area), `ActiveLocationTextsTests`
   (custom page location text, title, admin task, topic; old and new stored formats). Rendering on the real
   ActiveUsers page is left to the host-integration tests of 30-09.
