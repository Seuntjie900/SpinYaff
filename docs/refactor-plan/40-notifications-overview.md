# 40 – Custom notifications

## Today (commit 74edac319)

| Channel | Implementation | Closed because… |
|---|---|---|
| In-app inbox | `Activity` table (`UserID`, `Flags`, `TopicID`, `MessageID`, `FromUserID`, `AchievementID`, `Notification` = **unread**). `ActivityFlags` is a fixed bit set (CreatedTopic, CreatedReply, WasMentioned, ReceivedThanks, GivenThanks, WasQuoted, WatchForumReply, WatchTopicReply, BecomeFriends, UnlockedAchievement). Written by `IActivityStream` (`Services/ActivityStream.cs`, one method per kind). Read by `ActivityRepositoryExtensions`, `Notification.cshtml(.cs)` (filters per flag), `_NotificationListItems.cshtml` (an `if/else` per flag), `_MyAccountActivityListItems`. Unread counts per kind are computed in the lazy user data query (`UserRepositoryExtensions` ~line 864: ReceivedThanks, Mention, Quoted, …) → `BoardContext` (`Mention`, `Quoted`, `ReceivedThanks`, `WatchTopic`, `UnlockedAchievements`) | new kinds need new flag bits, columns for the referenced entity (only topic/message/user/achievement), new `if` branches in views, and new count columns |
| Live | SignalR `NotificationHub` + `NotificationClient.SendActivityAsync(userName, alerts)`, triggered by `ActivityNotificationEvent` → `Events/ActivityNotification.cs` | only "you have N alerts". Fine to keep |
| E-mail | `ISendNotification` / `SendNotification.cs` (755 lines): one method per case. `TemplateEmail` reads templates from the language files (`ReadTemplate`) and replaces `{key}` params. `MailService` sends inline | a new e-mail = a new interface method. Templates only come from core language files |
| Web push | `ISendPushNotification.SendTopicPushNotificationAsync` (topic only), `DeviceSubscription` table | topic-specific signature |
| Digest | `DigestService`, `DigestSendTask`, `TemplateDigestEmail` | topics only |
| User preferences | `User.NotificationType` (`UserNotificationSetting`: NoNotification / TopicsIPostToOrSubscribeTo / TopicsISubscribeTo), `User.DailyDigest`, `User.Activity`, `AutoWatchTopics`. `Profile/Subscriptions` page | not per kind and not per channel |

## Goal

An extension can define a **notification type** (for example `Content.SubmissionPending`,
`Content.SubmissionApproved`, `Content.SubmissionDeclined`), choose recipients (a user, a role,
the moderators of a forum, watchers, the owner of an entity), and send it. The forum then
delivers it through the in-app inbox (with live badge), e-mail and push, depending on the type
defaults and each user's preferences, and renders it in the notification list. The built-in
notifications move onto the same pipeline.

## Parts

| Part | File | Depends on |
|---|---|---|
| 40-01 | [40-01-types-registry.md](40-01-types-registry.md): `NotificationType` registry | 30-07 (registration API; can start with a core-only registry) |
| 40-02 | [40-02-storage.md](40-02-storage.md): generalized `Activity` storage (type key, entity ref, payload) | 40-01 |
| 40-03 | [40-03-preferences.md](40-03-preferences.md): per-type, per-channel user preferences | 40-01 |
| 40-04 | [40-04-dispatcher-channels.md](40-04-dispatcher-channels.md): `INotificationService` + channels (in-app, e-mail, push, live) | 40-02, 40-03 |
| 40-05 | [40-05-recipients.md](40-05-recipients.md): recipient resolvers (user, role, forum moderators, watchers, entity owner) | 20-02, 40-04 |
| 40-06 | [40-06-ui.md](40-06-ui.md): notification list, badge counts, settings UI driven by types | 40-02, 40-03 |
| 40-07 | [40-07-migrate-builtins.md](40-07-migrate-builtins.md): move every `ISendNotification` / `IActivityStream` method onto the pipeline | 40-04..06 |
| 40-08 | [40-08-outbox.md](40-08-outbox.md): (optional) reliable background delivery | 40-04 |
