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
