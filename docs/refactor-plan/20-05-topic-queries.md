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
