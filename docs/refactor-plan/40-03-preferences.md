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

## Implementation notes

1. **Table**: `UserNotificationPreference(UserID → User, TypeKey varchar(128), Channels int)` with composite PK
   `(UserID, TypeKey)`.
   - It is created by `Migration01` (new installs), `Migration1012` and `UpgradeService.CreateTablesIfNotExists`.
     `AppVersion` is 1012.
   - The rows are deleted with their user, in `UserRepositoryExtensions.DeleteAsync`; the board delete goes through it.
2. **Service**: `INotificationPreferenceService` (Types) / `NotificationPreferenceService` (Core, per scope).
   - `Resolve(user, type, stored)` is pure, so the dispatcher can resolve many recipients after one
     `GetStoredChannelsAsync(userIds, typeKey)` query.
   - Order: `stored ∩ Supported`, otherwise the legacy/default channels; then `| Mandatory`; then minus the
     board-disabled channels, which never remove a mandatory one.
   - Legacy rules, which only apply when there is no row:
     - **watch types**: in-app ← `User.Activity`, e-mail ← `NotificationSetting != NoNotification`;
     - **`Social.BecameFriends`**: in-app ← `User.Activity` (as `BuddyRepositoryExtensions` does today).
   - **Deviation**: the plan says in-app ← `User.Activity` for all types. Mentions, quotes, received thanks and
     achievements are written today regardless of `User.Activity`, so applying it to them would change behaviour.
     They use the type default (in-app).
   - Push isn't tied to having a `DeviceSubscription`: the push channel (40-04) sends to the user's devices, so a
     user without one gets nothing, as before.
   - **Digest**: no type supports `Digest` yet, so `User.DailyDigest` isn't mapped. The digest stays as it is.
   - **Board switches**: push is disabled without VAPID keys (`VapidConfiguration.IsPwaEnabled()`), which is the
     existing check. **No e-mail switch**: the forum has no "SMTP configured" flag, and today it tries to send
     anyway and logs the error, so e-mail stays on.
   - `SetChannelsAsync` stores `channels ∩ Supported`. If that equals the user's default, it deletes the row, so the
     user follows the default again.
   - `GetPreferencesAsync(user)` returns a `NotificationPreference(Type, Effective, Stored, Available)` per type in
     registry order. `Available` = supported minus mandatory minus board-disabled, which is what the settings UI can
     switch.
3. **`ISubscriptionService`**: `GetPreferencesAsync(actor)` (empty for guests) and
   `SetPreferenceAsync(actor, typeKey, channels)` (`NotFound` for an unknown type, `AccessDenied` for guests).
4. **Recipients**: users with `NoNotification` are still not watch recipients at all (40-05 keeps the
   `WatchMailListAsync` rule). So a stored e-mail choice doesn't make them recipients: the old setting still decides
   who watches.
5. **Tests**: `Notifications/NotificationPreferenceTests` (the matrix: legacy settings, stored choice, mandatory,
   VAPID switch, set/reset, unknown type, guest). `UserDeleteTests` checks that the rows are deleted with the user.
