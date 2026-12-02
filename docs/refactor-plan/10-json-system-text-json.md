# 10 – Migrate from Newtonsoft.Json to System.Text.Json

Independent of the other workstreams. Each part below is its own PR.

## Inventory (commit 74edac319)

| Location | Newtonsoft usage | Notes |
|---|---|---|
| `YAFNET.Types/Objects/Language/{Page,Resource,Resources,LanguageResource}.cs` | `[JsonProperty("@name")]`, `"#text"`, `"@tag"`, `[JsonConverter(typeof(ResourceListConverter))]` | Language files `wwwroot/languages/*.json` are XML→JSON conversions: a single `resource` is an object, several are an array |
| `YAFNET.Types/Extensions/ResourceListConverter.cs` | `JsonConverter`, `JToken`, `JObject` | Object-or-array → `List<Resource>` |
| `YAFNET.Core/Services/Localization/Localization.cs:622` | `JsonTextReader` + `JsonSerializer` | Loads language files |
| `YAFNET.Types/Objects/PushNotification.cs` | `[JsonProperty]` | Web push payload |
| `YAFNET.Core/Services/SendPushNotification.cs:179` | `SerializeObject(..., Formatting.Indented)` | |
| `YAFNET.Types/Extensions/SessionExtensions.cs` | `SerializeObject`/`DeserializeObject<T>` | Session values: the format must be readable after the change (sessions are short-lived, so this only matters during a rolling deploy) |
| `YAFNET.Types/Attributes/CamelCaseOutputAttribute.cs` | `NewtonsoftJsonOutputFormatter` + `CamelCasePropertyNamesContractResolver` | Used on API controller actions. A test asserts the formatter type (`Tests/YAFNET.Tests/Helpers/FileHelperReadTrackAndCamelCaseTests.cs:158`) |
| `YAFNET.Core/Logger/DbLogger.cs:260-273` | `JObject`, `SerializeObject` with settings | Event log `Description` is JSON. **Existing rows must stay readable** |
| `YetAnotherForum.NET/Pages/Admin/EventLog.cshtml.cs:107,232` | `dynamic json = JsonConvert.DeserializeObject(...)` | Reads `DbLogger` output |
| `YetAnotherForum.NET/Pages/Admin/SpamLog.cshtml.cs:97,146` | `dynamic` + `JObject.Parse` | Same |
| `YetAnotherForum.NET/Pages/Admin/EditLanguage.cshtml.cs:157` | `SerializeObject` | Writes language files. **Output must stay byte-compatible in shape** (`@name`, `#text`, single object vs array) |
| `YAFNET.Core/Helpers/StaticDataHelper.cs:52` | `DeserializeObject<List<HelpNavigation>>` | |
| `YAFNET.Core/Utilities/MimeTypes.cs:111` | `DeserializeObject<List<MimeType>>` | |
| `YAFNET.Core/Utilities/CrossSiteScriptingValidation.cs:120` | `ToJson()` extension | Used by `AntiXssMiddleware:160`. Test in `StringUtilsTests.cs:81` |
| Tests: `DbLoggerTests.cs:245` | `JObject.Parse` | |
| Package refs | `Newtonsoft.Json` (Types, Core); `Microsoft.AspNetCore.Mvc.NewtonsoftJson` in Configuration, Core, Types, Web, all Data.* projects, RazorPages, UI.Chat, all 5 YAF-*.csproj | Most are unused transitive leftovers |

Already on System.Text.Json: `PwaController`, the `GetFromJsonAsync` callers, `AbuseIpDb*`,
`GitHubRelease`, `IpLocator`, `StopForumSpamResponse`, the tag helpers.

## 10-01 Shared JSON options

- Add `YAFNET.Types/Extensions/JsonDefaults.cs` (or `Objects/YafJsonOptions.cs`) with
  `static readonly JsonSerializerOptions` presets:
  - `Default`: `PropertyNameCaseInsensitive = true`, `NumberHandling = AllowReadingFromString`,
    `ReadCommentHandling = Skip`, `AllowTrailingCommas = true`. These match Newtonsoft's lenient reading.
  - `CamelCase`: `PropertyNamingPolicy = JsonNamingPolicy.CamelCase`, `DictionaryKeyPolicy` camel case.
  - `Indented`: `WriteIndented = true`, `Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping`
    (Newtonsoft does not escape `<`, `>`, `&`, `'` or non-ASCII characters. Without this the
    language files would turn into `ä` sequences).
- Unit tests that pin these settings.
- **Done when** the options exist and are tested. Nothing uses them yet.

## 10-02 Language resources (highest risk)

- Replace `[JsonProperty]` with `[JsonPropertyName]` in `Language/*.cs`.
- Rewrite `ResourceListConverter` as `JsonConverter<List<Resource>>` (System.Text.Json):
  - read: `StartArray` → deserialize the list. `StartObject` → deserialize one `Resource`, wrap it in a list.
  - write: for exactly one item, write the object (the same shape Newtonsoft's XML conversion
    writes). Otherwise write an array. Check what `EditLanguage` writes today and match it exactly.
- `Localization.cs:622`: use `JsonSerializer.Deserialize<LanguageResource>(stream, JsonDefaults.Default)`.
- `EditLanguage.cshtml.cs:157`: use `JsonSerializer.Serialize(..., JsonDefaults.Indented)`.
- **Tests**: round-trip every file in `wwwroot/languages/*.json`. Load each with the old
  (Newtonsoft) and new code and compare the object graphs. Serialize with the new code and diff
  against the original file after normalizing whitespace. Add this as a test in `YAFNET.Tests`
  that reads the language folder.
- **Done when** every language file loads to the same graph and save → load round-trips.

## 10-03 Small deserializers

- `StaticDataHelper.cs:52`, `MimeTypes.cs:111`: `JsonSerializer.Deserialize<List<T>>(json, JsonDefaults.Default)`.
  Check the property names of `HelpNavigation` / `MimeType` against the JSON files. Add
  `[JsonPropertyName]` where the casing differs, or rely on case-insensitive matching.
- `CrossSiteScriptingValidation.ToJson()`: `JsonSerializer.Serialize(value)`. Keep the
  `StringUtilsTests` expectation (`{"Id":1,"Name":"yaf"}`, PascalCase).
- **Done when** the unit tests pass.

## 10-04 Push notifications and session

- `PushNotification.cs`: `[JsonPropertyName]`. `SendPushNotification.cs:179`: serialize with
  `JsonDefaults.Indented`. Keep `JsonIgnoreCondition` the same as Newtonsoft's (Newtonsoft
  writes nulls by default, so keep nulls).
- `SessionExtensions.cs`: switch to System.Text.Json. Check every type stored in the session
  (`grep -rn "SetJson\|GetJson"`, or whatever the extension names are) for constructors and
  get-only properties that Newtonsoft handled and System.Text.Json does not (add
  `[JsonConstructor]` or setters).
- **Done when** a push notification payload is identical in a snapshot test and session round-trips work.

## 10-05 Event log JSON (DbLogger, EventLog, SpamLog)

- `DbLogger.cs`: build the description with `JsonObject`/`JsonNode` (`System.Text.Json.Nodes`),
  or with a small record type, and serialize with `Indented`.
- `EventLog.cshtml.cs` / `SpamLog.cshtml.cs`: replace `dynamic` with `JsonNode.Parse(...)` and
  `node?["Message"]?.GetValue<string>()`, and so on. `dynamic` does not work with System.Text.Json.
  Better: move the parsing into one helper `EventLogDescription.TryParse(string, out ...)` in
  Core. That is also a services-extraction win (see 20-x).
- **Old rows**: Newtonsoft accepted some non-standard JSON (single quotes, unquoted names).
  Parse with `JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = Skip }`. If
  parsing fails, show the raw text instead of throwing.
- Update `DbLoggerTests.cs` to use `JsonNode`.
- **Done when** existing event-log entries (take a sample from an upgrade-test database) still
  render in the admin pages.

## 10-06 MVC output formatter

- `CamelCaseOutputAttribute`: replace `NewtonsoftJsonOutputFormatter` with
  `SystemTextJsonOutputFormatter(new JsonSerializerOptions(JsonSerializerDefaults.Web))`.
  `Web` defaults are camelCase plus case-insensitive. Check that nothing depends on Newtonsoft
  behaviour (reference loops, `DateTime` format: Newtonsoft writes `"2026-01-01T00:00:00"`
  without `Z` for `Unspecified`, System.Text.Json writes the same. Compare the JS that consumes
  these responses: `wwwroot/js/**`, grep `fetch(` / `.json()`).
- If every JSON action can use camelCase, consider removing the attribute and configuring
  `AddJsonOptions` globally in `ServiceCollectionExtensions` instead.
- Update the formatter assertion in `FileHelperReadTrackAndCamelCaseTests.cs:158`.
- SignalR: `ServiceCollectionExtensions.cs:197` calls `AddSignalR(...)` without
  `AddNewtonsoftJsonProtocol`, so the hubs already use System.Text.Json. Nothing to do. Also
  nothing calls `AddNewtonsoftJson()` on MVC, so the package reference is the only MVC tie-in.
- **Done when** the UI tests that use AJAX endpoints (quote, reactions, search, album, etc.) pass.

## 10-07 Remove the package references

- Remove `Newtonsoft.Json` and `Microsoft.AspNetCore.Mvc.NewtonsoftJson` from every csproj listed
  in the inventory and from the `.nuspec` files (`YAFNET.Core.nuspec`, `YAFNET.Types.nuspec`,
  `YAFNET.Web.nuspec`, data nuspecs).
- Check for transitive needs: ServiceStack (in-tree) does not need Newtonsoft. Some third-party
  packages may still pull it in transitively, which is fine as long as YAF code does not use it.
- Add a test or analyzer guard: `BannedSymbols.txt` with
  `Microsoft.CodeAnalysis.BannedApiAnalyzers` banning `N:Newtonsoft.Json`.
- **Done when** `grep -r Newtonsoft yafsrc --include=*.cs --include=*.csproj` (excluding
  obj/bin/tests that intentionally compare) returns nothing and all solutions build.

## 10-08 (Optional) ServiceStack.Text JSON

ServiceStack.Text JSON helpers (`ToJson()` from ServiceStack, `JsConfig`) disappear on their own
when OrmLite is removed (50-x). Do not migrate them now unless a place is found that still uses
them after 10-03.

## Implementation notes (done: 10-01 … 10-07)

- **Encoder**: even `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` escapes emoji (surrogate pairs) and
  non-breaking spaces. Saved language files differed from Newtonsoft's output in 5–6 texts per file.
  `YAFNET.Types/Objects/MinimalJsonEncoder.cs` escapes only what JSON requires. With it, saving each of the
  25 language files is byte-identical to the old Newtonsoft save (checked once with a temporary comparison test).
  `YAFNET.Types` now has `AllowUnsafeBlocks` for the pointer overrides of `JavaScriptEncoder`.
- **Session**: a `Hashtable` read back by System.Text.Json has `JsonElement` values. The read times
  (`SessionService.ForumRead`/`TopicRead`) are stored as `Dictionary<int, DateTime>` (the same JSON shape,
  so old session values still read).
- **CamelCaseOutput**: Newtonsoft was set up with `PreserveReferencesHandling.Objects` (`"$id"` on every
  object). No script reads it, and the System.Text.Json equivalent would wrap arrays in `$values`, so it was
  dropped. The models have no reference cycles (navigations only point one way).
- **Event log**: `EventLogDescription` (Types) is the single reader/writer of the JSON. Existing quirk kept
  on purpose: an entry **without a stack trace** shows its raw JSON in the details of Admin > Event Log / Spam
  Log (before, the formatting threw inside a catch-all). Fix it as a separate change.
- **YAFNET.RazorPages** compiles against the released NuGet packages (4.1.1), so its copied pages
  (EditLanguage, EventLog, SpamLog) only compile once packages with `JsonDefaults`/`EventLogDescription` are released.
- The unit tests now copy all language files and `wwwroot/resources/*.json` to the output, and
  `JsonDefaultsTests.Forum_Assemblies_Do_Not_Reference_Newtonsoft` guards against Newtonsoft coming back.
