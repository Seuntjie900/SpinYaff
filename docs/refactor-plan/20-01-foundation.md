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
