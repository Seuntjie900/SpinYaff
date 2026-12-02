# 20-03 – Posting service (topics and messages)

**Priority: high.** The reference scenario creates a topic when content is approved, and lets
users reply to that topic from the content page.

## Source pages and their logic

| Page | Handlers / helpers holding domain logic |
|---|---|
| `PostTopic.cshtml.cs` (542) | `IsPostReplyVerified`, `IsPostReplyDelay`, `CheckForumModerateStatus`, `PostReplyHandleNewTopicAsync`, `OnPostPostReplyAsync` (spam check, approval flags, `Topic.SaveNewAsync`, watch, `ISendNotification.ToModeratorsThatMessageNeedsApprovalAsync` / `ToWatchingUsersAsync`, search index, events), `UpdateWatchTopicAsync` |
| `PostMessage.cshtml.cs` (626) | the same set for replies + `InitQuotedReplyAsync`, `PostReplyHandleReplyToTopicAsync` |
| `EditMessage.cshtml.cs` (518) | `IsPostReplyVerified`, `PostReplyHandleEditPostAsync`, `InitEditedPostAsync` (edit rights, edit reason, history) |
| `DeleteMessage.cshtml.cs` | `OnPostDeleteAsync`, `OnPostRestoreAsync` |
| `MoveMessage.cshtml.cs` | `OnPostMoveAsync`, `OnPostCreateAndMoveAsync`, `CanModerateAsync` |
| `Posts.cshtml.cs` | `CreateQuickReplyAsync`, `OnPostLockTopic`/`Unlock`, `OnPostDeleteTopicAsync`, `HandleWatchTopicAsync` |
| `Post.cshtml.cs` | `CreateQuickReplyAsync`, `HandleWatchTopicAsync` (duplicate of Posts) |
| `MessageHistory.cshtml.cs` | `OnPostRestoreAsync` |
| `YAFNET.Core/Controllers/PostsController.cs`, `TopicController.cs`, `MultiQuoteController.cs` | check for the same patterns |

PostTopic, PostMessage and EditMessage contain **near-duplicate** validation code. Removing that
duplication is the main gain.

## API

```csharp
public record NewTopicCommand(int ForumId, string Subject, string Description, string Styles,
    string Body, short Priority, bool Persistent, bool Watch, string GuestName, string[] Tags = null);
public record ReplyCommand(int TopicId, int? ReplyToMessageId, string Body, bool Persistent, bool Watch, string GuestName);
public record EditMessageCommand(int MessageId, string Subject, string Description, string Styles, string Body,
    short? Priority, string EditReason, bool Persistent, bool Watch);

public record PostOutcome(Topic Topic, Message Message, bool NeedsApproval, bool FlaggedAsSpam);

public interface IPostingService
{
    ServiceResult ValidateBody(IForumActor actor, string body);                      // ISEMPTY, ISEXCEEDED
    ServiceResult CheckFloodDelay(IForumActor actor);                               // "wait" + seconds
    Task<ServiceResult<PostOutcome>> CreateTopicAsync(IForumActor actor, NewTopicCommand cmd, PostingOptions options = null);
    Task<ServiceResult<PostOutcome>> ReplyAsync(IForumActor actor, ReplyCommand cmd, PostingOptions options = null);
    Task<ServiceResult<PostOutcome>> EditAsync(IForumActor actor, EditMessageCommand cmd);
    Task<ServiceResult> DeleteMessageAsync(IForumActor actor, int messageId, string reason, bool eraseCompletely);
    Task<ServiceResult> RestoreMessageAsync(IForumActor actor, int messageId);
    Task<ServiceResult> RestoreHistoryAsync(IForumActor actor, int messageId, DateTime edited);
    Task<ServiceResult> MoveMessageAsync(IForumActor actor, int messageId, int targetTopicId);
    Task<ServiceResult<Topic>> SplitToNewTopicAsync(IForumActor actor, int messageId, int forumId, string subject);
}

public interface ITopicService
{
    Task<ServiceResult> LockAsync(IForumActor actor, int topicId, bool locked);
    Task<ServiceResult> DeleteTopicAsync(IForumActor actor, int topicId, bool eraseCompletely);
    Task<ServiceResult> MoveTopicAsync(IForumActor actor, int topicId, int forumId, bool leavePointer, int? linkDays);
    Task<ServiceResult> SetWatchAsync(IForumActor actor, int topicId, bool watch);
}

public class PostingOptions
{
    public bool SkipAccessCheck { get; init; }     // trusted callers (system workflow), never from user input
    public bool SkipSpamCheck { get; init; }
    public bool SkipFloodCheck { get; init; }
    public bool? ForceApproved { get; init; }      // e.g. content already approved by a moderator
    public bool SendWatchNotifications { get; init; } = true;
    public ExternalLinkRef ExternalLink { get; init; }   // (Extension, EntityType, EntityKey). Added in 30-08; links the new topic to a custom entity in the same transaction
}
```

`PostingOptions` is what the reference scenario needs: "when a moderator approves content,
create the discussion topic in forum F as the submitting user, already approved, no spam check".

## Steps (each a commit)

1. Create `PostingService` and move `IsPostReplyVerified` → `ValidateBody` + subject/guest-name
   checks, and `IsPostReplyDelay` → `CheckFloodDelay`. Switch all three pages to the service.
   This removes the duplication first.
2. Move `CheckForumModerateStatus` and the approval flag logic into a private
   `DetermineApproval(actor, forum, rights, isSpam)`.
3. Move the spam check (`ISpamCheck.CheckPostForSpam` + the spam handling branch that bans or
   flags the user) into the service. Keep the `BoardSettings.SpamMessageHandling` switch identical.
4. `CreateTopicAsync`: move `PostReplyHandleNewTopicAsync` and the tail of
   `OnPostPostReplyAsync` (watch, search index, events, notifications). The page keeps only:
   preview, redirect target, `Notify` for the approval message.
5. `ReplyAsync` from PostMessage, then make `Posts.CreateQuickReplyAsync` and
   `Post.CreateQuickReplyAsync` use it.
6. `EditAsync` from EditMessage.
7. Delete/restore/move/split, then the `ITopicService` operations from `Posts` and `Moderate/Forums`.
8. Controllers: `PostsController`, `TopicController`. Move whatever they do directly.

## Watch out for

- `BBCodeHelper.EncodeCodeBlocks`, `HtmlTagHelper.StripHtml` ordering: keep the exact same
  sequence. Move it as is.
- `Input.From` gets changed by the validation (truncation to 100 characters, defaulting the
  guest name). Return the normalized values in the result instead of mutating the input.
- Event/cache side effects (`IRaiseEvent`, `DataCache.Remove(...)`, `UpdateForumStats`,
  `UpdateTopicLastPost`). Keep their order.
- Attachments: posting links pending attachments to the message. Find where
  (`grep -n Attachment PostMessage.cshtml.cs`) and include it in the command (`AttachmentIds`).

## Tests

Guest post with an empty/too long/member name, flood delay, duplicate subject, moderated forum
(admin bypass), spam flagged (each `SpamMessageHandling` mode), watch on/off,
`SkipAccessCheck` path, notification calls recorded by the fake mail service.
