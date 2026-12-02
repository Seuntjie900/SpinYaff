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
