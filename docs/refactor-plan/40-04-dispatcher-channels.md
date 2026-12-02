# 40-04 – Notification dispatcher and channels

## API

```csharp
public sealed class NotificationRequest
{
    public string TypeKey { get; init; }
    public RecipientSpec Recipients { get; init; }        // 40-05
    public int? FromUserId { get; init; }
    public EntityRef Entity { get; init; }                // (EntityType, EntityKey) — optional
    public int? TopicId { get; init; }  public int? MessageId { get; init; }
    public string Url { get; init; }                      // absolute or ILinkBuilder-generated
    public object Payload { get; init; }                  // must match type.PayloadType
    public IDictionary<string, string> TemplateParams { get; init; }  // e-mail template {placeholders}
    public int? ExcludeUserId { get; init; }              // usually the actor
}

public interface INotificationService
{
    Task<NotificationResult> SendAsync(NotificationRequest request, CancellationToken ct = default);
}

public interface INotificationChannel
{
    NotificationChannels Channel { get; }
    Task DeliverAsync(NotificationDelivery delivery, CancellationToken ct);  // one recipient, one type, resolved language
}
```

## Pipeline (`NotificationService.SendAsync`)

1. Look up the type. Validate the payload type.
2. Resolve recipients (40-05) → distinct users, minus `ExcludeUserId`, minus suspended/deleted/
   unapproved users unless the type says otherwise, minus users who **ignore** the sender
   (`IUserIgnored`, the same as today for PMs/mentions. Check where it applies).
3. For each recipient: `GetEffectiveChannels(user, type)` (40-03) → call each channel.
4. Return per-channel counts and failures (logged with `ILogger`, never thrown to the caller.
   E-mail failures must not break the moderation action that triggered them).

## Channels

| Channel | Implementation |
|---|---|
| `InAppChannel` | `Activity` insert (40-02), cache invalidation `Constants.Cache.ActiveUserLazyData` (as `ActivityStream` does), raises `ActivityNotificationEvent` → SignalR badge (existing `ActivityNotification` handler) |
| `EmailChannel` | `TemplateEmail` with `type.EmailTemplate`, recipient language (`user.LanguageFile` or the board default; check how `SendNotification` picks it today) and `TemplateParams` + standard params (`{forumname}`, `{forumlink}`, `{user}`). Templates come from the language sources (30-06), so extensions ship their own templates |
| `PushChannel` | generalize `SendPushNotification`: build `PushNotification` (title/body from localization, `url`), send to all `DeviceSubscription`s of the user. Keep `SendTopicPushNotificationAsync` as a wrapper |
| `DigestChannel` | (later) store for the digest. Skip in the first version: `Supported` without `Digest` |

Extensions can add channels (Slack, SMS) by registering `INotificationChannel` with a new bit.
Reserve bits 16+ for extensions.

## Steps

1. Interfaces + `NotificationService` + `InAppChannel` + tests with the recording fakes.
2. `EmailChannel` (refactor `TemplateEmail` so it does not depend on `BoardContext.Current`
   for the language. Pass the language explicitly).
3. `PushChannel`.
4. A sample test type in the test project (end-to-end: send → Activity row + e-mail recorded + push recorded).
