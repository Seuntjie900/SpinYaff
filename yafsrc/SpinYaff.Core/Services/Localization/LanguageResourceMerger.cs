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

namespace SpinYaff.Core.Services.Localization;

using System;
using System.Collections.Generic;

using SpinYaff.Types.Objects.Language;

/// <summary>
/// Adds the pages of the language sources of the extensions (<see cref="ILanguageResourceSource"/>) to a language
/// file of the forum. The page names are global: a page of the forum is never replaced (and a page of an earlier
/// source not by a later one), each conflict is a warning; prefix the pages of an extension with its module
/// (<c>CONTENT_SUBMIT</c>). A source without the language gives its English pages.
/// </summary>
public static class LanguageResourceMerger
{
    /// <summary>
    /// The language file the sources fall back to.
    /// </summary>
    public const string FallbackLanguageFile = "english.json";

    /// <summary>
    /// The part of the cache key of a language for the sources (empty without sources): a new extension or a changed
    /// file of an extension loads the language again.
    /// </summary>
    /// <param name="sources">The sources.</param>
    /// <param name="languageFile">The language file.</param>
    /// <returns>The key.</returns>
    public static string GetCacheKey(IReadOnlyCollection<ILanguageResourceSource> sources, string languageFile)
    {
        if (sources is null || sources.Count == 0)
        {
            return string.Empty;
        }

        return string.Concat(
            sources.Select(
                s => $".{s.Name}:{s.GetVersion(languageFile)}:{s.GetVersion(FallbackLanguageFile)}"));
    }

    /// <summary>
    /// Adds the pages of the sources to a language file of the forum.
    /// </summary>
    /// <param name="core">The language file of the forum.</param>
    /// <param name="languageFile">The name of the language file, e.g. <c>german.json</c>.</param>
    /// <param name="sources">The sources of the extensions.</param>
    /// <param name="warn">Gets the warnings (conflicts), may be null.</param>
    /// <returns>A new language resource with the pages of the forum and of the sources (the forum's when there are no sources).</returns>
    public static LanguageResource Merge(
        LanguageResource core,
        string languageFile,
        IReadOnlyCollection<ILanguageResourceSource> sources,
        Action<string> warn = null)
    {
        ArgumentNullException.ThrowIfNull(core);

        if (sources is null || sources.Count == 0)
        {
            return core;
        }

        var corePages = core.Resources?.Page ?? [];

        var pages = new List<Page>(corePages);
        var owners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        corePages.Where(p => p.Name is not null).ForEach(p => owners.TryAdd(p.Name, null));

        foreach (var source in sources)
        {
            var resource = source.Load(languageFile) ?? source.Load(FallbackLanguageFile);

            foreach (var page in resource?.Resources?.Page ?? [])
            {
                if (page?.Name is null)
                {
                    continue;
                }

                if (owners.TryGetValue(page.Name, out var owner))
                {
                    warn?.Invoke(
                        $"The language page '{page.Name}' of '{source.Name}' is not used: it is a page of {(owner is null ? "the forum" : $"'{owner}'")}. Prefix the pages of an extension with its module.");
                    continue;
                }

                owners.Add(page.Name, source.Name);
                pages.Add(page);
            }
        }

        return new LanguageResource
                   {
                       Resources = new Resources
                                       {
                                           Language = core.Resources?.Language,
                                           Code = core.Resources?.Code,
                                           Page = pages
                                       }
                   };
    }

    /// <summary>
    /// The pages of each source (for the language editor): the pages a source adds to the forum.
    /// </summary>
    /// <param name="corePageNames">The pages of the forum.</param>
    /// <param name="languageFile">The language file.</param>
    /// <param name="sources">The sources.</param>
    /// <returns>The source and its pages (with the pages that conflict left out), and whether they are the English fallback.</returns>
    public static List<(string Source, bool Fallback, List<string> Pages)> GetSourcePages(
        IEnumerable<string> corePageNames,
        string languageFile,
        IReadOnlyCollection<ILanguageResourceSource> sources)
    {
        var used = new HashSet<string>(corePageNames ?? [], StringComparer.OrdinalIgnoreCase);
        var result = new List<(string Source, bool Fallback, List<string> Pages)>();

        foreach (var source in sources ?? [])
        {
            var resource = source.Load(languageFile);
            var fallback = resource is null;

            resource ??= source.Load(FallbackLanguageFile);

            var pages = (resource?.Resources?.Page ?? []).Where(p => p?.Name is not null && used.Add(p.Name))
                .Select(p => p.Name).ToList();

            result.Add((source.Name, fallback, pages));
        }

        return result;
    }
}
