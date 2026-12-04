# 40-02 – Generalized in-app notification storage

## Schema change on `Activity` (additive, backwards compatible)

| Column | Type | Purpose |
|---|---|---|
| `TypeKey` | varchar(128) NULL | the registry key. NULL for legacy rows (derive it from `Flags`) |
| `EntityType` | varchar(64) NULL | for example `"Content.Submission"` |
| `EntityKey` | varchar(128) NULL | for example `"42"` |
| `Url` | varchar(1024) NULL | target link (optional. The renderer can compute it instead) |
| `Data` | text NULL | JSON payload (System.Text.Json, the type's `PayloadType`) |
| index | `(UserID, Notification, Created)` | the inbox query. Check the existing indexes first |

Keep `Flags`, `TopicID`, `MessageID`, `FromUserID`, `AchievementID`, because built-ins use them
and the views join on them.

## Steps

1. OrmLite migration (next `MigrationNNNN` in `YAFNET.Core/Migrations`): add the columns for all
   providers (the same `ColumnExists`/`AddColumn` pattern as Migration1008). The model gets the
   properties. 50-x carries them into EF.
2. Backfill is **not** required: `ActivityTypeResolver.GetTypeKey(Activity)` returns `TypeKey ??
   MapFromFlags(Flags)`. New writes always set both: the `TypeKey`, and the legacy flags for the
   built-ins, so the old views keep working until 40-06.
3. Repository: `ActivityRepositoryExtensions` gets
   `InsertNotification(userId, typeKey, fromUserId, entity, url, data, topicId?, messageId?)`,
   `GetInboxAsync(userId, filterTypeKeys, page, size)`, `CountUnreadByCategoryAsync(userId)`,
   `MarkReadAsync(userId, id)`, `MarkReadByEntityAsync(userId, entityType, entityKey)`.
   The existing `UpdateNotification` / `UpdateTopicNotification` / `MarkAllAsRead` stay.
4. Cleanup: check `CleanUpTask` for activity pruning, and include the new rows (prune by age).
5. The inbox query must not drop custom rows: `ActivityRepositoryExtensions` line ~69 filters
   rows whose topic is deleted (`n.Item1.TopicID.HasValue && …`). Rows without a topic must survive.

## Implementation notes

1. **Schema**:
   - `Activity` gets `TypeKey` (128), `EntityType` (64), `EntityKey` (128), `Url` (1024) and `Data` (max text,
     the same `CustomField` as `Registry.Value`).
   - It also gets a `[CompositeIndex(UserID, Notification, Created)]`. The table had no index before, so there was
     nothing to reuse. The index has the default OrmLite name.
   - `Migration1011` (`AppVersion` 1011) adds each missing column with `ColumnExists`/`AddColumn`. For the index it
     takes the model's schema diff and applies only its `CreateIndex` changes, so the migration can't change
     anything else on an older database.
2. **Type of a row**: `YAF.Core.Notifications.ActivityTypeResolver`.
   - `GetTypeKey(activity)` returns `TypeKey ?? MapFromFlags(Flags)`. No backfill.
   - `GetFlags(typeKey)` gives the legacy flags of a built-in type, and 0 for other types.
   - `ActivityStream` now sets `TypeKey` on every row it writes, next to the flags.
3. **Repository** (`ActivityRepositoryExtensions`):
   - `InsertNotificationAsync(userId, typeKey, unread, fromUserId, entity, url, data, topicId, messageId,
     achievementId)` stores the type's legacy flags too. It returns the id.
   - `GetInboxAsync(userId, filterTypeKeys, pageIndex, size)` filters and pages `Notifications()` in memory, because
     rows of topics the user can no longer read are removed after the query (the page did the same).
   - **Deviation**: `CountUnreadByTypeAsync(userId)` (per type key) instead of `CountUnreadByCategoryAsync`. The
     category comes from the registry, which is a service concern, so 40-06 groups the counts.
   - `MarkReadAsync(userId, id)` (only rows of that user) and `MarkReadByEntityAsync(userId, EntityRef)`. Both raise
     `UpdateUserEvent` so the cached counts are cleared. The old `Update*Notification`/`MarkAllAsRead` stay.
   - `EntityRef(EntityType, EntityKey)` is a record in `YAF.Types.Notifications`.
4. **Queries**:
   - `Notifications()` keeps rows with `Flags == 0 && TypeKey != null`, i.e. pipeline types without legacy flags.
     The topic filter already keeps rows without a topic.
   - `Timeline()` excludes rows with `Flags == 0`, so the "your activity" stream only shows the activity of the
     user, as before.
   - The header dropdown query (`UserNotificationService.GetNotificationPageAsync`) and the views still skip custom
     rows. They get a renderer in 40-06.
5. **Cleanup**: no task prunes `Activity` today (`CleanUpTask` doesn't touch it), so pruning by age would be new
   behaviour (data deletion). It isn't added. Custom rows are deleted with their user, as before.
6. **Tests**: `Notifications/ActivityStorageTests`: the migration (columns dropped and added again, index, second
   run), the resolver round trip, the inbox and timeline, unread counts including legacy rows, and mark read by id
   and by entity.
