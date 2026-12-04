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

## Implementation notes

1. **Generated, not hand-moved.** A one-off Roslyn tool (not committed: it ran once, its output is the change) read each
   `YAFNET.Core/Model/<X>RepositoryExtensions.cs` and wrote three files:
   - `YAFNET.Types/Interfaces/Data/Stores/I<X>Store.cs`: the public members, with their XML docs minus the
     `repository` parameter;
   - `YAFNET.Core/Data/OrmLite/OrmLite<X>Store.cs`: the bodies, character for character. The receiver became the field
     `repository` (the constructor takes the `IRepository<X>`). Two mechanical changes only:
     - the calls of the **private** members of an extension block (`repository.DeleteActive(…)`) became
       `this.DeleteActive(…)`, because the private members moved into the store;
     - private static helpers and fields of the class (`OrderAsTree`, `AttachTag`, `SpamTypes`, …) moved with them;
   - the forwarders in place of the old file: the same signatures and docs,
     `=> repository.Stores.Get<I<X>Store>().M(…)`.
   54 stores, ~8.9k lines moved. The public static non-extension member `CheckEmailRepositoryExtensions.HashKey`
   stays (tests and the store use it, the store through `using static`).
2. **Store access**: `repository.Stores.Get<TStore>()` and not the planned `repository.Store<TStore>()`: a C# 14
   extension block's type parameter (`IRepository<T>`'s `T`) is not inferred when the method has explicit type
   arguments, so the accessor is a property (`Stores`) that returns the repository as `IDataStoreHost`.
   - `BasicRepository<T>` implements `IDataStoreHost`. It gets its `ILifetimeScope` and resolves a store **once per
     repository**, with itself as the `IRepository<T>` constructor argument (`TypedParameter`). So a store always works
     on the repository it was called on (its `BoardID`, its events).
   - Stores are registered **per dependency**, not per scope as the plan said: an OrmLite store is bound to one
     repository, and repositories are per dependency. `DataStoreRegistration.RegisterStores` (called by `GeneralModule`
     and by the test `TestBoardContext`) registers every `YAF.Core.Data.OrmLite.OrmLite*Store` as its interfaces and
     the two generic stores. 50-05 adds the engine switch there.
3. **Generic operations**: `IRepositoryExtensions` forwards to `IEntityStore<T>` (`T : class, IEntity, new()`) and
   `IKeyedEntityStore<T>` (adds `IHaveID`: by-id, paged, `UpdateAdd`, `UpsertAsync`), implemented by
   `OrmLiteEntityStore<T>` / `OrmLiteKeyedEntityStore<T>` (bodies moved). Two interfaces because a generic interface
   cannot give single methods a stricter constraint.
   - The `class` constraint was added to the extension blocks that lacked it (`GetById`, `GetByIds`, `GetSingle`,
     `BulkInsert`, `GetByBoardId`): every model is a class and the only generic callers (`BanAdminService`) already
     have it.
   - `GetByBoardId(int? boardId)` resolves `boardId ?? repository.BoardID` in the forwarder and passes the id.
4. **`DataBroker` → `IPageLoadStore`**: the class moved to `OrmLitePageLoadStore` unchanged (including its caching).
   `DataBroker` stays as a forwarder with the same public methods, so its callers and the tests that register it are
   unchanged.
5. **Sonar**: S1125 ("unnecessary boolean literal") was reported in four moved bodies (`== true` in OrmLite
   expressions). The analyzer had not looked inside the extension blocks before. The four store files disable S1125
   with a comment, the expressions are unchanged.
6. **Checks**: the five web projects compile; `YAFNET.Tests` 2671 pass, the same 29 Lucene failures as before the change.
