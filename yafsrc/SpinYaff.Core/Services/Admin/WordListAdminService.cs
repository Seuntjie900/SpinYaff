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

namespace SpinYaff.Core.Services.Admin;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;

using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The spam words and the replace words of the board (moved from the SpamWords and ReplaceWords pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class WordListAdminService : IWordListAdminService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WordListAdminService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public WordListAdminService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public PagedItems<SpamWords> GetSpamWordsPaged(IForumActor admin, string search, int pageIndex, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var repository = this.GetRepository<SpamWords>();

        // the search finds the entries that contain the text, the pager counts them
        if (search.IsSet())
        {
            return new PagedItems<SpamWords>(
                repository.GetPaged(x => x.BoardID == admin.BoardId && x.SpamWord.Contains(search), pageIndex, pageSize),
                repository.Count(x => x.BoardID == admin.BoardId && x.SpamWord.Contains(search)).ToType<int>());
        }

        return new PagedItems<SpamWords>(
            repository.GetPaged(x => x.BoardID == admin.BoardId, pageIndex, pageSize),
            repository.Count(x => x.BoardID == admin.BoardId).ToType<int>());
    }

    /// <inheritdoc />
    public SpamWords GetSpamWord(IForumActor admin, int id)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<SpamWords>().GetSingle(x => x.ID == id && x.BoardID == admin.BoardId);
    }

    /// <inheritdoc />
    public async Task<byte[]> ExportSpamWordsAsync(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var spamWordList = await this.GetRepository<SpamWords>().GetByBoardIdAsync(admin.BoardId);

        return Serialize(
            new XElement(
                "YafSpamWordsList",
                from spamWord in spamWordList
                select new XElement("YafSpamWords", new XElement("SpamWord", spamWord.SpamWord))));
    }

    /// <inheritdoc />
    public async Task DeleteSpamWordAsync(IForumActor admin, int id)
    {
        ArgumentNullException.ThrowIfNull(admin);

        await this.GetRepository<SpamWords>().DeleteAsync(x => x.ID == id && x.BoardID == admin.BoardId);

        this.Get<IObjectStore>().Remove(Constants.Cache.SpamWords);
    }

    /// <inheritdoc />
    public Task<List<ReplaceWords>> GetReplaceWordsAsync(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<ReplaceWords>().GetByBoardIdAsync(admin.BoardId);
    }

    /// <inheritdoc />
    public ReplaceWords GetReplaceWord(IForumActor admin, int id)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<ReplaceWords>().GetSingle(x => x.ID == id && x.BoardID == admin.BoardId);
    }

    /// <inheritdoc />
    public async Task<byte[]> ExportReplaceWordsAsync(IForumActor admin)
    {
        var replaceWords = await this.GetReplaceWordsAsync(admin);

        return Serialize(
            new XElement(
                "YafReplaceWordsList",
                from word in replaceWords
                select new XElement(
                    "YafReplaceWords",
                    new XElement("BadWord", word.BadWord),
                    new XElement("GoodWord", word.GoodWord))));
    }

    /// <inheritdoc />
    public async Task DeleteReplaceWordAsync(IForumActor admin, int id)
    {
        ArgumentNullException.ThrowIfNull(admin);

        await this.GetRepository<ReplaceWords>().DeleteAsync(x => x.ID == id && x.BoardID == admin.BoardId);

        this.Get<IObjectStore>().Remove(Constants.Cache.ReplaceWords);
    }

    /// <summary>
    /// Serializes the list as XML.
    /// </summary>
    /// <param name="element">The list.</param>
    /// <returns>The file.</returns>
    private static byte[] Serialize(XElement element)
    {
        var writer = new System.Xml.Serialization.XmlSerializer(element.GetType());

        using var stream = new MemoryStream();

        writer.Serialize(stream, element);

        return stream.ToArray();
    }

    /// <inheritdoc />
    public Task<bool> SaveSpamWordAsync(IForumActor admin, int? id, string spamWord)
    {
        return this.GetRepository<SpamWords>().SaveAsync(id, spamWord);
    }

    /// <inheritdoc />
    public Task<bool> SaveReplaceWordAsync(IForumActor admin, int? id, string badWord, string goodWord)
    {
        // the good word is text (it is encoded in the pages), html is removed
        return this.GetRepository<ReplaceWords>().SaveAsync(id, badWord, HtmlTagHelper.StripHtml(goodWord));
    }
}
