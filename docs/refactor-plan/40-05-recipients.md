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

## Implementation notes

1. **Specs**: `RecipientSpec` gets `Role(groupName, boardId?)`, `Admins(boardId?)`, `ForumModerators(forumId)`,
   `TopicWatchers(topicId)` and `ForumWatchers(forumId)`, next to the `User`, `Users`, `Email`, `Custom` and `Union`
   from 40-04. Each is a nested sealed record (`RoleSpec`, ...). **Deviation**: `Admins` takes an optional board, so
   the current board is the default.
2. **Resolvers**: `YAF.Core.Notifications.RecipientResolvers.cs`, one `[ExportService]` `IRecipientResolver` per spec.
   The key is the spec's record type name; a `Custom` spec uses its `ResolverKey`.
   - `Role`: `Group` by name and board (default: the current board) → `UserGroup`.
   - `Admins`: the groups with `GroupFlags.IsAdmin` (by flag, as `SendSpamBotNotificationToAdminsAsync` does), then
     only approved, non-deleted members, the rule of `GroupEmailsAsync`.
   - `ForumModerators`: `IForumAccessService.GetUsersWithRightAsync(forumId, Moderate)`. 20-02 had already moved this
     query out of `SendNotification`, so nothing else moved.
   - `TopicWatchers` / `ForumWatchers`: `WatchTopic` / `WatchForum` rows, filtered by the `WatchMailListAsync` rule
     (`NotificationType != NoNotification`, approved, not guest, not deleted) and by read access to the forum (the
     `ToWatchingUsersAsync` rule).
     - The poster is left out through `ExcludeUserId`.
     - `TopicsIPostToOrSubscribeTo` isn't a resolution rule: it makes the forum create the `WatchTopic` row when the
       user posts (`AutoWatchTopics`), so the resolver sees it as a normal watcher.
     - `TopicWatchers(t) ∪ ForumWatchers(forum of t)` minus the poster is the list the watch mails went to; the test
       checks this against `WatchMailListAsync`.
   - `Custom`: any `IRecipientResolver` service of an extension with that key. The arguments are the spec's `Args`.
3. **Tests**: `Notifications/RecipientResolverTests`:
   - watchers compared with `WatchMailListAsync` plus the read filter;
   - roles per board, admins (approved only), forum moderators;
   - a custom extension resolver combined with a role, end to end through `INotificationService`.
   `NotificationPipeline.Register` now registers the resolvers too.
