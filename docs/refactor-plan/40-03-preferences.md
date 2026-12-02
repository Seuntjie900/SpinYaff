# 40-03 – Per-type, per-channel notification preferences

## Table `UserNotificationPreference`

`UserID int`, `TypeKey varchar(128)`, `Channels int` (`NotificationChannels` bits), PK `(UserID, TypeKey)`.
A row exists only when the user changed the default.

## Resolution (`INotificationPreferenceService.GetEffectiveChannels(user, type)`)

1. `type.Mandatory` channels are always on.
2. A row for (user, type) → its channels ∩ `type.Supported`.
3. Otherwise the **legacy settings** for built-in types, so nothing changes for existing users:
   - `Forum.WatchTopicReply`/`WatchForumReply` e-mail ← `User.NotificationSetting != NoNotification`
     (+ the TopicsIPostTo… semantics stay in the recipient resolver, 40-05)
   - in-app activity ← `User.Activity`
   - digest ← `User.DailyDigest`
   - push ← has a `DeviceSubscription`
4. Otherwise `type.DefaultEnabled`.
5. Board-level switches: a board setting may disable a channel globally (e-mail off when no
   SMTP is configured, push off when VAPID keys are missing. Check `BoardSettings` for the
   existing flags).

## Steps

1. Table + migration + repository + service + tests (the matrix above).
2. `ISubscriptionService` (20-07) gets `GetPreferencesAsync(actor)` / `SetPreferenceAsync(actor, typeKey, channels)`.
3. The UI goes in 40-06.
