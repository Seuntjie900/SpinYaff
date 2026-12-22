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
using System.IO;

using Microsoft.Extensions.Logging;

using SpinYaff.Types.Objects.Language;

/// <summary>
/// YAF Localizer
/// </summary>
internal class Localizer
{
    /// <summary>
    ///   The current page.
    /// </summary>
    private string currentPage = string.Empty;

    /// <summary>
    ///   The file name.
    /// </summary>
    private string fileName;

    /// <summary>
    /// The localization resources.
    /// </summary>
    private LanguageResource localizationLanguageResources;

    /// <summary>
    /// The texts by page and tag, see <see cref="BuildIndex"/>.
    /// </summary>
    private TextIndex textIndex;

    /// <summary>
    /// Initializes a new instance of the <see cref="Localizer"/> class.
    /// </summary>
    /// <param name="fileName">
    /// The file name.
    /// </param>
    /// <param name="initCulture"></param>
    public Localizer(string fileName, bool initCulture)
    {
        this.fileName = fileName.Replace(".xml", ".json");
        this.LoadFile();

        if (initCulture)
        {
            this.InitCulture();
        }
    }

    /// <summary>
    ///   Gets LanguageCode.
    /// </summary>
    public CultureInfo CurrentCulture { get; private set; }

    /// <summary>
    /// The get nodes using query.
    /// </summary>
    /// <param name="predicate">
    /// The predicate.
    /// </param>
    /// <returns>
    /// The Nodes.
    /// </returns>
    public IEnumerable<Resource> GetNodesUsingQuery(
        Func<Resource, bool> predicate)
    {
        return this.GetNodesUsingQuery(this.currentPage, predicate);
    }

    /// <summary>
    /// Gets the texts of a page that match the predicate, of all pages if the page doesn't exist. Unlike
    /// <see cref="SetPage"/> it doesn't change the current page: the localizer is shared by all requests.
    /// </summary>
    /// <param name="page">
    /// The page.
    /// </param>
    /// <param name="predicate">
    /// The predicate.
    /// </param>
    /// <returns>
    /// The matching texts.
    /// </returns>
    public IEnumerable<Resource> GetNodesUsingQuery(string page, Func<Resource, bool> predicate)
    {
        var pageName = NormalizePage(page);

        var pagePointer =
            this.localizationLanguageResources.Resources.Page.Find(
                p => p.Name.ToUpperInvariant().Equals(pageName, StringComparison.Ordinal));

        return pagePointer != null
                   ? pagePointer.Resource.Where(predicate)
                   : this.localizationLanguageResources.Resources.Page.SelectMany(p => p.Resource).Where(predicate);
    }

    /// <summary>
    /// Gets the text.
    /// </summary>
    /// <param name="tag">The tag.</param>
    /// <param name="localizedText">The localized text.</param>
    public void GetText(string tag, out string localizedText)
    {
        localizedText = this.FindText(this.currentPage, tag);
    }

    /// <summary>
    /// Gets a text of the page (or of any page if the page doesn't have it). Unlike <see cref="SetPage"/> it doesn't
    /// change the current page: the localizer is shared by all requests.
    /// </summary>
    /// <param name="page">The page (empty for <c>DEFAULT</c>).</param>
    /// <param name="tag">The tag of the text (case insensitive).</param>
    /// <returns>
    /// The get text.
    /// </returns>
    public string GetText(string page, string tag)
    {
        return this.FindText(NormalizePage(page), tag);
    }

    /// <summary>
    /// The page name as the index uses it.
    /// </summary>
    /// <param name="page">The page (empty for <c>DEFAULT</c>).</param>
    /// <returns>The page name in upper case.</returns>
    private static string NormalizePage(string page)
    {
        return page.IsNotSet() ? "DEFAULT" : page.ToUpperInvariant();
    }

    /// <summary>
    /// Finds a text in the index: of the page, or of the first page that has it if the page doesn't have it.
    /// </summary>
    /// <param name="pageName">The page name in upper case.</param>
    /// <param name="tag">The tag of the text (case insensitive).</param>
    /// <returns>
    /// The text, or <see langword="null"/> if it is missing or empty.
    /// </returns>
    private string FindText(string pageName, string tag)
    {
        tag = tag.ToUpperInvariant();

        var index = this.textIndex;

        if (!(index.Pages.TryGetValue(pageName, out var tags) && tags.TryGetValue(tag, out var text)))
        {
            index.AnyPage.TryGetValue(tag, out text);
        }

        return text.IsSet() ? text : null;
    }

    /// <summary>
    /// The load file.
    /// </summary>
    /// <param name="file">
    /// The file name.
    /// </param>
    public void LoadFile(string file)
    {
        this.fileName = file;
        this.LoadFile();
    }

    /// <summary>
    /// The set page.
    /// </summary>
    /// <param name="page">
    /// The page.
    /// </param>
    public void SetPage(string page)
    {
        if (this.currentPage == page)
        {
            return;
        }

        if (page.IsNotSet())
        {
            page = "DEFAULT";
        }

        this.currentPage = page.ToUpper();
    }

    /// <summary>
    /// Initializes the culture.
    /// </summary>
    private void InitCulture()
    {
        var langCode = this.CurrentCulture.TwoLetterISOLanguageName;

        try
        {
            if (langCode.Equals(BoardContext.Current.BoardSettings.Culture[..2]))
            {
                this.CurrentCulture = new CultureInfo(BoardContext.Current.BoardSettings.Culture);
            }
        }
        catch (Exception)
        {
            this.CurrentCulture = new CultureInfo(BoardContext.Current.BoardSettings.Culture);
        }

        if (BoardContext.Current.Get<IHttpContextAccessor>().HttpContext is null)
        {
            return;
        }

        var cultureUser =  BoardContext.Current.PageUser.Culture;

        // a culture without language code (saved by older versions without check) is ignored
        if (!cultureUser.IsSet() || cultureUser.Trim().Length < 2)
        {
            return;
        }

        if (!cultureUser.Trim()[..2].Equals(langCode))
        {
            return;
        }

        try
        {
            this.CurrentCulture =
                new CultureInfo(
                    cultureUser.Trim().Length > 5 ? cultureUser.Trim()[..2] : cultureUser.Trim());
        }
        catch (Exception)
        {
            this.CurrentCulture = new CultureInfo(BoardContext.Current.BoardSettings.Culture);
        }
    }

    /// <summary>
    /// The load file.
    /// </summary>
    private void LoadFile()
    {
        if (this.fileName == string.Empty || !File.Exists(this.fileName))
        {
            throw new ArgumentException($"Invalid language file {this.fileName}");
        }

        // the file and its index are built once (not for every request), a changed file (e.g. by the language editor)
        // again; the texts and the index are only read (upstream YAF.NET 1d9d795e3d)
        // the pages of the extensions (ILanguageResourceSource) are added, the sources are a part of the key
        var sources = BoardContext.Current.Get<IEnumerable<ILanguageResourceSource>>()?.ToList() ?? [];
        var languageFile = Path.GetFileName(this.fileName);

        var file = BoardContext.Current.Get<IDataCache>().GetOrSet(
            $"LanguageFile.{this.fileName}.{File.GetLastWriteTimeUtc(this.fileName).Ticks}{LanguageResourceMerger.GetCacheKey(sources, languageFile)}",
            () =>
            {
                var resources = LanguageResourceMerger.Merge(
                    BoardContext.Current.Get<ILocalization>().LoadLanguageFile(this.fileName),
                    languageFile,
                    sources,
                    warning => BoardContext.Current.Get<ILogger<Localizer>>().LogWarning("{Warning}", warning));

                return new LanguageFile(resources, BuildIndex(resources));
            },
            TimeSpan.FromHours(1));

        this.localizationLanguageResources = file.Resources;
        this.textIndex = file.Index;

        var userLanguageCode = this.localizationLanguageResources.Resources.Code.IsSet()
                                   ? this.localizationLanguageResources.Resources.Code.Trim()
                                   : "en-US";

        if (userLanguageCode.Length > 5)
        {
            userLanguageCode = this.localizationLanguageResources.Resources.Code.Trim()[..2];
        }

        this.CurrentCulture = new CultureInfo(userLanguageCode);
    }

    /// <summary>
    /// Builds the index of the texts: the first page of a name and the first text of a tag count, like a search
    /// through the lists.
    /// </summary>
    /// <param name="resources">The texts of the language file.</param>
    /// <returns>The index.</returns>
    private static TextIndex BuildIndex(LanguageResource resources)
    {
        var pages = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        var anyPage = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var page in resources.Resources.Page ?? [])
        {
            Dictionary<string, string> tags = null;

            if (page.Name != null && !pages.ContainsKey(page.Name.ToUpperInvariant()))
            {
                tags = new Dictionary<string, string>(StringComparer.Ordinal);
                pages[page.Name.ToUpperInvariant()] = tags;
            }

            foreach (var resource in page.Resource ?? [])
            {
                if (resource.Tag == null)
                {
                    continue;
                }

                tags?.TryAdd(resource.Tag, resource.Text);
                anyPage.TryAdd(resource.Tag, resource.Text);
            }
        }

        return new TextIndex(pages, anyPage);
    }

    /// <summary>
    /// A language file and the index of its texts, cached for all requests.
    /// </summary>
    /// <param name="Resources">The texts of the language file.</param>
    /// <param name="Index">The index of the texts.</param>
    private sealed record LanguageFile(LanguageResource Resources, TextIndex Index);

    /// <summary>
    /// The texts of a language file by page and tag.
    /// </summary>
    /// <param name="Pages">The texts of each page by tag.</param>
    /// <param name="AnyPage">The first text of each tag of all pages.</param>
    private sealed record TextIndex(
        Dictionary<string, Dictionary<string, string>> Pages,
        Dictionary<string, string> AnyPage);
}