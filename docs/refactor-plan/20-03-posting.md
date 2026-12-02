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

## Implementation notes

### Part 1 (steps 1–6): create / reply / quick reply / edit — done

- `IPostingService` (`YAFNET.Types/Interfaces/Services/Posting/`), `PostingService`
  (`YAFNET.Core/Services/Posting/`), commands, `PostOutcome`, `PostValidation`, `PostingOptions`
  and `PostingErrors` in `YAFNET.Types/Objects/Commands/Posting/PostingCommands.cs`.
- **Validation returns the guest name** (`PostValidation(Result, GuestName)`) instead of mutating the
  input: the page calls `Validate*` first, copies `GuestName` back into `Input.From` (the default
  name only after the body checks passed, cut to 100 characters on `GUEST_NAME_TOOLONG`, exactly as
  before), then calls `CreateTopicAsync` / `ReplyAsync` / `EditAsync`, which validate again
  (rule 3; costs a second duplicate-subject / member-name query).
- **Localization pages**: the errors keep the page the text came from — `POSTTOPIC` for new topics,
  `POSTMESSAGE` for replies/edits. Missing tags fall back to the first page that has the tag
  (`Localizer.GetText`), e.g. `POSTTOPIC.WAIT` shows `DELETEMESSAGE.WAIT` and `ISEMPTY`
  `CHARACTER_CHECKER.ISEMPTY`; using the same page keeps that.
- **Spam handling** is one private method with the per-page log texts copied verbatim (including the
  stray `S` prefix of the PostTopic "rejected" entry and the CRLF line breaks of the raw strings). The
  `SpamMessageDetected` entries have a fixed source, so the logger category (now `PostingService`)
  does not show. The spam check gets `actor.User.Email` instead of the `AspNetUsers` e-mail (the
  same value; the membership user is only loaded for "delete and ban"). "Delete and ban" returns a
  failure with tag `PostingErrors.SpamUserDeleted`, which the callers show as nothing (as before).
- **Quick reply** (`PostsModalController.Reply`) is its own method `QuickReplyAsync`, not
  `ReplyAsync`: it differs in many details (spam name "Guest", stripped text for the spam check and
  the activity stream, no persistent flag, `POSTS.EMPTY_MESSAGE`, the watch is updated before saving,
  flag log text without the period). Moving it as is keeps the behaviour. The flood check uses
  `GetUserLastPosted` for members too (the page used the page-load `LastPosted`, the same query).
- The posting IP is `actor.IpAddress`, **empty for actors outside a request** (`Message.IP` is NOT NULL).
- `PostingOptions.ForceApproved` applies to new topics and replies only, edits ignore it.
- `MentionHelper.NotifyMentionedAndQuotedUsers` became `NotifyMentionedAndQuotedUsersAsync` and reads
  the read right from `IForumAccessService` (20-02's deferred caller).
- `EditMessage` keeps its `CanEditPostCheck` (page values) as the early redirect; the service has the
  same rule (`CanEditAsync`). The page-side duplicates `IsPostReplyVerified`, `IsPostReplyDelay`,
  `CheckForumModerateStatus`, `UpdateWatchTopicAsync` are gone from all three pages.
- The three pages stay on the allow-list: their `OnGet` still reads `WatchTopic` / `TopicTag` /
  quoted messages for the form (query side; moves with 20-05/20-07).
- Tests: `Tests/YAFNET.Tests/Services/Posting/PostingServiceTests.cs` (validation branches, guest
  names, access, locks, flood, moderated forum variants, every spam mode, watch, tags, quick reply, edit).
- `TestBoardContext` (with a database) now also registers `PostingService`. The quick-reply test in
  `ControllerActionTests` seeds a real recent post for the flood delay instead of setting the page-load
  `LastPosted` (the service reads the same value from the database).

### Part 2 (step 7): delete / restore / history / move / split, topic operations — done

- `IPostingService` got `CanDeleteAsync`, `CanRestoreAsync`, `DeleteMessageAsync` (returns the topic,
  `null` when it is gone), `RestoreMessageAsync`, `RestoreHistoryAsync(actor, messageId, edited)`
  (the invariant `yyyy-MM-dd HH:mm:ss.fff` stamp of the view), `MoveMessageAsync` and
  `SplitToNewTopicAsync` (in `PostingService.Messages.cs`, the class is `partial`).
- New `ITopicService` / `TopicService` (`SetLockedAsync` returns whether the state changed, so the
  bulk lock counts stay right; `DeleteTopicAsync(eraseTopic)`; `MoveTopicAsync`; `IsWatchingAsync`;
  `SetWatchAsync`).
- `IForumAccessService.CanModerateAsync(actor, forumId)`: the "target forum" rule of the moves
  (`ModeratorAccess` or an admin-group row for the forum; it replaces the `ActiveAccess` queries
  of MoveMessage, Moderate/Forums and `PostsModalController.MoveTopic`).
- **Admins**: `Moderate/Forums` is open to board admins without moderator access
  (`ModerateForumPage`), the Posts page buttons are not. The topic service lets admins act; the Posts
  page keeps its own `ForumModeratorAccess` check in front, so both pages behave as before.
- `MoveTopicAsync` checks "same forum" before the access checks (the dialog did; its test relies on it).
- Pages converted: DeleteMessage (delete, restore), MoveMessage (move, create-and-move),
  MessageHistory (restore), Posts (lock, unlock, delete, watch, unwatch, `HandleWatchTopicAsync`),
  Post (`HandleWatchTopicAsync`), Moderate/Forums (move, lock/unlock, delete), PostsModalController
  (`MoveTopic`). Handlers that became async keep their handler names (`OnPostLockTopicAsync` is still
  handler `LockTopic`).
- **Step 8 (PostsController answer marking, TopicController topic list) moves to 20-12** with the
  other controllers.
- Tests: `Services/Posting/MessageModerationTests.cs`. `TestBoardContext` registers `TopicService`
  and `ForumAccessService` per dependency (the tests act as several requests in one container; the
  production registration caches per request). The `MoveTopic_Test` controller test sets the moderator
  access that the `[Authorization]` filter requires, since the service checks it as well.
