# 20-05 – Topic and message query service

**Priority: high.** A custom content page must "show the discussion of topic T" with paging,
formatting (BBCode → HTML), thanks/reactions and the same read rights as `Posts.cshtml`.

## Source

| Page / component | Logic |
|---|---|
| `Posts.cshtml.cs` (655) | `OnGet` (topic + paged posts, read tracking, views counter, `OnGetNewPosts` jump), `OnPostNextTopic`/`PrevTopic` |
| `Topics.cshtml.cs` | `BindDataAsync`, announcements + topics paging, `OnGetLoadMoreTopics`, `OnGetLiveTopics`, `OnPostMarkReadAsync`, `OnPostWatchForumAsync` |
| `Post.cshtml.cs` | single message |
| `PrintTopic.cshtml.cs` | all posts |
| `MessageHistory.cshtml.cs` | history + diff |
| `MyTopics.cshtml.cs`, `Index.cshtml.cs` | (Index: board/category/forum list → `IForumQueryService`) |
| `YetAnotherForum.NET/ViewComponents/*`, `Pages/Shared/*` partials | message rendering (`DisplayPost` etc.) |

## API

```csharp
public interface ITopicQueryService
{
    Task<TopicView> GetTopicAsync(IForumActor actor, int topicId);                 // null if no read access
    Task<PagedList<PostView>> GetPostsAsync(IForumActor actor, int topicId, int pageIndex, int pageSize, PostOrder order);
    Task<int> FindPageOfMessageAsync(IForumActor actor, int topicId, int messageId, int pageSize);
    Task<int?> GetFirstUnreadMessageIdAsync(IForumActor actor, int topicId);
    Task MarkTopicReadAsync(IForumActor actor, int topicId);
    Task IncrementViewsAsync(int topicId);
    Task<PagedList<TopicListItem>> GetTopicsAsync(IForumActor actor, int forumId, int pageIndex, int pageSize, DateTime? since);
    Task<(int? prev, int? next)> GetAdjacentTopicsAsync(IForumActor actor, int topicId);
}

public interface IForumQueryService
{
    Task<BoardIndexView> GetBoardIndexAsync(IForumActor actor, int? categoryId);
    Task<IReadOnlyList<ForumListItem>> GetSubForumsAsync(IForumActor actor, int forumId);
    Task MarkForumReadAsync(IForumActor actor, int forumId);
    Task<ServiceResult> SetForumWatchAsync(IForumActor actor, int forumId, bool watch);
}
```

- `TopicView` / `PostView` / `TopicListItem`: start as **thin wrappers or aliases of the
  existing tuples and `PagedMessage`/`PagedTopic` types** the repository methods return. Do not
  design new DTOs yet. EF Core (50-x) may replace them with projections later.
- Message HTML formatting (`IFormatMessage`, `IBBCodeService`) stays in the view or partial
  layer. To make the discussion embeddable in custom pages, also do step 4.

## Steps

1. `ITopicQueryService.GetTopicAsync` + `GetPostsAsync` from `Posts.OnGet`. Read tracking and
   view counting become explicit calls that the page makes.
2. Topics list from `Topics.BindDataAsync`. Board index from `Index`.
3. Next/prev, find page of message, first unread.
4. **Reusable discussion partial**: extract the posts list + paging + quick reply from
   `Posts.cshtml` into a view component `TopicDiscussionViewComponent(topicId, pageIndex,
   showQuickReply, returnUrl)` in `YetAnotherForum.NET/ViewComponents`. It uses
   `ITopicQueryService`. `Posts.cshtml` then renders this component, so there is only one
   implementation. Quick reply posts to a handler that uses `IPostingService.ReplyAsync` and
   redirects to `returnUrl` (validated as a local URL), so a custom page can embed the discussion.
   This is the main UI deliverable for the reference scenario.

## Tests

Read access denied → null, paging boundaries, unread jump, guest vs member read tracking.
Render test (UITests) for Posts after step 4.

## Implementation notes

### Steps 1–3 — done

- `ITopicQueryService` / `TopicQueryService` and `IForumQueryService` / `ForumQueryService`
  (`YAFNET.Types/Interfaces/Services/Queries/`, `YAFNET.Core/Services/Queries/`). No new DTOs:
  the methods return `Topic`, `List<PagedMessage>`, `List<PagedTopic>` and `Forum` as the repositories do.
- `ITopicQueryService`: `GetTopicAsync` (null without read access), `ShowDeletedAsync` (admin,
  moderator of the forum or `ShowDeletedMessagesToAll`), `GetPostsAsync(actor, topic, page, size,
  messagePosition = -1, countView = false, showDeleted = null)`, `FindMessageAsync` (the given or the
  first unread message and its position), `MarkTopicNotificationsSeen` / `MarkMessageNotificationSeen`
  (activity stream), `GetAdjacentTopicAsync(next)`, `GetTopicsAsync`, `GetAnnouncementsAsync`.
  Every method returns nothing when the actor cannot read the forum.
- `IForumQueryService`: `GetReadableForums`, `IsWatchingForumAsync`, `SetForumWatchAsync`,
  `WatchAllForumsAsync`. The board index layout stays on `DataBroker.BoardLayoutAsync` (a cached
  service, not page data access); `GetBoardIndexAsync` / `GetSubForumsAsync` of the plan were not needed yet.
- The plan's `PagedList<…>` / `TopicView` / `PostView` / `FindPageOfMessageAsync` /
  `GetFirstUnreadMessageIdAsync` / `MarkTopicReadAsync` / `IncrementViewsAsync` became the methods
  above: read tracking stays on `IReadTrackCurrentUser` (the page calls it), the view counter is the
  `countView` flag of `GetPostsAsync` (as in `PostListPaged`).
- **ActiveAccess**: `Topic.ListPaged`, `ListAnnouncementsPaged` and `Forum.ListAllWithAccess` join the
  `ActiveAccess` rows, which only exist after a page load of that user. The services call
  `InsertPageAccess` first (a no-op when the rows exist, i.e. for the current user), so the lists
  also work for other actors.
- Pages converted: Posts (get, live new posts, previous/next topic, quick-reply watch option),
  Post, PrintTopic, Topics (topics, announcements, load more, live topics, watch forum), Index
  (readable forums, watch all). All five left the allow-list (92 pages remain).
- Handlers that became async keep their names (`OnGetNewPostsAsync` is still handler `NewPosts`).
- Tests: `Tests/YAFNET.Tests/Services/Queries/QueryServiceTests.cs`.

### Step 4 (TopicDiscussionViewComponent) — not done

Extracting the posts list, paging and quick reply of `Posts.cshtml` into a view component changes
the rendered page. It can only be checked with the UI tests (`YAFNET.Tests.UITests`), which need
Node.js and a running forum; they cannot run in this environment. Left for a session that can run
them; the query service it needs is in place.
