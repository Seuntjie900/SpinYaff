# 50-01 – Data-access seam (no behaviour change)

## Goal

Make the data implementation swappable **per area** without touching callers, so OrmLite and EF
can run side by side and be compared.

## Shape

For every `YAFNET.Core/Model/<X>RepositoryExtensions.cs`:

```csharp
// YAFNET.Types/Interfaces/Data/Stores/ITopicStore.cs
public interface ITopicStore
{
    Task<(Topic, Message)> SaveNewAsync(Forum forum, string subject, ...);   // the same signatures as today's extension methods, minus the IRepository<Topic> receiver
    bool CheckForDuplicate(string subject);
    …
}

// YAFNET.Core/Data/OrmLite/OrmLiteTopicStore.cs   — the existing method bodies moved here unchanged
// (the `repository` receiver becomes a ctor-injected IRepository<Topic> / IDbAccess)

// YAFNET.Core/Model/TopicRepositoryExtensions.cs — kept as thin forwarders so callers are untouched:
extension(IRepository<Topic> repository)
{
    public Task<(Topic, Message)> SaveNewAsync(...) => repository.Store<ITopicStore>().SaveNewAsync(...);
}
```

`repository.Store<TStore>()` resolves from the service locator (`BoardContext.Current.Get<TStore>()`,
or better the repository's own scope).

## Rules

- **Move, do not edit.** Each method body moves character for character. Calls to other
  extension methods inside bodies (`this.GetRepository<Forum>().X()`) keep working through the forwarders.
- Generic operations (`IRepositoryExtensions` in Core: Insert/Update/UpdateOnly/…) get the same
  treatment through `IEntityStore<T>` (50-06 implements EF).
- `DataBroker` → `IPageLoadStore` (GetPageLoad, BoardLayout, ActiveUserLazyData, Digest topics, Moderators).
- Store names: `I<Entity>Store`. Lifetimes: `InstancePerScope`.

## Order

Mechanical. One PR per 5–10 files, small ones first (they are also the first EF ports in 50-07):
`AccessMask, ActiveAccess, Activity, AdminPageUserAccess, Attachment, BBCode, Banned*, Buddy,
Category, CheckEmail, Choice, DeviceSubscription, EventLog, ForumAccess, ForumReadTracking,
Group, GroupMedal, IgnoreUser, Medal, MessageHistory, MessageReported, Poll, PollVote,
PrivateMessage, ProfileCustom, Rank, Registry, ReplaceWords, ReputationVote, SpamWords, Tag,
Thanks, TopicReadTracking, TopicTag, UserAchievement, UserAlbum(Image), UserForum, UserGroup,
UserMedal, WatchForum, WatchTopic`, then `Active, Board, Forum, User, Topic, Message`, then `DataBroker`.

## Done when

All tests pass unchanged and `Model/*` only contains forwarders. After workstream 20, the
services can inject `I*Store` directly, and the forwarders can be deleted in 50-14.
