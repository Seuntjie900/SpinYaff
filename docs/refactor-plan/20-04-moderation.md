# 20-04 – Moderation service

Prerequisites: 20-01, 20-02. It pairs with 20-03, because posting decides when something needs approval.

## Source

| Page | Logic |
|---|---|
| `Moderate/UnapprovedPosts.cshtml.cs` | `OnPostApproveAsync`, `OnPostDeleteAsync`, `BindDataAsync`/`GetForumMessageAsync` (queue query) |
| `Moderate/ReportedPosts.cshtml.cs` | `OnPostCopyOverAsync`, `OnPostDeleteAsync`, `OnPostResolvedAsync`, `BindDataAsync` |
| `Moderate/Moderate.cshtml.cs` | moderator overview (counts per forum) |
| `Moderate/Forums.cshtml.cs` | add/edit/remove user-forum access, move/lock/unlock/delete selected topics |
| `ReportPost.cshtml.cs` | done in the 20-01 pilot (`IMessageReportService`) |
| `YAFNET.Core/BasePages/ModerateForumPage.cs` | moderator rights check (moves to 30-x for the page part) |

## API

```csharp
public interface IModerationService
{
    Task<IReadOnlyList<ModerationQueueSummary>> GetQueueSummaryAsync(IForumActor moderator); // Moderate.cshtml
    Task<PagedList<UnapprovedMessage>> GetUnapprovedAsync(IForumActor moderator, int forumId, int page, int size);
    Task<ServiceResult> ApproveMessageAsync(IForumActor moderator, int messageId);   // + watch notifications, as today
    Task<ServiceResult> RejectMessageAsync(IForumActor moderator, int messageId, string reason);
    Task<PagedList<ReportedMessage>> GetReportedAsync(IForumActor moderator, int forumId, int page, int size);
    Task<ServiceResult> ResolveReportAsync(IForumActor moderator, int messageId);
    Task<ServiceResult> CopyOverReportedAsync(IForumActor moderator, int messageId);
    Task<ServiceResult> SetUserForumAccessAsync(IForumActor moderator, int forumId, int userId, int accessMaskId);
    Task<ServiceResult> RemoveUserForumAccessAsync(IForumActor moderator, int forumId, int userId);
}
```

- Every method checks `IForumAccessService.HasRightAsync(actor, forumId, Moderate)`.
- `ApproveMessageAsync` raises a new domain event `MessageApprovedEvent(messageId, moderatorId)`,
  and `RejectMessageAsync` raises `MessageRejectedEvent`. Today approval calls
  `ISendNotification.ToWatchingUsersAsync`. Keep that, and also raise the event so 40-x and
  custom workflows can react.
- The bulk topic operations in `Moderate/Forums` go to `ITopicService` (20-03).

## Generic moderation (future-proofing for custom content)

Do **not** build a generic approval engine here. Only add the events above. The workflow
abstraction for custom content is designed in 40-05 and 60-x, and it reuses
`IForumAccessService.GetUsersWithRightAsync(forumId, Moderate)` to find reviewers.

## Tests

Approve as a moderator / as a non-moderator (fails), approve a spam-flagged message, report → resolve, copy-over.

## Implementation notes

### Done

- `IModerationService` (`YAFNET.Types/Interfaces/Services/Moderation`), `ModerationService`
  (`YAFNET.Core/Services/Moderation`), events `MessageApprovedEvent` / `MessageRejectedEvent`
  (`YAFNET.Types/EventProxies/ModerationEvents.cs`).
- Pages converted (and copied to YAFNET.RazorPages): `Moderate/Moderate`, `Moderate/UnapprovedPosts`,
  `Moderate/ReportedPosts`, `Moderate/Forums`. All four are off the data access allow-list.
- `ModForumUserController.EditModForumUser` (the modal that sets a user's access to a forum) uses
  `SetUserForumAccessAsync` now, ahead of 20-12, because it shares the logic with `Moderate/Forums`.
- Tests: `Tests/YAFNET.Tests/Services/Moderation/ModerationServiceTests.cs`.

### Deviations from the plan

- The API follows what the pages do, not the sketch above:
  - Message methods take the `forumId` (the pages have it, and the rights check needs it).
  - `GetOverviewAsync` returns the categories and moderated forums the overview page shows
    (no new `ModerationQueueSummary` type). The lists are not paged (they were not paged before).
  - `ApproveMessageAsync` returns `ServiceResult<bool>`: false when the message was already approved
    (the page then shows no "approved" notice, as before).
  - `RejectMessageAsync` has no reason (the page never asked for one).
  - Added: `GetMessageTopicAsync`, `DeleteReportedMessageAsync`, `GetForumTopicsAsync`,
    `IsTopicInForumAsync`, `GetForumUsersAsync`.
- Rights: admins pass too (`actor.IsAdmin || CanModerateAsync`), as the pages allowed before.
  `SetUserForumAccessAsync` and `RemoveUserForumAccessAsync` need an admin, as before; ids of
  another board give NotFound.
- The bulk topic operations of `Moderate/Forums` stay on the page via `ITopicService` (20-03).
  Note: `Moderate/Forums` soft-deletes topics, while the Posts page erases them. This is the existing
  behaviour and has not changed.
- For a non-current actor the service fills ActiveAccess before `Forum.ModerateList` and
  `Topic.ListPaged` (both join it). For the current user this changes nothing.
