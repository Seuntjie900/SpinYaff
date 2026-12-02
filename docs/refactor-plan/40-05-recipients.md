# 40-05 – Recipient resolvers

```csharp
public abstract record RecipientSpec
{
    public static RecipientSpec User(int userId);
    public static RecipientSpec Users(IEnumerable<int> ids);
    public static RecipientSpec Role(string groupName, int? boardId = null);            // YAF group
    public static RecipientSpec Admins(int boardId);
    public static RecipientSpec ForumModerators(int forumId);                           // uses IForumAccessService.GetUsersWithRightAsync(forumId, Moderate)
    public static RecipientSpec TopicWatchers(int topicId);                             // WatchTopic (+ NotificationSetting semantics)
    public static RecipientSpec ForumWatchers(int forumId);                             // WatchForum
    public static RecipientSpec Custom(string resolverKey, object args);               // extension-provided IRecipientResolver
    public static RecipientSpec Union(params RecipientSpec[] specs);
}

public interface IRecipientResolver
{
    string Key { get; }
    Task<IReadOnlyCollection<int>> ResolveAsync(RecipientSpec spec, CancellationToken ct);
}
```

## Steps

1. User/Users/Role/Admins resolvers. Role uses `UserGroup` × `Group.Name`.
2. `ForumModerators`: move the query from `SendNotification.ToModeratorsThatMessageNeedsApprovalAsync`
   (find it with `grep -n "Moderator" YAFNET.Core/Services/SendNotification.cs`) into
   `IForumAccessService` (20-02 step 5) and call it here. Include the "moderator groups" and the
   per-user moderator assignments exactly as today.
3. `TopicWatchers` / `ForumWatchers`: move the logic from `SendNotification.ToWatchingUsersAsync`
   and `UserRepositoryExtensions` (~line 637, the `WatchTopic` UNION query) including the
   `UserNotificationSetting.TopicsIPostToOrSubscribeTo` rule.
4. `Custom`: lets an extension resolve, for example, "the submitter of content 42" (its own table).

## Reference scenario mapping

- Submission created → `ForumModerators(contentForumId)` ∪ `Role("Reviewers")`.
- Approved/declined → `User(submitterId)`.
- Discussion replies → the existing `TopicWatchers` (the submitter auto-watches the created topic
  through `PostingOptions`/`NewTopicCommand.Watch`).
