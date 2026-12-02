# 20-01 – Service foundation

Prerequisite for every other 20-x part. No page changes except one pilot.

## 1. `ServiceResult`

`YAFNET.Types/Objects/ServiceResult.cs`

```csharp
public record ServiceError(string Page, string Tag, object[] Args, string Field = null);

public class ServiceResult
{
    public bool Succeeded { get; }
    public IReadOnlyList<ServiceError> Errors { get; }
    public MessageTypes Severity { get; }   // warning by default; maps to Notify(...)
    public static ServiceResult Ok();
    public static ServiceResult Fail(string page, string tag, params object[] args);
    public static ServiceResult Fail(ServiceError error, MessageTypes severity = MessageTypes.warning);
}

public class ServiceResult<T> : ServiceResult { public T Value { get; } … }
```

- Errors carry **localization keys** (page + tag + format args), not text. The page shows
  them with `this.GetTextFormatted(...)`, so the text stays the same as today. A custom page
  can show the same keys through its own localization.
- `Field` lets a page map an error to `ModelState.AddModelError(field, …)`.
- Add a page extension in `YAFNET.Core/Extensions/PageModelExtensions.cs`:
  `bool NotifyIfFailed(this ForumPage page, ServiceResult result)`. It calls
  `PageBoardContext.Notify(text, result.Severity)` for the first error, the same way pages
  notify one message at a time today.
- Exceptions stay exceptions (unexpected failures). `ServiceResult` is only for expected rule failures.

## 2. Actor and current user

Services must work for "the current request user" and for "any user" (background tasks,
custom workflow steps such as "notify the moderators on behalf of the system").

`YAFNET.Types/Interfaces/Services/IForumActor.cs`

```csharp
public interface IForumActor
{
    int BoardId { get; }
    int UserId { get; }
    User User { get; }              // YAF.Types.Models.User
    bool IsGuest { get; }
    bool IsAdmin { get; }           // board admin (group flag)
    bool IsHostAdmin { get; }
    bool IsModeratorInAnyForum { get; }
    string IpAddress { get; }       // null for system actors
    string DisplayName { get; }
}

public interface ICurrentForumUser : IForumActor { /* + page-scoped data: PageForumID, PageTopicID … only where needed */ }
public interface IForumActorFactory
{
    IForumActor ForUser(int userId, int? boardId = null);
    IForumActor System(int boardId);       // for background or system operations
}
```

- `CurrentForumUser` (Core, `InstancePerScope`) is a thin adapter over `BoardContext.Current`
  (`PageUser`, `IsGuest`, `IsAdmin`, `HttpContext.GetUserRealIPAddress()`).
- `ForumActorFactory.ForUser` loads the `User` and the admin/moderator flags with the existing
  repository methods (`GetRepository<User>().GetById`, `vaccess` for `IsModeratorInAnyForum`).
- Forum-level rights (`ReadAccess`, `PostAccess`, ...) are **not** on the actor. They come from
  `IForumAccessService` (20-02), because they depend on the forum.

## 3. Request info

`IRequestInfo` (`IpAddress`, `UserAgent`, `Referrer`, `IsCrawler`, `Culture`), implemented over
`IHttpContextAccessor` with a `NullRequestInfo` for background tasks. Services that log or
spam-check use it, not `HttpContext`.

## 4. Folder and naming conventions

- Interfaces: `YAFNET.Types/Interfaces/Services/<Area>/I<Area>Service.cs`, namespace `YAF.Types.Interfaces.Services`.
- Implementations: `YAFNET.Core/Services/<Area>/<Area>Service.cs`, `[ExportService(ServiceLifetimeScope.InstancePerScope)]`.
- Input commands: `YAFNET.Types/Objects/Commands/<Area>/…Command.cs` (plain records). The
  `InputModels` in `YAFNET.Types/InputModels` stay page binding models. The page maps them to commands.

## 5. Test harness

- Extend `Tests/YAFNET.Tests/TestInfrastructure` with `TestActors` (guest, member, moderator,
  admin, host admin on a seeded `TestDatabase`) and `FakeRequestInfo`.
- Add `ServiceTestBase` that builds an Autofac container with `TestDatabase`, `FakeDataCache`,
  `RecordingEventRaiser`, `RecordingMailService`, `FakeSearch` (all exist already).

## 6. Pilot page

Pick one small but real page and convert it end to end to prove the pattern:
**`ReportPost.cshtml.cs` → `IMessageReportService.ReportAsync(actor, messageId, text)`**.
It has validation, a permission check, data access and a notification
(`ISendNotification.ToModeratorsThatMessageWasReportedAsync`). Add tests.

## 7. Architecture test (soft)

Add `Tests/YAFNET.Tests/Architecture/PageDataAccessTests.cs`. It lists the page types in
`YAF.Pages` that still call `GetRepository<` / `IDbAccess`, by Roslyn or a simple source scan
of `YetAnotherForum.NET/Pages`. It checks the list against an **allow-list file** that shrinks
with each part. 20-13 makes the list empty and strict.

## Done when

- Result, actor, request info, factory and test base exist, with unit tests.
- The ReportPost pilot is converted and tests pass.
- The allow-list test is in place with the current 97 pages.

## Implementation notes (done)

What exists now and where it differs from the plan above:

- **`ServiceResult`** (`YAFNET.Types/Objects/ServiceResult.cs`) has a `Failure` kind
  (`ServiceFailure.None/Validation/NotFound/AccessDenied`) in addition to the plan. Pages need it to
  choose between "show the error", the "invalid" info page and the access-denied page. `Succeeded` is
  `Failure == None`. Factories: `Ok()`, `Ok<T>(value)`, `Fail(page, tag, args)`,
  `Fail(ServiceError, severity, failure)`, `NotFound()` (`INFO.INVALID`), `AccessDenied()`
  (`INFO.ACCESSDENIED`), `ServiceResult<T>.From(failed)`. `Error` is the first error.
- Error text: `ILocalization.GetErrorText(ServiceError)` (`YAFNET.Types/Extensions/ServiceResultExtensions.cs`)
  formats exactly like `GetTextFormatted` (missing args get the same `[INVALID: …]` placeholder).
- Page side: `YAFNET.Core/Extensions/ServiceResultPageExtensions.cs` (a new file instead of
  `PageModelExtensions.cs`): `page.NotifyIfFailed(result)` (bool) and `page.FailureResult(result)`
  (`NotFound` → info page Invalid, `AccessDenied` → access denied, otherwise `Notify` with the first error).
- **Actors**: interfaces in `YAFNET.Types/Interfaces/Services/` (`IForumActor`, `ICurrentForumUser`,
  `IForumActorFactory`), implementations in `YAFNET.Core/Services/Actors/`. `CurrentForumUser` is
  exported as both `ICurrentForumUser` and `IForumActor` and reads `BoardContext.Current` on every
  access. `ForumActorFactory.ForUser` reads the flags from `VAccess` (the rows `ActiveAccess` is built
  from): admin = host admin or `IsAdmin` row, moderator in any forum = `IsModerator` or
  `ModeratorAccess` row — the same rules as `UserPageBase`. It returns `null` for an unknown user.
  `System(boardId)` is an admin/moderator (not host admin, not guest) whose `UserId` is the board's
  guest user (first user with the guest flag), `DisplayName` "System".
- Board-wide permission (`ViewPermissions` board settings) for any actor: `actor.HasViewPermission(...)`
  (`YAFNET.Types/Extensions/ForumActorExtensions.cs`), the same switch as `Permissions.Check`.
- **`IRequestInfo`** → `YAFNET.Core/Services/RequestInfo.cs` (`RequestInfo` over `IHttpContextAccessor`,
  empty outside a request; `NullRequestInfo.Instance` for explicit background use). `IsCrawler` uses
  `UserAgentHelper.SearchEngineSpiderName`, `Culture` is `CultureInfo.CurrentUICulture`.
- **Pilot**: `IMessageReportService.ReportAsync(actor, messageId, text)`
  (`YAFNET.Types/Interfaces/Services/Moderation/`, `YAFNET.Core/Services/Moderation/MessageReportService.cs`).
  The service loads message and topic itself and repeats the page's checks for the actor (forum read
  access + `MessageAccessHelper.CanViewMessage` → `NotFound`, `ReportPostPermissions` → `AccessDenied`,
  length → `REPORTPOST.REPORTTEXT_TOOLONG` with `Field = "Report"`, severity danger). Until 20-02 the
  read/moderator rights come from a direct `VAccess` query in the service (marked in a comment);
  20-02 replaces it with `IForumAccessService`. The page keeps its `OnPageHandlerExecuting` checks as
  the early UX redirect.
- `ReportPost.cshtml.cs` **stays on the allow-list**: it still loads the message author
  (`GetRepository<User>()`) for display. That goes away with a user query service (20-05/20-07).
- **Tests**: `TestInfrastructure/ServiceTestBase.cs` (abstract, `[NonParallelizable]`, one
  `TestBoardContext(useDatabase: true)` per test, `RecordingMailService` as `IMailService`,
  `FakeRequestInfo` as `IRequestInfo`, real `ForumActorFactory`; subclasses register their service in
  `RegisterServices`), `TestActors` (guest/member/moderator/admin/host admin with access to
  `Actors.ForumId`), `FakeRequestInfo`. `ISendNotification` is the NSubstitute of `TestBoardContext`
  (`Board.Notifications`). Tests: `Services/Foundation/*` and `Services/Moderation/MessageReportServiceTests.cs`.
- **Architecture test**: `Tests/YAFNET.Tests/Architecture/PageDataAccessTests.cs` scans
  `YetAnotherForum.NET/Pages/**/*.cshtml.cs` for `GetRepository<` / `IDbAccess` and compares with
  `Architecture/PageDataAccessAllowList.txt` (97 pages, `#` comments allowed) in both directions:
  a new offender fails, and so does a stale entry — **remove a page from the list in the part that
  converts it**.
- No `Commands/` folder yet: the pilot takes plain parameters. The first command records come with 20-03.
