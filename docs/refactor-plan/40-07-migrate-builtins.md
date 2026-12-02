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
