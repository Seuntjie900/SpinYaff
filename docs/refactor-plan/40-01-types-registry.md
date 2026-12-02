# 40-01 – Notification type registry

```csharp
[Flags] public enum NotificationChannels { None = 0, InApp = 1, Email = 2, Push = 4, Digest = 8 }

public sealed class NotificationType
{
    public string Key { get; init; }                     // "Content.SubmissionApproved", built-ins "Forum.Mention", …
    public string Category { get; init; }                // grouping in the settings UI and the inbox filters: "Forum", "Social", "Content"
    public NotificationChannels Supported { get; init; }
    public NotificationChannels DefaultEnabled { get; init; }
    public NotificationChannels Mandatory { get; init; } // users cannot switch these off (e.g. password reset e-mail, account approval)
    public string TextPage { get; init; }                // localization page for title/description/inbox text
    public string TitleTag { get; init; }                // settings UI label
    public string InboxTextTag { get; init; }            // "{0} approved your submission {1}" — args from the payload
    public string EmailTemplate { get; init; }           // template name, resolved through 30-06 sources
    public string Icon { get; init; }                    // Font Awesome name for the inbox
    public bool CountsAsAlert { get; init; } = true;     // contributes to the badge
    public Type PayloadType { get; init; }               // serialized with System.Text.Json into Activity.Data (40-02)
    public Type RendererType { get; init; }              // optional INotificationRenderer for custom inbox HTML/links
}

public interface INotificationTypeRegistry
{
    void Register(NotificationType type);
    NotificationType Get(string key);
    IReadOnlyCollection<NotificationType> All { get; }
}
```

## Steps

1. Add the types and a singleton registry with duplicate-key detection.
2. `CoreNotificationTypes` registers the built-ins with keys that map 1:1 to today's cases.

   | Key | Today |
   |---|---|
   | `Forum.TopicCreated`, `Forum.ReplyCreated` | `ActivityFlags.CreatedTopic/CreatedReply` (stream only, `Notification=false`) |
   | `Forum.Mention` | `WasMentioned` |
   | `Forum.Quote` | `WasQuoted` |
   | `Forum.ThanksReceived` / `Forum.ThanksGiven` | `ReceivedThanks` / `GivenThanks` |
   | `Forum.WatchForumReply` / `Forum.WatchTopicReply` | `WatchForumReply` / `WatchTopicReply` + `ToWatchingUsersAsync` e-mail + push |
   | `Social.BecameFriends` | `BecomeFriends` |
   | `Achievement.Unlocked` | `UnlockedAchievement` |
   | `Moderation.MessageNeedsApproval`, `Moderation.MessageReported` | `ToModeratorsThatMessageNeedsApprovalAsync`, `…WasReportedAsync` (e-mail only today) |
   | `Account.Registered.Admin`, `Account.SpamBot.Admin`, `Account.Welcome`, `Account.Verify`, `Account.PasswordReset`, `Account.Suspended`, `Account.SuspensionEnded`, `Account.RoleAssigned`, `Account.RoleUnassigned`, `Account.Approved`, `Medal.Awarded` | the remaining `ISendNotification` methods (e-mail only, mostly `Mandatory`) |
3. Extensions register through `IForumExtensionBuilder.AddNotificationTypes` (30-07). Before
   30-07 exists, any `INotificationTypeProvider` service found by `[ExportService]` registers types.
