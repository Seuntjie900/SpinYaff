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
