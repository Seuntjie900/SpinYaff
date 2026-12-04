# 40-07 – Move the built-in notifications onto the pipeline

One commit per method. Each keeps its public signature (callers do not change), and the body
becomes "build `NotificationRequest` → `INotificationService.SendAsync`". Compare e-mails with
the recording mail service **before and after**: same recipients, subject, and body.

| Method (today) | Type key | Notes |
|---|---|---|
| `IActivityStream.AddMentionToStream` | `Forum.Mention` | in-app (+ e-mail if the user enables it, new) |
| `AddQuotingToStream` | `Forum.Quote` | |
| `AddThanksReceivedToStream` / `AddThanksGivenToStream` | `Forum.ThanksReceived` / `ThanksGiven` | given = stream only |
| `AddWatchReplyToStream` / `AddWatchTopicToStream` + `ISendNotification.ToWatchingUsersAsync` + `ISendPushNotification.SendTopicPushNotificationAsync` | `Forum.WatchTopicReply` / `WatchForumReply` | **one request, three channels**. Today these are three separate code paths. Biggest win, highest risk: keep the recipients the same |
| `AddTopicToStream` / `AddReplyToStream` | `Forum.TopicCreated` / `ReplyCreated` | stream rows (`Notification=false`). Model them as a type with `CountsAsAlert=false` and InApp-only, or keep them outside the notification pipeline as "activity stream". **Decision: keep them as activity stream**, not notifications |
| `AddBecomeFriendsToStream` | `Social.BecameFriends` | |
| `AddAchievementToStream` | `Achievement.Unlocked` | + `NotificationClient.SendAchievementUnlockedAsync` |
| `ToModeratorsThatMessageNeedsApprovalAsync` | `Moderation.MessageNeedsApproval` | moderators now **also get an in-app notification** (new, optional by default setting) |
| `ToModeratorsThatMessageWasReportedAsync` | `Moderation.MessageReported` | same |
| `ToUserWithNewMedalAsync` | `Medal.Awarded` | |
| `SendRoleAssignmentNotificationAsync` / `UnAssignment` | `Account.RoleAssigned` / `RoleUnassigned` | |
| `SendRegistrationNotificationEmailAsync`, `SendSpamBotNotificationToAdminsAsync` | `Account.Registered.Admin`, `Account.SpamBot.Admin` | recipients = admins (check the current recipient rule: the board setting for the notification address list) |
| `SendUserWelcomeNotificationAsync`, `SendVerificationEmailAsync`, `SendRegistrationNotificationToUserAsync`, `SendPasswordResetAsync`, `SendUserSuspensionNotificationAsync`, `SendUserSuspensionEndedNotificationAsync` | `Account.*` | `Mandatory = Email`. Some go to an `AspNetUsers` that has no `User` row yet. Support `RecipientSpec.Email(address, name, language)` for these |

After all are moved: mark `ISendNotification` and `IActivityStream` `[Obsolete]` (their methods
are now thin facades), and point new code to `INotificationService`.

## Implementation notes

**Commits**: one per group of methods, not one per method:

| Commit | Methods |
|---|---|
| 58ff08ff6 | stream (mention, quote, thanks received, friends, achievement) |
| afe3265e0 | watch |
| 9f4be0197 | moderators |
| e70068fc6 | medal, roles, suspension |
| 386bae9a8 | admin mails |
| 1fd940a90 | account mails |

Followed by a docs commit. The signatures are unchanged.

1. **Stream** (`ActivityStream`):
   - Mention, quote, thanks received, friends and achievement each send one request
     (`RecipientSpec.User`, `FromUserId`, `TopicId`, `MessageId`, `AchievementId`). The methods are synchronous, so
     they wait for the service (`GetAwaiter().GetResult()`, as in other places in Core).
   - The rows are the same as before, checked in `BuiltinNotificationTests`:
     - same flags (`InsertNotificationAsync` maps the key to the flags) and same unread state;
     - friends are stored as read, with no event;
     - the alerts raise `ActivityNotificationEvent` and clear the lazy data.
     The watch rows didn't clear the lazy data before; now they do.
   - **New**: a user can switch off a type's in-app notifications in the settings (40-06).
   - Mentions stay in-app only: the type has no e-mail, because there is no template. The plan's "+ e-mail if the
     user enables it" is left for later.
   - `AddThanksGivenToStream`, `AddTopicToStream` and `AddReplyToStream` stay plain activity-stream rows (the plan's
     decision).
   - `AddWatchTopicToStream` / `AddWatchReplyToStream` are unchanged but no longer called by the forum.
   - The SignalR achievement toast stays on its own event (`AchievementUnlockedEvent`): it isn't part of the
     notification row.
2. **Watch** (`ToWatchingUsersAsync`): one request (`WatchForumReply` for a new topic, `WatchTopicReply` for a
   reply).
   - Recipients: `TopicWatchers(topic) ∪ ForumWatchers(forum)`, with `ExcludeUserId` = the poster. The resolvers
     apply the `WatchMailListAsync` rule and the read check, so the recipients are the same as before (40-05 test).
   - Channels per user:
     - in-app follows `User.Activity`;
     - e-mail follows `NotificationSetting`, as the legacy defaults of 40-03;
     - push only with the VAPID keys (the board-disabled channel).
     - Each one can now be changed per type.
   - Mail: the same template, parameters, subject and recipient name. `EmailChannel` now builds the sender like
     before (`MailboxAddress.Parse(ForumEmail)` plus the board name).
   - Push: `PushContent` builds today's topic notification (`ISendPushNotification.GetTopicNotification`, now on the
     interface), in the user's language, with the unread watched topics. The in-app channel delivers first, so the
     count includes the new row, as before.
   - `SendTopicPushNotificationAsync` is kept but no longer used by the forum.
   - The three paths (stream, push, mail) are now one. The existing watch tests pass unchanged, and new tests
     cover push, no push without keys, and e-mail switched off.
3. **Moderators** (approval, reported): `ForumModerators(forumId)`.
   - The template and subject are switched for spam through `EmailTemplate` / `EmailSubjectTag`.
   - `{user}` = the user name (`EmailUserName`).
   - **Open decision 4 (in-app for moderators)**: the moderation types now support `InApp` but are **off by default**
     (`DefaultEnabled = Email`). A moderator can switch the list on in the settings. The mails are unchanged by
     default.
     - The row uses the default renderer: `NOTIFICATION/MESSAGE_NEEDS_APPROVAL_MSG` and `MESSAGE_REPORTED_MSG`, the
       forum name as the payload title, and the moderation page as the link.
     - The entity is `Forum.UnapprovedMessage` / `Forum.ReportedMessage` with the message id, so a later change can
       mark the rows as read when the message is handled. This isn't wired yet.
   - The reported variant keeps its catch-all, so it never throws.
4. **Medal, roles, suspension**: `RecipientSpec.User`, so the user's language and settings apply. Medal and roles
   can be switched off; suspension is mandatory.
   - **Small difference**: the role mails' recipient name in the `To` header is now the shown name, as in all the
     other mails. `{user}` in the text is still the user name.
5. **Admin mails**: the registration list (`NotificationOnUserRegisterEmailList`) and the admin addresses
   (`GroupEmailsAsync`, the same query as before) are `RecipientSpec.Email` recipients.
   - The registration list uses the board language. The spam-bot mail uses none, i.e. the page language, as before.
   - `EmailChannel` keeps the name of an address written as `Name <address>` when the recipient has no name.
   - An address that isn't valid is skipped; before, `Parse` threw and the error was logged.
6. **Account mails** (welcome, verification, new account, password reset):
   - `RecipientSpec.Email(address, name)` without a language, because before these used the page language, and the
     forum user may not exist yet.
   - Welcome by private message is unchanged; only its mail branch moved.
   - Verification, new account and password reset threw mail errors to the caller before. The new
     `NotificationRequest.ThrowOnFailure` keeps that: `NotificationService` rethrows, and `EmailChannel` doesn't
     swallow `MailThrottledException`. The existing `Mail_Error_Does_Not_Fail_Notifications_Test` covers both sides.
   - `SendNotificationMailAsync` is gone: every mail now goes through the pipeline, which logs a channel's error.
7. **Facades**: `[Obsolete]` conflicts with Sonar S1133, which runs as an error. So `IActivityStream`,
   `ISendNotification` and `ISendPushNotification.SendTopicPushNotificationAsync` get `<remarks>` that point new code
   to `INotificationService` / `NotificationRequest`.
8. **Tests**:
   - `TestBoardContext` (with a database) registers the pipeline by default. `NotificationPipeline.Register` is
     idempotent: a second call only replaces the registry. It also registers a `VapidConfiguration` without keys.
   - `BuiltinNotificationTests` covers the stream rows, mention switched off, and the achievement.
   - `SendNotificationTests`: all the existing tests pass unchanged. New tests cover watch push, no push, e-mail
     switched off, the moderator list opt-in, and the medal setting vs the mandatory suspension.
