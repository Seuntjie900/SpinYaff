# 20 – Business logic → injectable services

## Problem

97 of 118 page code-behinds (`YetAnotherForum.NET/Pages/**/*.cshtml.cs`) call
`GetRepository<T>()`, `IDbAccess`, `ISendNotification`, `IAspNetUsersHelper` and similar
directly, and mix that with validation, permission checks, flood control, spam checks and UI
feedback (`PageBoardContext.Notify(...)`). Example: `PostTopic.cshtml.cs` holds the whole
"create topic" use case (validate subject/body, guest name rules, duplicate subject, flood delay,
spam check, moderation flags, `Topic.SaveNewAsync`, watch, notifications), and nothing outside
that page can reuse it.

The API controllers in `YAFNET.Core/Controllers/*` and the view components in
`YetAnotherForum.NET/ViewComponents` have the same problem on a smaller scale.

## Target shape

```
Page / Controller / ViewComponent   (UI: binding, ModelState, redirects, Notify, PageLinks)
          │  constructor or [Inject] property
          ▼
I<Area>Service (YAFNET.Types/Interfaces/Services/…)   ← custom pages use these
          │
          ▼
<Area>Service (YAFNET.Core/Services/<Area>/…)          (validation, permissions, workflow, events)
          │
          ▼
Repositories / IRepository<T> extensions (YAFNET.Core/Model)  → later EF Core (50-x)
```

Rules:

1. **Services do not know about HTTP or the page.** No `PageModel`, no `IActionResult`, no
   `Notify`. They return a result object (see 20-01) that the page turns into UI feedback.
   Request data the logic needs (IP address, user agent) is passed in as parameters or comes
   from `IRequestInfo` (20-01).
2. **Services take an explicit actor.** The current user is passed as an `IForumActor`
   (20-01) or resolved from `ICurrentForumUser`. Services never read `BoardContext.Current`
   directly, so a custom page, a background task or a test can call them for any user.
3. **Permission checks live in the service.** `CreateTopicAsync` checks `PostAccess` itself.
   The page check stays only as an early UX redirect. This lets a custom page that calls the
   service skip a check without opening a security hole.
4. **Reads and writes are split** where it helps (`ITopicQueryService` vs `ITopicService`).
   Read models for display stay in the existing `Paged*`/tuple types for now. Do not redesign DTOs here.
5. **Behaviour stays identical.** Each part moves code and adds tests. It does not rewrite it.
6. Register with `[ExportService(ServiceLifetimeScope.InstancePerScope)]`. Prefer constructor
   injection for new services. `IHaveServiceLocator` is allowed while the dependencies are not yet injectable.
7. Pages get services through the existing `[Inject]` property injection
   (`IInjectServices.Inject(this)` in `ForumPage` ctor) or `this.Get<IXService>()`. Do not
   change the page constructors (ASP.NET activates `PageModel`s, and `ForumPage` takes
   `(transPage, ForumPages)`).

## Parts

| Part | File | Scope |
|---|---|---|
| 20-01 | [20-01-foundation.md](20-01-foundation.md) | Result type, actor/current-user abstraction, request info, test harness, architecture test |
| 20-02 | [20-02-forum-access.md](20-02-forum-access.md) | `IForumAccessService`: access checks for any user/forum (wraps `vaccess`) |
| 20-03 | [20-03-posting.md](20-03-posting.md) | Create topic / reply / edit / delete / move message |
| 20-04 | [20-04-moderation.md](20-04-moderation.md) | Approve/unapprove, reports, moderated forums, spam handling |
| 20-05 | [20-05-topic-queries.md](20-05-topic-queries.md) | Topics list, posts of a topic, print, message history, last posts (what a custom page shows as "discussion") |
| 20-06 | [20-06-accounts.md](20-06-accounts.md) | Register, login, approve e-mail, forgot/reset password, 2FA, delete account |
| 20-07 | [20-07-profile.md](20-07-profile.md) | Profile, settings, avatar, signature, subscriptions, block options, attachments |
| 20-08 | [20-08-social.md](20-08-social.md) | Friends, ignore, albums, polls, thanks/reactions, PM e-mail |
| 20-09 | [20-09-admin-users.md](20-09-admin-users.md) | Admin users and the EditUser tabs, register user, kill user |
| 20-10 | [20-10-admin-structure.md](20-10-admin-structure.md) | Boards, categories, forums, groups/roles, access masks, page access |
| 20-11 | [20-11-admin-misc.md](20-11-admin-misc.md) | Ranks, medals, achievements, BBCodes, banned lists, spam/replace words, tags, profile definitions, languages, settings, digest, mail, prune, reindex, backup/restore, event/spam log, test data |
| 20-12 | [20-12-controllers-viewcomponents.md](20-12-controllers-viewcomponents.md) | `YAFNET.Core/Controllers/*` and `ViewComponents/*` |
| 20-13 | [20-13-enforce.md](20-13-enforce.md) | Architecture test: no repository access from `YAF.Pages` |

Parts 20-02 to 20-11 only depend on 20-01 and can run in any order or in parallel, one area at a time.
**20-02, 20-03, 20-05 and 20-06 come first** because the reference scenario needs them.

## Per-page recipe (applies to every part)

1. Read the code-behind and list each handler (`OnGet*`, `OnPost*`) and helper method.
2. Sort each statement into one of three groups:
   - **UI**: binding, `ModelState`, `Notify`, `PageLinks`, redirects, `SelectListItem` building, localization of messages.
   - **Domain**: validation rules, permission checks, data access, events, notifications, cache invalidation (`DataCache.Remove`), search index updates.
   - **Query**: loading data for display.
3. Move the domain and query parts into the service method. Validation failures become
   `ServiceResult.Fail(<localization page>, <tag>, args)`, so the page keeps the exact same text.
4. The page handler becomes: call the service, map the result to `Notify`/`ModelState`, redirect.
   Pass `this.Get<ICurrentForumUser>()` as the actor; use `this.FailureResult(result)` /
   `this.NotifyIfFailed(result)` (`ServiceResultPageExtensions`, 20-01) for failed results.
5. Unit tests for the service go in `Tests/YAFNET.Tests/Services/<Area>/`: derive from
   `ServiceTestBase` (20-01; database, `TestActors`, recording mail, fake request) and register the
   service in `RegisterServices`. Cover each validation branch and the happy path.
6. Run `npm run copy` in `YAFNET.UI/YAFNET.RazorPages` (without Node: copy the changed
   `*.cshtml.cs` files to `Areas/Forums/Pages` by hand), build all five solutions, run the UI
   tests for the touched pages.
7. Run `Tests/YAFNET.Tests/Architecture/LayeringTests.cs` (20-13): no page, controller or view component may
   use `GetRepository<T>`, `IRepository<T>` or `IDbAccess`; there is no allow-list any more.
