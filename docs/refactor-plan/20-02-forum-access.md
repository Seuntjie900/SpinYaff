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
