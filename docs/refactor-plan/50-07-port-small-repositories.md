# 50-07 – Port the small repositories to EF

One PR per group. For each store: EF implementation, parity tests, switch the default to EF for
PostgreSQL in the test config.

| Group | Stores |
|---|---|
| A – lookup lists | `BannedEmail`, `BannedIp`, `BannedName`, `BannedUserAgent`, `BannedCountry`, `SpamWords`, `ReplaceWords`, `BBCode`, `Tag`, `Rank`, `Medal`, `Registry` |
| B – per-user simple | `Buddy`, `IgnoreUser`, `CheckEmail`, `DeviceSubscription`, `UserAlbum`, `UserAlbumImage`, `UserMedal`, `UserAchievement`, `ProfileCustom`, `ReputationVote`, `Thanks` |
| C – tracking | `ForumReadTracking`, `TopicReadTracking`, `WatchForum`, `WatchTopic`, `Activity`, `EventLog` |
| D – access | `AccessMask`, `ForumAccess`, `UserForum`, `UserGroup`, `Group`, `GroupMedal`, `AdminPageUserAccess`, `ActiveAccess` (+ `VAccess` keyless reads) |
| E – content-adjacent | `Attachment`, `Poll`, `Choice`, `PollVote`, `MessageHistory`, `MessageReported` (+ audit), `TopicTag`, `PrivateMessage`, `Category` |

## Translation notes

- `SqlExpression<T>` with `Join`/`LeftJoin` + `SelectMulti<A,B,C>` → LINQ joins returning tuples
  (`Tuple<A,B,C>` is what callers expect: build it in the projection).
- `expression.Column<T>(x => x.Prop)` raw fragments → rewrite as LINQ. If a fragment is
  provider-specific SQL that LINQ cannot express, use `FromSql` through the dialect service (50-09)
  and add a comment.
- `OrmLiteConfig.DialectProvider.GetQuotedValue(date)` in SQL strings → parameters.
- Bit-flag columns (`Flags & 4 = 4`): EF translates `(x.Flags & 4) == 4`. Keep the expression shape.
- Dates: OrmLite stores `DateTime` as `timestamp without time zone` on PostgreSQL (check in
  50-03). Npgsql 6+ refuses `DateTimeKind.Utc` → `timestamp` unless
  `AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true)` is set, or the columns
  are mapped as `timestamp with time zone`. **Decide in 50-02**. Recommended: keep the column
  type, map with `HasColumnType("timestamp without time zone")`, and normalize kinds in a value
  converter (`DateTime.SpecifyKind(…, Utc)` on read), because YAF uses `DateTime.UtcNow` everywhere.
