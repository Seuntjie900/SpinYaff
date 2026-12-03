# 30-06 – Localization resources from extensions

Prerequisite: 10-02 (System.Text.Json language loading).

## Today

`YAFNET.Core/Services/Localization/Localization.cs` loads **one** file per language
(`wwwroot/languages/<language>.json`, `LoadLanguageFile`), with `english.json` as the fallback.
Resources are `page → tag → text`. `LocalizationProvider.TranslationPage` holds the current page.
`Admin/EditLanguage` edits these files.

## Target

- An extension ships `languages/<module>/<language>.json` (the same format, `page`/`resource`
  nodes) as files or as **embedded resources** (preferred for NuGet/RCL extensions).
- `ILanguageResourceSource { IEnumerable<LanguageResource> Load(string languageFile); }`.
  The core file source is one of them. `EmbeddedLanguageResourceSource(Assembly, prefix)` is
  registered by extensions (30-07).
- Merge rule: page names are global. An extension page must not overwrite a core page. A
  conflict is a startup warning, and the core wins. Convention: prefix extension pages with the
  module name (`CONTENT_SUBMIT`).
- English fallback per extension: if `languages/content/german.json` does not exist, fall back
  to `languages/content/english.json` for those pages.
- `Admin/EditLanguage`: show extension pages read-only (or editable when they come from files).
  The page list is grouped by source.
- Cache key: include the set of sources in the language cache key (`DataCache`) so adding an
  extension invalidates it.

## Steps

1. Add the `ILanguageResourceSource` abstraction and move the current loading behind `FileLanguageResourceSource`.
2. Merge logic + tests (conflict, fallback).
3. Embedded source + an extension registration API.
4. EditLanguage grouping.

## Implementation notes

1. **Abstraction**: `ILanguageResourceSource` (Types, `YAF.Types.Interfaces.Services`): `Name`,
   `Load(languageFile)` (null when the source has no such file) and `GetVersion(languageFile)` (for the cache key).
   Implementations in `YAFNET.Core/Services/Localization`: `FileLanguageResourceSource(name, directory)` (e.g.
   `wwwroot/languages/content`; only plain file names, no paths) and `EmbeddedLanguageResourceSource(assembly,
   prefix, name)` (manifest resource `<prefix>.<file>`, case ignored; version = the module version id).
   - **Deviation**: the core file is still read by `Localizer` through `ILocalization.LoadLanguageFile` (the
     language editor, the install and the tests use that method); it is not wrapped in a source object. The sources
     are the extensions only, so a forum without extensions loads and caches exactly as before (same cache key).
2. **Merge** (`LanguageResourceMerger.Merge`, called in the cache factory of `Localizer.LoadFile`): the pages of the
   forum first, then the pages of each source in registration order. A page name that exists already (the forum's,
   or an earlier source's) is skipped with a warning (`ILogger<Localizer>`, once per load of the language, not per
   request). Names compare ignoring case, like the lookups. The forum's resource object is not changed.
3. **English fallback per extension**: a source without `<language>.json` gives its `english.json` pages (without
   the `[...]` marks of the forum's fallback, which are for missing tags of the forum's own file). A source that has
   the language file gives only that file's pages; a tag missing there falls back like any tag, to the forum's
   English file.
4. **Cache key**: `LanguageFile.<path>.<ticks>` + `.<source>:<version of the file>:<version of english.json>` per
   source, so a new extension or a changed file loads the language again.
5. **Registration**: a source is a service: `builder.RegisterInstance(new EmbeddedLanguageResourceSource(...))
   .As<ILanguageResourceSource>()`. The module API of 30-07 wraps this.
6. **Language editor**: `Admin/EditLanguage` (both page trees) lists the pages of each extension under the page
   list, read only, with "in English" when the source has no file of the language. Editing extension texts is not
   offered (embedded resources can't be written; for file sources it is a follow-up). New tags
   `ADMIN_EDITLANGUAGE/EXTENSION_PAGES`, `EXTENSION_FALLBACK` in `english.json` (both copies).
7. **Tests** (`Services/LanguageResourceSourceTests`): merge (forum page kept, warning, unchanged forum resource,
   no sources = same object), conflict between sources, English fallback, the editor's page list, cache key
   changes, file source (missing file, no paths), embedded source (a test resource
   `TestInfrastructure/languages/english.json`), and the real `Localization` with a German board and a source.
8. Also in this commit: the host menu snapshot test (30-05) is ignored in a release build, its snapshot has the
   debug-only "Test Generator" entry.
