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

## Implementation notes

1. **Which stores have an EF version.** A store needs one only if it uses OrmLite directly (`DbAccess`,
   `SqlExpression`, `Sql.*` outside criteria). The other stores only call the generic operations, which run on the
   engine of `IEntityStore<T>` (50-06), so they need no EF version:
   - BannedEmail, BannedIp, BannedName, BannedUserAgent, BannedCountry, SpamWords, ReplaceWords and Tag;
   - CheckEmail, DeviceSubscription, UserAlbum and ReputationVote;
   - ForumReadTracking and TopicReadTracking;
   - AccessMask, AdminPageUserAccess and GroupPageAccess (its `Sql.In` criteria are translated);
   - Choice and ExternalLink.

   50-14 moves these OrmLite stores, without the prefix, out of `YAF.Core.Data.OrmLite`.
2. **EF versions** (`YAFNET.Data.EF/Stores/Ef*Store.cs`), one commit per group:
   - A: BBCode, Rank, Medal, Registry
   - B: Buddy, IgnoreUser, UserAlbumImage, UserMedal, UserAchievement, ProfileCustom, Thanks
   - C: WatchForum, WatchTopic, Activity, EventLog
   - D: ForumAccess, UserForum, UserGroup, Group, GroupMedal, ActiveAccess
   - E: Attachment, Poll, PollVote, MessageHistory, MessageReported, TopicTag, PrivateMessage, Category

   Each is a copy of the OrmLite store; only the OrmLite methods are rewritten, as LINQ, so 50-14 can delete the
   OrmLite folder. The generic calls in them still go through the repository. `GlobalUsings.cs` of the EF project
   has the usings of `YAFNET.Core` without `ServiceStack.OrmLite`, so a missed OrmLite call does not compile.
3. **OrmLite behaviour kept:**
   - `SelectMulti` with an outer join gives an empty entity for a missing row, not null: a new entity with the
     type default in every mapped column (`EntityExpressions.OrEmptyRow`). `Activity.Notifications` relies on
     `Topic.ID == 0`.
   - The outer-join projections into DTOs (`MessageHistoryTopic`) get the type defaults for a missing row.
   - `Page(pageIndex + 1, pageSize)` becomes `OrmLitePage(pageIndex, pageSize)`: no paging when one of them is null.
   - `OrderBy` replaces the order before it. `ForumAccess.ListByGroups` calls it three times, so it is ordered by
     the forum's sort order only; the EF version does the same.
   - `GetLatestConversationUserAsync` takes the last row of an unordered query; the EF version does the same.
   - The date differences in SQL fragments (`DateDiffFunction`) are compared with a parameter computed in .NET:
     whole minutes or days more than n (PostgreSQL: `FLOOR` of the minutes, the days of the interval) means
     `date <= now - (n + 1)`. On SQL Server `DATEDIFF` counts boundaries, a difference of less than a minute or day.
     The time is the application's (`DateTime.UtcNow`), not the database's.
   - Raw `UPDATE … set Flags = Flags | n` becomes `ExecuteUpdate`. It raises no events, as before.
4. **Found by the parity tests:**
   - `Medal.ListUserMedals`: OrmLite reads the date of the user's own award as `DateTime.MinValue`; EF reads the
     stored date. The only caller (`UserMedalService`) does not use the date, so the EF value is kept and the test
     leaves it out.
   - The default-value rule of 50-06 was too wide (see note 3 there). The install on EF found it.
5. **Tests** (`Tests/YAFNET.Tests.EfParity`):
   - one fixture per group: `LookupStoreParityTests`, `UserStoreParityTests`, `TrackingStoreParityTests`,
     `AccessStoreParityTests` and `ContentStoreParityTests`;
   - `EngineInstallParityTests`: a new install with `Data:Engine = EF` writes the same rows in every table as an
     install on OrmLite. Dates, GUIDs and password hashes are masked; `yaf_Migration` is skipped, because it logs
     the connection string.

   `ParitySeed` adds users (copies of the admin).
6. **Test config.** `docker-compose-PostgreSQL-test.yml` sets `Data__Engine=EF`, so the PostgreSQL UI tests run on
   EF; the stores without an EF version stay on OrmLite. **Not run here:** this machine has no Playwright
   browsers. Run the PostgreSQL scenario of `YAFNET.Tests.UITests` before relying on it.
7. **Null semantics.** OrmLite writes SQL comparisons: `x.Reason != "spam"` leaves out the rows where `Reason` is
   null. EF compares with C# semantics and keeps them. `UseRelationalNulls()` would not match OrmLite either: it
   compares a null parameter with `=`, but OrmLite writes `IS NULL` for a null value. Instead,
   `OrmLiteNullSemanticsInterceptor` (an `IQueryExpressionInterceptor`, added by `UseYaf`) rewrites every EF query,
   the stores' LINQ included:
   - `column != value` and `!(column == value)` become `column != null && column != value`;
   - `column1 == column2` becomes `column1 != null && column2 != null && column1 == column2`.

   A comparison with the constant `null` is unchanged. EF removes the check for a column it knows is not null, and
   keeps it for an outer-joined column, as OrmLite does. `GenericStoreParityTests.Null_Semantics` fails without the
   interceptor.
