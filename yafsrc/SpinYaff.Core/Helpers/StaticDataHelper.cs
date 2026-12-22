/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed to the Apache Software Foundation (ASF) under one
 * or more contributor license agreements.  See the NOTICE file
 * distributed with this work for additional information
 * regarding copyright ownership.  The ASF licenses this file
 * to you under the Apache License, Version 2.0 (the
 * "License"); you may not use this file except in compliance
 * with the License.  You may obtain a copy of the License at

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace SpinYaff.Core.Helpers;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Language;

/// <summary>
/// The static data helper.
/// </summary>
public static class StaticDataHelper
{
    /// <summary>
    /// The language and the code of the language files (by path), read again when a file has changed (upstream
    /// YAF.NET 21f86162f4).
    /// </summary>
    private readonly static ConcurrentDictionary<string, LanguageFileHeader> LanguageFileHeaders =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The language files with their translated texts of <see cref="LanguageFiles"/>.
    /// </summary>
    private static LanguageFilesCache languageFilesCache;

    /// <summary>
    /// Loads the help menu json.
    /// </summary>
    /// <returns>List&lt;HelpNavigation&gt;.</returns>
    public static List<HelpNavigation> LoadHelpMenuJson()
    {
        var json = File.ReadAllText(Path.Combine(BoardContext.Current.Get<BoardInfo>().WebRootPath,
            BoardContext.Current.Get<BoardFolders>().Resources, "helpMenu.json"));

        return JsonSerializer.Deserialize<List<HelpNavigation>>(json, JsonDefaults.Default);
    }

    /// <summary>
    /// Gets the Friend list modes.
    /// </summary>
    /// <returns>IReadOnlyCollection&lt;SelectListItem&gt;.</returns>
    public static IReadOnlyCollection<SelectListItem> FriendListModes()
    {
        var modesList = new List<SelectListItem>();

        var modes = EnumExtensions.GetAllItems<FriendMode>();

        var localization = BoardContext.Current.Get<ILocalization>();

        modes.ForEach(mode =>
            {
                switch (mode)
                {
                    case FriendMode.Friends:
                        modesList.Add(
                            new SelectListItem(localization.GetText("FRIENDS", "BUDDYLIST"), mode.ToInt().ToString()));
                        break;
                    case FriendMode.ReceivedRequests:
                        modesList.Add(
                            new SelectListItem(
                                localization.GetText("FRIENDS", "PENDING_REQUESTS"),
                                mode.ToInt().ToString()));
                        break;
                    case FriendMode.SendRequests:
                        modesList.Add(
                            new SelectListItem(
                                localization.GetText("FRIENDS", "YOUR_REQUESTS"),
                                mode.ToInt().ToString()));
                        break;
                }
            });

        return modesList;
    }

    /// <summary>
    /// Gets the My Topics Page Topic List Modes.
    /// </summary>
    /// <returns>IReadOnlyCollection&lt;SelectListItem&gt;.</returns>
    public static IReadOnlyCollection<SelectListItem> TopicListModes()
    {
        var localization = BoardContext.Current.Get<ILocalization>();

        var modesList = new List<SelectListItem>();

        var modes = EnumExtensions.GetAllItems<TopicListMode>();

        modes.ForEach(
            mode => modesList.Add(
                new SelectListItem(
                    localization.GetText("MYTOPICS", mode == TopicListMode.User ? "MYTOPICS" : $"{mode}Topics"),
                    mode.ToInt().ToString())));

        return modesList;
    }

    /// <summary>
    /// Gets the Gender List
    /// </summary>
    /// <returns>
    /// Returns a Select List with all country names (localized).
    /// </returns>
    public static IReadOnlyCollection<SelectListItem> Gender()
    {
        var localization = BoardContext.Current.Get<ILocalization>();

        var genderList = new List<SelectListItem>();

        var genders = EnumExtensions.GetAllItems<Gender>();

        genders.ForEach(
            gender => genderList.Add(
                new SelectListItem(localization.GetText("GENDER", gender.ToString()), gender.ToString())));

        return genderList;
    }

    /// <summary>
    /// Gets all country names list(localized).
    /// </summary>
    /// <returns>
    /// Returns a List with all country names list(localized)
    /// </returns>
    public static IReadOnlyCollection<SelectListItem> Countries()
    {
        var localization = BoardContext.Current.Get<ILocalization>();

        var countriesList = new List<SelectListItem>();

        var item = new SelectListItem(localization.GetText("COMMON", "NONE"), null);

        countriesList.Add(item);

        var countries = localization.GetNodesUsingQuery("COUNTRY", x => x.Tag.StartsWith(string.Empty))
            .OrderBy(c => c.Text).ToList();

        if (countries.Count > 2000)
        {
            return countriesList;
        }

        countries.ForEach(node => countriesList.Add(new SelectListItem(node.Text, node.Tag)));

        return countriesList;
    }

    /// <summary>
    /// Gets all region names (localized)
    /// </summary>
    /// <param name="culture">The culture.</param>
    /// <returns>
    /// Returns a Data Table with all region names (localized)
    /// </returns>
    public static IReadOnlyCollection<SelectListItem> Regions(string culture)
    {
        return Regions(BoardContext.Current.Get<ILocalization>(), culture);
    }

    /// <summary>
    /// Gets all country names list(localized).
    /// </summary>
    /// <param name="localization">The localization.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>
    /// Returns a Data Table with all country names list(localized)
    /// </returns>
    public static IReadOnlyCollection<SelectListItem> Regions(ILocalization localization, string culture)
    {
        var list = new List<SelectListItem> { new(localization.GetText("COMMON", "NONE"), null) };

        var countries = localization.GetNodesUsingQuery("REGION", x => x.Tag.StartsWith($"RGN_{culture}_")).ToList();

        countries.ForEach(
            node => list.Add(new SelectListItem(node.Text, node.Tag.Replace($"RGN_{culture}_", string.Empty))));

        return list;
    }

    /// <summary>
    /// Gets all Language Files
    /// </summary>
    /// <returns>
    /// Returns a List with all Language Files
    /// </returns>
    public static IReadOnlyCollection<Culture> LanguageFiles()
    {
        var webRootPath = BoardContext.Current.Get<BoardInfo>().WebRootPath;

        // Get all language files info
        var dir = new DirectoryInfo(Path.Combine(webRootPath, BoardContext.Current.Get<BoardFolders>().Languages));

        var files = dir.GetFiles("*.json");

        // the files are only read again when one of them has changed (reading all of them took about 150 ms)
        var signature = string.Join(
            "|",
            files.OrderBy(file => file.FullName, StringComparer.OrdinalIgnoreCase)
                .Select(file => $"{file.FullName}:{file.LastWriteTimeUtc.Ticks}:{file.Length}"));

        var cached = languageFilesCache;

        if (cached?.Signature != signature)
        {
            cached = new LanguageFilesCache(signature, ReadLanguageFiles(files));
            languageFilesCache = cached;
        }

        // copies, a caller may change them
        return cached.Files.ConvertAll(
            culture => new Culture
            {
                CultureTag = culture.CultureTag,
                CultureFile = culture.CultureFile,
                CultureEnglishName = culture.CultureEnglishName,
                CultureNativeName = culture.CultureNativeName,
                CultureDisplayName = culture.CultureDisplayName,
                TranslatedPercentage = culture.TranslatedPercentage,
                TranslatedCount = culture.TranslatedCount,
                TagsCount = culture.TagsCount
            });
    }

    /// <summary>
    /// Reads the language files and counts their translated texts.
    /// </summary>
    /// <param name="files">The language files.</param>
    /// <returns>The language files with how much of them is translated.</returns>
    private static List<Culture> ReadLanguageFiles(FileInfo[] files)
    {
        var list = new List<Culture>();

        var resources = new List<LanguageResource>();

        var tagsCount = 0;

        files.ForEach(file =>
        {
            var languageResource = BoardContext.Current.Get<ILocalization>().LoadLanguageFile(file.FullName);

            if (file.Name == "english.json")
            {
                tagsCount = languageResource.Resources.Page.Sum(page => page.Resource.Count);
            }

            resources.Add(languageResource);

            list.Add(new Culture
            {
                CultureTag = languageResource.Resources.Code,
                CultureFile = file.Name,
                CultureEnglishName = languageResource.Resources.Language
            });
        });

        // texts of other languages that differ from english count as translated,
        // missing pages / texts (e.g. an older language file) count as not translated
        var sourceResources = resources.FirstOrDefault(x => x.Resources.Code == "en");

        resources.ForEach(
            resource =>
            {
                var countTranslated = 0;

                if (sourceResources != null)
                {
                    countTranslated = sourceResources.Resources.Page.Sum(
                        sourcePage =>
                        {
                            var translatePage = resource.Resources.Page.Find(p => p.Name == sourcePage.Name);

                            return translatePage is null
                                       ? 0
                                       : sourcePage.Resource.Count(
                                           sourceResource =>
                                           {
                                               var translateResource =
                                                   translatePage.Resource.Find(r => r.Tag == sourceResource.Tag);

                                               return translateResource != null && !string.Equals(
                                                          sourceResource.Text,
                                                          translateResource.Text,
                                                          StringComparison.InvariantCultureIgnoreCase);
                                           });
                        });
                }

                if (resource.Resources.Language == "English")
                {
                    countTranslated = tagsCount;
                }

                var resourceFile = list.First(x => x.CultureTag == resource.Resources.Code);

                resourceFile.TranslatedPercentage = tagsCount > 0 ? countTranslated * 100 / tagsCount : 0;
                resourceFile.TranslatedCount = countTranslated;
                resourceFile.TagsCount = tagsCount;
            });

        return list;
    }

    /// <summary>
    /// The cultures IetfLangTags (4-letter).
    /// </summary>
    /// <returns>
    /// The cultures filtered by first 2 letters in the language tag in a language file
    /// </returns>
    public static IReadOnlyCollection<Culture> Cultures()
    {
        var list = new List<Culture>();

        var webRootPath = BoardContext.Current.Get<BoardInfo>().WebRootPath;

        // Get all language files info
        var dir = new DirectoryInfo(Path.Combine(webRootPath, BoardContext.Current.Get<BoardFolders>().Languages));

        var files = dir.GetFiles("*.json");

        var tags = new Dictionary<string, string>();

        files.ForEach(
            file =>
                {
                    var code = GetLanguageFileHeader(file).Code;

                    tags.Add(file.Name, code.IsSet() ? code : "en-US");
                });

        var cultures = CultureInfo.GetCultures(CultureTypes.SpecificCultures);

        cultures.ForEach(
            ci =>
                {
                    list.AddRange(
                        from tag in tags
                        where !ci.IsNeutralCulture && tag.Value.ToLower()[..2]
.Contains(ci.TwoLetterISOLanguageName, StringComparison.CurrentCultureIgnoreCase)
                        select new Culture
                                   {
                                       CultureTag = ci.IetfLanguageTag,
                                       CultureFile = tag.Key,
                                       CultureEnglishName = ci.EnglishName,
                                       CultureNativeName = ci.NativeName,
                                       CultureDisplayName = ci.DisplayName
                                   });
                });

        return list;
    }

    /// <summary>
    /// Gets the available Languages
    /// </summary>
    public static IReadOnlyCollection<SelectListItem> Languages()
    {
        var list = new List<SelectListItem>();

        var webRootPath = BoardContext.Current.Get<BoardInfo>().WebRootPath;

        // Get all language files info
        var dir = new DirectoryInfo(Path.Combine(webRootPath, BoardContext.Current.Get<BoardFolders>().Languages));

        var files = dir.GetFiles("*.json");

        var tags = new Dictionary<string, string>();

        files.ForEach(
            file =>
                {
                    var code = GetLanguageFileHeader(file).Code;

                    tags.Add(file.Name, code.IsSet() ? code : "en-US");
                });

        var cultures = CultureInfo.GetCultures(CultureTypes.SpecificCultures);

        cultures.ForEach(
            ci =>
                {
                    list.AddRange(
                        from tag in tags
                        where !ci.IsNeutralCulture && tag.Value.ToLower()[..2]
                                  .Contains(ci.TwoLetterISOLanguageName.ToLower())
                        select new SelectListItem {Text = ci.NativeName, Value = ci.IetfLanguageTag});
                });

        return list;
    }

    /// <summary>
    /// The cultures IetfLangTags (4-letter).
    /// </summary>
    /// <returns>
    /// The cultures filtered by first 2 letters in the language tag in a language file
    /// </returns>
    public static IReadOnlyCollection<Culture> NeutralCultures()
    {
        var list = new List<Culture>();

        var webRootPath = BoardContext.Current.Get<BoardInfo>().WebRootPath;

        // Get all language files info
        var dir = new DirectoryInfo(Path.Combine(webRootPath, BoardContext.Current.Get<BoardFolders>().Languages));

        var files = dir.GetFiles("*.json");

        // Create an array with tags
        var tags = new Dictionary<string, string>();

        // Extract available language tags into the array
        files.ForEach(file =>
            {
                var code = GetLanguageFileHeader(file).Code;

                tags.Add(file.Name, code.IsSet() ? code : "en-US");
            });

        var cultures = CultureInfo.GetCultures(CultureTypes.SpecificCultures);

        cultures.ForEach(
            ci =>
                {
                    list.AddRange(
                        from tag in tags
                        where tag.Value.ToLower()[..2]
                            .Contains(ci.TwoLetterISOLanguageName.ToLower())
                        select new Culture
                                   {
                                       CultureTag = ci.IetfLanguageTag,
                                       CultureFile = tag.Key,
                                       CultureEnglishName = ci.EnglishName,
                                       CultureNativeName = ci.NativeName,
                                       CultureDisplayName = ci.DisplayName
                                   });
                });

        return list;
    }

    /// <summary>
    /// Gets language tag info from language file tag.
    /// </summary>
    /// <param name="fileName">Name of the file.</param>
    /// <returns>
    /// A default full 4-letter culture from the existing language file.
    /// </returns>
    public static string CultureDefaultFromFile(string fileName)
    {
        if (fileName.IsNotSet())
        {
            return "en-US";
        }

        string rawTag;

        var webRootPath = BoardContext.Current.Get<BoardInfo>().WebRootPath;

        // Get all language files info
        var dir = new DirectoryInfo(Path.Combine(webRootPath, BoardContext.Current.Get<BoardFolders>().Languages));

        var files = dir.GetFiles(fileName);

        if (files.Length <= 0)
        {
            return null;
        }

        try
        {
            rawTag = GetLanguageFileHeader(files[0]).Code;
        }
        catch (Exception)
        {
            return "en-US";
        }

        var cultures = CultureInfo.GetCultures(CultureTypes.SpecificCultures);

        var tag = cultures.Find(
            ci => !ci.IsNeutralCulture
                  && rawTag.ToLower()[..2].Contains(ci.TwoLetterISOLanguageName.ToLower())
                  && ci.IetfLanguageTag.Length == 5)?.IetfLanguageTag;

        return tag ?? "en-US";
    }

    /// <summary>
    /// Get All Themes
    /// </summary>
    /// <returns>
    /// Returns a Data Table with all Themes
    /// </returns>
    public static IReadOnlyCollection<SelectListItem> Themes()
    {
        var webRootPath = BoardContext.Current.Get<BoardInfo>().WebRootPath;

        var dir = new DirectoryInfo(Path.Combine(webRootPath, "css", "themes"));

        var list = new List<SelectListItem>();

        dir.GetDirectories().Select(folder => folder.Name)
            .ForEach(theme => list.Add(new SelectListItem(theme, theme)));

        return list;
    }

    /// <summary>
    /// Get all time zones.
    /// </summary>
    /// <returns>
    /// Returns a Data Table with all time zones.
    /// </returns>
    public static IReadOnlyCollection<SelectListItem> TimeZones()
    {
        return TimeZones(TimeZoneInfo.GetSystemTimeZones());
    }

    /// <summary>
    /// Gets all Time Zones
    /// </summary>
    /// <param name="getSystemTimeZones">The get system time zones.</param>
    /// <returns>
    /// Returns a Data Table with all Time Zones
    /// </returns>
    public static IReadOnlyCollection<SelectListItem> TimeZones(
        IReadOnlyCollection<TimeZoneInfo> getSystemTimeZones)
    {
        var list = new List<SelectListItem>();

        getSystemTimeZones.ForEach(
            timeZoneInfo => list.Add(new SelectListItem(timeZoneInfo.DisplayName, timeZoneInfo.Id)));

        return list;
    }

    /// <summary>
    /// Gets all topic times.
    /// </summary>
    /// <returns>
    /// Returns a Data Table with all topic times.
    /// </returns>
    public static IReadOnlyCollection<SelectListItem> TopicTimes()
    {
        var list = new List<SelectListItem>();

        string[] textArray = [
            "all", "last_day", "last_two_days", "last_week", "last_two_weeks", "last_month", "last_two_months",
                "last_six_months", "last_year"
        ];

        string[] textArrayProp = [
            "All", "Last Day", "Last Two Days", "Last Week", "Last Two Weeks", "Last Month", "Last Two Months",
                "Last Six Months", "Last Year"
        ];

        for (var i = 0; i < textArray.Length; i++)
        {
            var item = new SelectListItem
                           {
                               Text = BoardContext.Current.Get<ILocalization>().TransPage == null
                                          ? textArrayProp[i]
                                          : BoardContext.Current.Get<ILocalization>().GetText(textArray[i]),
                               Value = i.ToString()
                           };

            list.Add(item);
        }

        return list;
    }

    /// <summary>
    /// Gets the List with Page Entries to Show
    /// </summary>
    /// <returns>
    /// Returns List with Page Entries
    /// </returns>
    public static List<SelectListItem> PageEntries()
    {
        var list = new List<SelectListItem>();

        string[] textArray = ["ENTRIES_5", "ENTRIES_10", "ENTRIES_20", "ENTRIES_25", "ENTRIES_50"];

        textArray.ForEach(
            text =>
                {
                    var item = new SelectListItem
                                   {
                                       Text = BoardContext.Current.Get<ILocalization>().GetText("COMMON", text),
                                       Value = text.Replace("ENTRIES_", string.Empty)
                                   };

                    list.Add(item);
                });

        return list;
    }

    /// <summary>
    /// Gets the topic priorities.
    /// </summary>
    /// <returns>IReadOnlyCollection&lt;SelectListItem&gt;.</returns>
    public static IReadOnlyCollection<SelectListItem> TopicPriorities()
    {
        var list = new List<SelectListItem>();

        var normal = new SelectListItem(BoardContext.Current.Get<ILocalization>().GetText("normal"), "0");

        list.Add(normal);

        var sticky = new SelectListItem(BoardContext.Current.Get<ILocalization>().GetText("sticky"), "1");

        list.Add(sticky);

        var announcement = new SelectListItem(BoardContext.Current.Get<ILocalization>().GetText("announcement"), "2");

        list.Add(announcement);

        return list;
    }

    /// <summary>
    /// Get a string array of the supported image file types.
    /// </summary>
    /// <returns>System.String[].</returns>
    public static string[] ImageFormats => ["webp", "jpg", "jpeg", "gif", "png", "bmp"];

    /// <summary>
    /// Reads a language file (its code for the culture lists).
    /// </summary>
    /// <param name="fileName">The full name of the file.</param>
    /// <returns>The language file.</returns>
    private static LanguageResource ReadLanguageFile(string fileName)
    {
        using var file = File.OpenRead(fileName);

        return JsonSerializer.Deserialize<LanguageResource>(file, JsonDefaults.Default);
    }

    /// <summary>
    /// Gets the language and the code of a language file: read once, and again when the file has changed. The lists
    /// of the cultures read every language file (about 750 KB each) on each call before.
    /// </summary>
    /// <param name="file">The language file.</param>
    /// <returns>The language and the code of the file.</returns>
    private static LanguageFileHeader GetLanguageFileHeader(FileInfo file)
    {
        if (LanguageFileHeaders.TryGetValue(file.FullName, out var header)
            && header.LastWriteTimeUtc == file.LastWriteTimeUtc && header.Length == file.Length)
        {
            return header;
        }

        var (language, code) = LoadLanguageFileHeader(file.FullName);

        header = new LanguageFileHeader(file.LastWriteTimeUtc, file.Length, language, code);

        LanguageFileHeaders[file.FullName] = header;

        return header;
    }

    /// <summary>
    /// Reads the language and the code of a language file (<c>@language</c> and <c>@code</c>): only the start of the
    /// file, they are written before the texts; the whole file is read if they are not found there.
    /// </summary>
    /// <param name="fileName">The path of the file.</param>
    /// <returns>The language (e.g. English) and the code (e.g. en), null if the file doesn't have them.</returns>
    private static (string Language, string Code) LoadLanguageFileHeader(string fileName)
    {
        var buffer = new byte[16 * 1024];
        int length;

        using (var stream = File.OpenRead(fileName))
        {
            length = stream.ReadAtLeast(buffer, buffer.Length, false);
        }

        var json = buffer.AsSpan(0, length);

        if (json.StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF]))
        {
            json = json[3..];
        }

        var reader = new Utf8JsonReader(
            json,
            length < buffer.Length,
            new JsonReaderState(new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }));

        string language = null, code = null;

        try
        {
            // the properties of "Resources" (depth 2), until the end of the start of the file
            while (reader.Read())
            {
                if (reader.TokenType != JsonTokenType.PropertyName || reader.CurrentDepth != 2)
                {
                    continue;
                }

                var name = reader.GetString();

                if (!reader.Read())
                {
                    break;
                }

                if (reader.TokenType == JsonTokenType.String && name!.Equals("@language", StringComparison.OrdinalIgnoreCase))
                {
                    language = reader.GetString();
                }
                else if (reader.TokenType == JsonTokenType.String && name!.Equals("@code", StringComparison.OrdinalIgnoreCase))
                {
                    code = reader.GetString();
                }
                else if (!reader.TrySkip())
                {
                    // the texts go beyond the start of the file
                    break;
                }

                if (language != null && code != null)
                {
                    return (language, code);
                }
            }
        }
        catch (JsonException)
        {
            // read the whole file
        }

        var resource = ReadLanguageFile(fileName);

        return (resource.Resources.Language, resource.Resources.Code);
    }

    /// <summary>
    /// The language and the code of a language file.
    /// </summary>
    /// <param name="LastWriteTimeUtc">The time the file was written.</param>
    /// <param name="Length">The length of the file.</param>
    /// <param name="Language">The language (e.g. English).</param>
    /// <param name="Code">The code (e.g. en).</param>
    private sealed record LanguageFileHeader(DateTime LastWriteTimeUtc, long Length, string Language, string Code);

    /// <summary>
    /// The language files of <see cref="LanguageFiles"/>.
    /// </summary>
    /// <param name="Signature">The paths, times and lengths of the files.</param>
    /// <param name="Files">The language files.</param>
    private sealed record LanguageFilesCache(string Signature, List<Culture> Files);
}
