# 20-02 – `IForumAccessService`

## Why

Forum rights (read/post/reply/priority/poll/vote/moderate/edit/delete/upload/download) are only
available for **the current page's forum** through `BoardContext.Current` (`UserPageBase`:
`ForumReadAccess`, `ForumPostAccess`, ...). These values are filled from the page-load query
(`LoadPageFromDatabase` → `PageLoad` tuple, `PageData.Item2.Item1`). Custom pages and services
need "can user X do Y in forum Z" for any forum. The reference scenario needs it to decide who
may see the discussion of a content item, and who moderates a content category.

## Current mechanism

- `vaccess*` views (created per provider in `YAFNET.Data/*/…DbInformation.CreateViews`) compute
  the rights from `UserGroup` × `ForumAccess` × `AccessMask` (and per-user `UserForum` masks).
- `ActiveAccess` (table) caches the `vaccess` rows per user for active users
  (`YAFNET.Core/Model/ActiveAccessRepositoryExtensions.cs`).
- Direct `VAccess` readers: `NotifyController`, `AspNetUsersHelper`, `MentionHelper`,
  `NotificationHub`, `ActivityRepositoryExtensions`, `TopicRepositoryExtensions`,
  `UserRepositoryExtensions`.

## API

```csharp
public enum ForumRight { Read, Post, Reply, Priority, Poll, Vote, Moderate, Edit, Delete, Upload, Download }

public record ForumRights(int ForumId, bool Read, bool Post, bool Reply, bool Priority, bool Poll,
    bool Vote, bool Moderate, bool Edit, bool Delete, bool Upload, bool Download, bool IsForumModerator);

public interface IForumAccessService
{
    Task<ForumRights> GetRightsAsync(IForumActor actor, int forumId);
    Task<bool> HasRightAsync(IForumActor actor, int forumId, ForumRight right);
    Task<IReadOnlyList<int>> GetForumIdsWithRightAsync(IForumActor actor, ForumRight right);   // e.g. moderator queue
    Task<IReadOnlyList<User>> GetUsersWithRightAsync(int forumId, ForumRight right);             // e.g. "notify all moderators of category X"
    Task<bool> CanReadTopicAsync(IForumActor actor, int topicId);
    Task<bool> CanReadMessageAsync(IForumActor actor, int messageId);  // wraps MessageAccessHelper
}
```

## Steps

1. Implement over the existing data: `ActiveAccess` when present for the user, falling back to
   `VAccess`. Use the same rules as `LoadPageFromDatabase` (guest user id for guests). Cache per
   request (scope) in a dictionary keyed by `(userId, forumId)`.
2. Add `ICurrentForumUser`-based helper overloads for the current request that reuse the
   page-load values when `forumId == PageForumID`, so pages do not run extra queries.
3. Move the `VAccess` reads from `NotifyController`, `MentionHelper`, `NotificationHub`,
   `AspNetUsersHelper` to the service (one commit each). Repository extensions in
   `Model/*` may keep their joins (they are query composition and move in 50-x).
4. Move `MessageAccessHelper` logic behind `CanReadMessageAsync`.
5. `GetUsersWithRightAsync(forumId, Moderate)` replaces the moderator lookup inside
   `SendNotification.ToModeratorsThatMessageNeedsApprovalAsync` /
   `ToModeratorsThatMessageWasReportedAsync`. Find the query those use today (`grep -n
   "Moderator" YAFNET.Core/Services/SendNotification.cs`) and move it.

6. Replace the direct `VAccess` query in `MessageReportService` (20-01 pilot) with
   `CanReadMessageAsync`, and use `TestActors` / `ServiceTestBase` (20-01) for the tests.

## Tests

Seed in `TestDatabase`: a forum with a custom access mask, a user in two groups, a per-user
`UserForum` override, a guest. Check each right against the expected matrix, and against the
current `BoardContext` values for the same page.

## Done when

The service is used by the four callers above, tests pass, and no behaviour changes.

## Implementation notes (done)

- API as planned plus `GetUserIdsWithRightAsync(forumId, right)` (ids only, used by the watch mails) and
  `CanReadMessageAsync(actor, message, forumId)` for a message that is already loaded.
  `ForumRight` is in `YAFNET.Types/Constants`, `ForumRights` (with `Has(right)` and `None(forumId)`)
  in `YAFNET.Types/Objects`, the interface in `YAFNET.Types/Interfaces/Services/Access/`, the
  implementation in `YAFNET.Core/Services/Access/ForumAccessService.cs`.
- **Data source differs from step 1**: every lookup reads the live `VAccess` view (cached per scope
  by user), not `ActiveAccess`. All migrated callers read `VAccess` today, so this keeps them
  identical; `ActiveAccess` is only a cache of the same rows (cleared on every access change).
  The page-load values (which come from `ActiveAccess`) are used for the current user on the
  current page's forum: `ICurrentForumUser` got `PageForumId` and `PageForumRights`.
- `Upload` / `Download` are board-wide group flags (as in the page load); the list methods
  throw `ArgumentOutOfRangeException` for them.
- `GetUsersWithRightAsync(forumId, Moderate)` returns the cached moderator list
  (`DataBroker.GetModeratorsAsync`, approved and not disabled users) in the same order, so the
  moderator mails are unchanged. Other rights: every user the view lists.
- The view only lists users that are in at least one group (it joins the user's groups), also for
  per-user `UserForum` masks — tests must put a user in a group.
- Migrated: `NotifyController.GetNotifications` (now async; `GetPagedAsync`/`CountAsync` because
  Sonar S6966 fires in async methods), `NotificationHub.SubscribeAsync`, `SendNotification`
  (both moderator mails and the watch-mail reader filter), `MessageReportService`.
- **Not migrated**: `MentionHelper` (static and synchronous, called from the posting pages;
  it moves into the posting service in 20-03 and uses `HasRightAsync` there) and
  `AspNetUsersHelper.GetBoardUserAsync` (a join for query composition, stays until 50-x).
  `Search.cs` keeps its `VAccess` list (filters Lucene hits, moves with 50-11).
- `MessageAccessHelper` stays (pages still call it with page values); the service calls it.
- Tests: `Tests/YAFNET.Tests/Services/Access/ForumAccessServiceTests.cs`. `TestBoardContext`
  (with `useDatabase: true`) now registers `ForumAccessService`, and always `CurrentForumUser`.
