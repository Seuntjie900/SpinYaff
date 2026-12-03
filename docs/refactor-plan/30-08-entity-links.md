# 30-08 – Linking forum entities to custom entities

Prerequisites: 20-03 (posting with `PostingOptions.ExternalLink`), 20-07 (`AttachmentOwner.External`), 30-07.

## Why

Custom content and forum topics must point at each other: the content page shows the
discussion of "its" topic, and the topic page should link back to the content ("This topic
discusses: <content title>"). Attachments uploaded for content items should reuse the forum's
upload storage, size limits and download checks.

## Design: one generic link table (core)

```
ExternalLink
  ID            int PK
  BoardID       int
  ExtensionName nvarchar(64)    -- "Content"
  EntityType    nvarchar(64)    -- "Submission"
  EntityKey     nvarchar(128)   -- "42" (string, so GUID keys work too)
  TopicID       int NULL  FK Topic   (ON DELETE: set null + raise event)
  AttachmentID  int NULL  FK Attachment
  Created       datetime
  UNIQUE (ExtensionName, EntityType, EntityKey, TopicID)
  INDEX (TopicID)
```

```csharp
public interface IExternalLinkService
{
    Task LinkTopicAsync(string ext, string type, string key, int topicId);
    Task<int?> GetTopicIdAsync(string ext, string type, string key);
    Task<ExternalLink> GetByTopicAsync(int topicId);           // for the backlink on Posts
    Task UnlinkAsync(...);
}
public interface IExternalLinkRenderer   // provided by the extension
{
    bool CanRender(ExternalLink link);
    Task<(string text, string url)> GetBacklinkAsync(ExternalLink link);
}
```

- `IPostingService.CreateTopicAsync(..., options)`: if `options.ExternalLink` is set,
  create the link in the same transaction.
- `Posts.cshtml`: if `GetByTopicAsync` returns a link and a renderer accepts it, show a backlink banner.
- Topic deleted / moved / merged: raise `TopicDeletedEvent` (check whether the existing delete
  raises an event) so the extension can react, for example by clearing its discussion
  reference. On topic merge, move the links.
- Attachments with `AttachmentOwner.External`: `Attachment.MessageID` is a non-nullable `int`
  (no FK attribute), and `0` already means "uploaded, not yet attached to a message". External
  attachments keep `MessageID = 0` and get an `ExternalLink` row (`AttachmentID`). Find the code
  that cleans up orphan `MessageID = 0` attachments (`grep -rn "MessageID == 0" yafsrc/YAFNET.Core`)
  and make it skip attachments that have an `ExternalLink`. Storage is `FileData` (in the
  database) or a file in the uploads folder, depending on the board setting. The external owner
  uses the same storage.

## Why not let extensions add columns to Topic?

It would need schema changes in core tables for every extension and every provider. A link
table keeps the core schema stable. Extensions keep their own tables (50-x `AddEntityModel`).

## Steps

1. Model + OrmLite migration (`Migration1009`/`1010`), repository, service, tests.
2. Posting integration + Posts backlink.
3. Attachment external owner + cleanup task exclusion.

## Implementation notes

1. **Model**: `ExternalLink` (`YAFNET.Types/Models`). Its columns are as planned, plus a FK to `Board`.
   - **Deviation**: the unique constraint covers (ExtensionName, EntityType, EntityKey, TopicID, AttachmentID) and
     is named `UC_ExternalLink_Entity`. The generated name was longer than the 63/64 characters PostgreSQL and MySQL
     allow. AttachmentID is in it because SQL Server treats NULLs as equal in a unique constraint: without it, an
     entity could have only one attachment link.
   - The table is created by `Migration01`, `UpgradeService.CreateTablesIfNotExists` and the new `Migration1010`.
     `BoardInfo.AppVersion` is now 1010.
   - `ExternalLinkRef(Extension, EntityType, EntityKey)` and `ExternalBacklink(Text, Url)` are in `YAF.Types.Objects`.
2. **Service**: `IExternalLinkService` / `ExternalLinkService` ([ExportService], per scope, current board):
   - `LinkTopicAsync` (idempotent);
   - `GetTopicIdAsync` and `GetByTopicAsync`;
   - `GetBacklinkAsync(topicId)`: the first `IExternalLinkRenderer` that accepts the link and returns a backlink;
   - `LinkAttachmentAsync` and `GetAttachmentIdsAsync`;
   - `UnlinkAsync(entity, topicId?)`.
   The repository extensions are `ExternalLinkRepositoryExtensions` (`AddAsync`, `ListAsync`, `RemoveTopicAsync`).
3. **Posting**: `PostingOptions.ExternalLink`. `CreateTopicAsync` adds the link right after the topic is saved.
   - **Deviation**: it is not in one transaction with the topic, because the forum's topic save
     (`SaveNewAsync`) has no transaction to join.
4. **Backlink**: `Html.TopicBacklinkAsync(topicId)` (`YAFNET.Web/HtmlHelpers/TopicBacklink.cs`) renders an info
   alert above the posts (both `Posts.cshtml` trees). The text is the new tag `POSTS/EXTERNAL_BACKLINK` (both
   english.json copies), followed by the renderer's text as a link. A topic without a link, or with no renderer
   that accepts it, renders nothing, so the page is unchanged.
5. **Delete, move, merge**:
   - `TopicRepositoryExtensions.DeleteAsync` (all deletes go through it) now raises the new `TopicDeletedEvent`
     (ForumId, TopicId, Erased, Links). The existing delete raised no topic event.
   - A topic marked as deleted keeps its links.
   - Erasing a topic removes its links before the topic row goes. A link that also has an attachment keeps the
     attachment and loses the topic.
   - When a topic is erased, its last post's delete erases the topic once more (existing behaviour), so the event
     can come twice. One of the two has no links.
   - Move and split keep the link with the original topic. The forum has no topic merge, so links are not moved.
   - Board delete removes the board's links first.
6. **Attachments**:
   - An extension saves the attachment with the forum's storage (`IAttachmentService.Save` / the upload
     controller). The attachment keeps `MessageID = 0`, and the extension links it with `LinkAttachmentAsync`.
   - `AttachmentRepositoryExtensions.Delete` removes the attachment's links (user delete and post delete go
     through it).
   - There is no cleanup task for orphan `MessageID = 0` attachments (the grep finds none), so there is nothing to
     exclude. A future cleanup must skip attachments that have an `ExternalLink`.
   - The `AttachmentOwner` type of 20-07 was not added (20-12 kept `Save(actor, ...)`). The link table carries the
     ownership.
7. **Tests** (`Extensibility/ExternalLinkTests`):
   - posting with the option;
   - the backlink (no link, no renderer, renderer);
   - soft delete and erase with the event;
   - an attachment link and its removal on delete;
   - unlink.
