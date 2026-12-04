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

## Implementation notes

1. **Types** in `YAFNET.Types/Notifications` (namespace `YAF.Types.Notifications`): `NotificationChannels`,
   `NotificationType` (as planned), `INotificationTypeRegistry`, `INotificationTypeProvider`
   (`IEnumerable<NotificationType> GetTypes()`), and `NotificationTypeKeys` with the keys of the built-ins.
2. **Registry**: `YAF.Core.Notifications.NotificationTypeRegistry`, an Autofac singleton built from every
   `INotificationTypeProvider`.
   - The forum's types come first, whatever order the scan finds the providers in.
   - Keys ignore case. A duplicate key throws `InvalidOperationException`, so a clash fails the start.
   - `DefaultEnabled` and `Mandatory` must be subsets of `Supported` (`ArgumentException`).
   - `Get` returns null for an unknown key.
3. **Built-ins**: `CoreNotificationTypes`. The channels are exactly what each notification uses today, so nothing
   changes when 40-07 moves them onto the pipeline.
   - Mention, quote and received thanks are in-app only. The plan's "e-mail if the user enables it" for mentions
     needs new templates, so it isn't offered yet (see 40-07).
   - The watch types are in-app, e-mail and push.
   - Moderation types are e-mail only. In-app for moderators is open decision 4 (40-07).
   - `Social.BecameFriends` has `CountsAsAlert = false`: today these rows are stored with `Notification = false`.
     The in-app channel stores a type that doesn't count as an alert as read.
   - Account e-mails have `Mandatory = Email`, except role (un)assignment.
   - `Medal.Awarded` and the role e-mails are on by default, but a user can switch them off once 40-06 has the
     settings UI.
   - **Deviation**: `Forum.TopicCreated`, `Forum.ReplyCreated` and `Forum.ThanksGiven` are keys in
     `NotificationTypeKeys` but not registered types. They are activity stream entries, not notifications (the
     decision recorded in 40-07), so they don't appear in the settings or the inbox filters.
   - **Deviation**: there is no `Account.Approved`, because no such e-mail exists. `SendRegistrationNotificationToUserAsync`
     (the account data of an imported user) becomes `Account.Created`.
   - Titles reuse the existing tags where there are some (`ACCOUNT/WAS_MENTIONED`, ...). The new `NOTIFICATION/TYPE_*`
     tags are added with the settings UI (40-06).
4. **Registration**:
   - `GeneralModule` scans the forum's assemblies and the extensions' assemblies for `INotificationTypeProvider`
     (singletons, like the navigation contributors).
   - Extensions use `IForumExtensionBuilder.AddNotificationTypes(params NotificationType[])`, which registers an
     instance provider in the service collection, or `AddNotificationTypes<TProvider>()`, which adds the assembly
     to the scan. This is the `AddNotificationTypes` that 30-07 deferred.
5. **Tests**: `Notifications/NotificationTypeRegistryTests`: the core types, invalid types, and extension types in
   order.
