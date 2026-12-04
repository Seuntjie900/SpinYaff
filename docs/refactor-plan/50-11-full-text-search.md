# 50-11 – Full-text search

## Today

Search is **Lucene.Net** (`YAFNET.Core/Services/Search.cs`, `ISearch`): an on-disk index of
messages (subject, message, user, forum, topic tags), fed by `UpdateSearchIndexTask` and by
post/edit/delete hooks (`AddSearchIndexItem`, `UpdateSearchIndexItem`,
`DeleteSearchIndexRecordBy*`). Queries: `SearchPagedAsync` (with highlighting), `SearchSimilar`
(similar topics), `CountHits`, `SearchDefaultAsync`. Forum read access is applied by filtering
on forum ids. The database is not involved in search, apart from feeding the index.

## Keeping it working on EF

1. Port the index-feed queries (`Message` store: messages changed since the last index run,
   `SearchMessage` projection) in 50-08. Lucene itself does not change.
2. Parity: index the same seeded database with both engines and compare the documents.

This alone keeps search working the same.

## Database full-text search provider (new, PostgreSQL first)

Lucene's disk index is awkward for web farms/containers (shared index, write lock), and the
OrmLite fork already supports PostgreSQL `tsvector`/GIN (`PostgreSQLDialectProvider.ToTsVector`,
`[FullTextIndex]`). Add an alternative `ISearch` implementation, selectable by configuration:
`BoardConfiguration:SearchProvider = Lucene | Database` (default Lucene).

1. **Split `ISearch`** into `ISearchIndexer` (add/update/delete/clear/optimize) and `ISearchQuery`
   (paged/similar/count). The DB provider's indexer is a no-op, because the database keeps the
   index up to date. Keep `ISearch` as a facade so callers do not change.
2. PostgreSQL schema (EF migration, PostgreSQL only):
   - `Message`: a stored generated column
     `SearchVector tsvector GENERATED ALWAYS AS (to_tsvector(<config>, coalesce("Message",''))) STORED`
     + GIN index. Topic subject: the same on `Topic` (`Topic`, `Description`), or a combined
     search on the join.
   - text search config: `simple` by default. Make it a board setting mapped to the PostgreSQL
     config name (`english`, `german`, …). The forum language does not decide it, because boards
     are multilingual.
   - Npgsql EF: `HasGeneratedTsVectorColumn(...)` + `HasIndex(...).HasMethod("GIN")`.
3. Queries with `EF.Functions.WebSearchToTsQuery(config, input)`, `Matches`, ordered by
   `Rank`/`RankCoverDensity`, paged. Highlighting with `ts_headline` (`EF.Functions` has no
   wrapper: map a `DbFunction`, or highlight in memory with the same highlighter helper the
   Lucene path uses). Filter by readable forums (`IForumAccessService.GetForumIdsWithRightAsync(actor, Read)`).
4. `SearchSimilar` (similar topics on the posts page): `plainto_tsquery` of the topic subject
   with `|` between words, top N by rank, excluding the current topic.
5. Input syntax: Lucene supports `"phrase"`, `+must`, `-not`, `field:`. `websearch_to_tsquery`
   supports quotes, `-` and `or`. Document the differences. The OrmLite fork's
   `OrmLiteFullTextSearch.ParseSearch` (prefix matching for each word) is a model for prefix
   search (`word:*`).
6. Tests: the same search scenarios run against both providers. Assert on result **sets** (not
   order) for simple terms, phrases, exclusion, forum access filtering, deleted/unapproved messages excluded.

## Other providers (with 50-13)

| Provider | Database FTS | Note |
|---|---|---|
| SQL Server | `CONTAINS`/`FREETEXT` + full-text catalog | FTS is optional in SQL Server installs (and was removed from YAF before, `Migration80.RemoveLegacyFullTextSearch`). Keep Lucene as the default |
| MySQL/MariaDB | `FULLTEXT` index + `MATCH … AGAINST` (Pomelo: `EF.Functions.Match`) | InnoDB min token size |
| SQLite | FTS5 virtual table + triggers (raw SQL in the migration) | |

The database provider is **optional** for every database. Lucene stays the portable default.

## Implementation notes (PostgreSQL)

1. **Lucene on EF:** nothing was left to do. The index feed (`GetAllSearchMessagesByForum`, `TopicTag.ListAll`,
   `Forum.ListAll`) went to stores with EF versions in 50-08. `CoreStoreParityTests` compares the `SearchMessage`
   lists of both engines, and these are the documents Lucene indexes.
2. **`ISearch` split** (Types): `ISearchIndexer` (add, update, delete, clear, optimize, and the new `HasOwnIndex`)
   and `ISearchQuery` (paged, similar, count, default). `ISearch : ISearchIndexer, ISearchQuery` is the facade, so
   the callers did not change. `UpdateSearchIndexTask` does nothing when `HasOwnIndex` is false.
3. **Configuration:** `BoardConfiguration:SearchProvider = Lucene | Database` (enum `SearchProvider`, default
   Lucene). `ServicesModule` resolves `ISearch` to `Search` (Lucene) or `DatabaseSearch`.
4. **`DatabaseSearch`** (Core) works like the Lucene search, except for the matching:
   - the same access as Lucene: the forums the user can read (`VAccess`, and the forum filter); deleted and
     unapproved posts only in the forums the user moderates; no deleted or moved topics;
   - newest first, at most `ReturnSearchMax`, then grouping by topic and paging;
   - the results are mapped and formatted like the Lucene documents: hidden content removed, the words marked
     with the Lucene markers, BB codes formatted, `ReplaceHighlightMarkers`, the user texts html encoded. The
     highlighting is done in memory, with no `ts_headline`, so the formatting is the same. A long post is cut to
     the fragments (`ReturnSearchMax` characters, at most 20) that contain a match.
   - Similar topics use the words of the title without Lucene's English stop words. With "any word" matching,
     "the" would otherwise match almost every topic.
   - Errors are logged and give no results, as with Lucene. On the OrmLite engine the store throws
     `NotSupportedException`, which explains the setting.
5. **Store and SQL:**
   - `IFullTextSearchStore` (Types) has an OrmLite version that refuses and `EfFullTextSearchStore`.
   - The EF store runs the SQL of the provider: `IYafDbProvider.FullTextSearch` (`IYafFullTextSearchSql`), which is
     `null` for a provider without full-text search.
   - The posts of a results page are read with LINQ, like the index feed, with the tags of their topics.
6. **PostgreSQL** (`PostgreSqlFullTextSearchSql`, migration `FullTextSearch`, embedded
   `Migrations/Scripts/FullTextSearch.sql`):
   - Generated stored columns `"SearchVector" tsvector`:
     - posts: `to_tsvector('simple', <text without hidden content>)`. The hidden BB codes are removed with one
       non-greedy `regexp_replace` per tag. In PostgreSQL the first quantifier decides how greedy a whole pattern
       is, so one pattern with an alternation would remove the text between two hidden blocks.
     - topics: `to_tsvector('simple', "Topic")`.
   - A GIN index on each, named with the qualifier (`IX_{qualifier}Message_SearchVector`), so the index-name limit
     of 50-04 does not apply.
   - **Not in the EF model:** the entities never read the columns, the model and its snapshot are unchanged, and
     OrmLite databases still read fine.
   - Queries:
     - paged: `websearch_to_tsquery('simple', input)` on the text **or** the subject, newest first;
     - similar: `to_tsquery` with `|` between the quoted words, ranked by `ts_rank`, one post per topic (its first
       visible one), without the topic shown;
     - count: like Lucene, posts whose text matches, whatever the user can see, up to 1000.
   - **Text search configuration: `simple`, fixed** (deviation from item 2 of the plan, which made it a board
     setting). A stored generated column has one configuration, and all boards share one `Message` table, so it
     cannot be per board. `simple` has no stemming and no stop words, so it works for every language. A language
     configuration for a single-language forum would be a migration that recreates the columns: a follow-up if
     anyone needs it.
   - Cost: the columns and GIN indexes are created on every EF database, also with the Lucene search (a migration
     cannot depend on the configuration). The upgrade rewrites the `Message` table once.
7. **Differences from Lucene** (input syntax, item 5):
   - all words by default (Lucene: any word);
   - `"phrase"`, `-word` and `or` work;
   - no `field:`, `+`, wildcards (`*` is ignored), fuzzy or prefix search; no stemming (`apple` does not find
     `apples`);
   - all words must be in the text, or all in the subject; the author and the tags are not searched;
   - the similar topics are one row per topic (Lucene grouped by the title);
   - the fragments of a long post are joined with " ... ".
8. **Tests:**
   - `Tests/YAFNET.Tests/Services/DatabaseSearchTests.cs` (17): the Lucene scenarios on `DatabaseSearch` with an
     in-memory store. Covered: access passed on, highlighting in formatted text and link URLs, excluded words not
     highlighted, fragments, hidden content, paging, grouping, the limit, empty input, errors logged, similar topics
     with stop words, count.
   - `Tests/YAFNET.Tests.EfParity/FullTextSearchTests.cs` (9): the SQL on a forum installed on EF, compared as result
     sets. Covered: words, case, readable forums, moderators, deleted topics, all words, phrases, exclusion, `or`,
     subjects, hidden content (`[hide]`, `[HIDE-THANKS=2]`), newest first and the limit, similar topics (without the
     shown topic, quotes in a word, no stemming), count, and the posts read with their tags.
   - The schema tests list the generated columns and indexes as expected differences ("EF" and "UpgradedEF"). The
     column-order test skips generated columns, and the install row parity skips `SearchVector`.
   - Not done: the same scenarios against the real Lucene `Search` in one test (its `LuceneSearchTests` are among the
     29 Lucene tests that already fail here), and a request through `SearchController` with the setting on. Both
     wait for an EF host test (50-13).
9. **Fixed on the way:** the `.gitignore` entry `sql` also matched the folder `Migrations/Sql`, so the SQL of the
   baseline was missing from the 50-04 commit. The folder is `Migrations/Scripts` now (separate commit).
