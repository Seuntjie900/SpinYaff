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
