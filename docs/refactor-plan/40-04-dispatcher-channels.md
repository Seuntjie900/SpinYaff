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

## Implementation notes

1. **API** (`YAF.Types.Notifications`):
   - `NotificationRequest` as planned. Extras:
     - `AchievementId`;
     - `EmailTemplate` / `EmailSubjectTag` overrides (for example the spam approval mail);
     - `EmailUserName`: `{user}` is the user name instead of the shown name, as some forum mails do today;
     - `PushContent`: a per-recipient push notification, for the topic push.
   - `EntityRef` (40-02), `NotificationRecipient` (user or bare address, names, language), `NotificationDelivery`,
     `NotificationResult` (recipients, delivered per channel, failures), `INotificationService`
     (`SendAsync`, `MarkReadAsync(userId, entity)`).
   - `NotificationType` gets:
     - `EmailSubjectPage`/`EmailSubjectTag`: forum subjects live on `COMMON`/`REGISTER`, not on the type's text page;
     - `FilterRecipients`: see 3.
2. **Deviation**: `INotificationChannel.DeliverAsync(IReadOnlyList<NotificationDelivery>, ct)` takes every delivery of
   one request for that channel, and returns the delivered count. One delivery at a time would mean one SMTP
   connection per watcher. Today `ToWatchingUsersAsync` sends all mails through one connection (`SendAllAsync`),
   and the e-mail channel does the same. A channel of an extension loops over the list.
3. **`NotificationService`** (per scope, `[ExportService]`):
   - Looks up the type (unknown → `ArgumentException`) and checks the payload type (`ArgumentException`). The
     payload is serialized with `JsonDefaults.Default`.
   - Resolves the recipients:
     - `User`, `Users`, `Email`, `Union` are handled in the service; other specs go to `IRecipientResolver` by key
       (40-05). An unknown key → `ArgumentException`.
     - Users are distinct and kept in spec order, minus `ExcludeUserId`. E-mail addresses are distinct ignoring case,
       and empty ones are skipped.
   - **Recipient filter**: the plan's filter (unapproved, deleted, suspended, guests, users who ignore the sender)
     applies to types with `FilterRecipients = true`, which is the default for extension types.
     - The forum's types set it to false. Today's recipients aren't filtered that way: suspended users get watch
       mails, and suspension mails go to suspended users. Filtering them would change behaviour.
     - Mentions don't check ignores today either.
   - Gets the stored preferences of all recipients in one query, then `Resolve` per recipient. A bare e-mail
     recipient only gets `Email`.
   - Calls each registered channel once, ordered by bit (in-app first). A channel exception is logged
     (`"<type> Notification Error (<channel>)"`) and counted in `Failures`, never thrown.
4. **Channels** (`[ExportService]`, per scope):
   - `InAppChannel`: `InsertNotificationAsync` with `unread = CountsAsAlert`. For alert types it also raises
     `ActivityNotificationEvent` (the SignalR badge) and clears `ActiveUserLazyData`, as `ActivityStream` does.
   - `EmailChannel`: one `TemplateEmail` per recipient in the recipient's language (`UserHelper.GetUserLanguageFile`,
     the rule of the existing mails; null for a bare address = the request's language, as today). It adds the
     request's params and `{user}`; `TemplateEmail` adds `{forumname}`/`{forumlink}`.
     - The subject is `string.Format(GetText(subjectPage, subjectTag, language), boardName)`.
     - Addresses that don't parse are skipped, as the watch mails do. All messages go out with one `SendAllAsync`.
       `MailThrottledException` is silent (the mail service has logged it).
     - `TemplateEmail` already takes the language explicitly (`TemplateLanguageFile`), so it isn't refactored.
   - `PushChannel`: `request.PushContent(recipient)`, or a default: title = e-mail subject, body = inbox text with
     (sender display name, payload `Title`), the action URL, and an unread count of the alert types.
     - It sends through the new `ISendPushNotification.SendAsync(user, notification)` (all the user's devices on the
       current board). `SendTopicPushNotificationAsync` stays.
     - Push is only on when VAPID is configured (40-03).
   - **Digest**: no channel, as planned.
5. **Tests**:
   - `Notifications/NotificationServiceTests` uses a test type with all three channels and an extension channel on
     bit 16. It covers:
     - end to end: Activity row, e-mail, push, badge event, union, exclude;
     - per-user channel choices;
     - the recipient filter for extension types versus forum types;
     - bare e-mail recipients;
     - a failing mail server;
     - invalid requests;
     - mark read by entity.
   - `TestInfrastructure/NotificationPipeline.Register(builder)` registers the pipeline in test containers.
