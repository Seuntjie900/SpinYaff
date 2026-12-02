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
