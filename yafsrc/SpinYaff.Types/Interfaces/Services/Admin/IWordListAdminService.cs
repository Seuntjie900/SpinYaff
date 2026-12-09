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

namespace SpinYaff.Types.Interfaces.Services;

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The spam words and the replace words of the board (the SpamWords and ReplaceWords admin pages).
/// </summary>
/// <remarks>
/// The access to the admin pages is checked by the pages; the methods only work on the words of the board of the
/// actor.
/// </remarks>
public interface IWordListAdminService
{
    /// <summary>
    /// Gets a page of the spam words of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="search">The text the word contains, or null for all words.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The words of the page and the number of words that match.</returns>
    PagedItems<SpamWords> GetSpamWordsPaged(IForumActor admin, string search, int pageIndex, int pageSize);

    /// <summary>
    /// Gets a spam word of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="id">The spam word.</param>
    /// <returns>The spam word, or null.</returns>
    SpamWords GetSpamWord(IForumActor admin, int id);

    /// <summary>
    /// Exports the spam words of the board as XML.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The file.</returns>
    Task<byte[]> ExportSpamWordsAsync(IForumActor admin);

    /// <summary>
    /// Deletes a spam word of the board (and the cached list).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="id">The spam word.</param>
    /// <returns>A task.</returns>
    Task DeleteSpamWordAsync(IForumActor admin, int id);

    /// <summary>
    /// Gets the replace words of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The replace words.</returns>
    Task<List<ReplaceWords>> GetReplaceWordsAsync(IForumActor admin);

    /// <summary>
    /// Gets a replace word of the board.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="id">The replace word.</param>
    /// <returns>The replace word, or null.</returns>
    ReplaceWords GetReplaceWord(IForumActor admin, int id);

    /// <summary>
    /// Exports the replace words of the board as XML.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <returns>The file.</returns>
    Task<byte[]> ExportReplaceWordsAsync(IForumActor admin);

    /// <summary>
    /// Deletes a replace word of the board (and the cached list).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="id">The replace word.</param>
    /// <returns>A task.</returns>
    Task DeleteReplaceWordAsync(IForumActor admin, int id);

    /// <summary>
    /// Saves a spam word of the board (the edit dialog).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="id">The spam word, null for a new word.</param>
    /// <param name="spamWord">The spam word (a regular expression).</param>
    /// <returns>False when the word exists already.</returns>
    Task<bool> SaveSpamWordAsync(IForumActor admin, int? id, string spamWord);

    /// <summary>
    /// Saves a replace word of the board (the edit and the import dialog).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="id">The replace word, null for a new word.</param>
    /// <param name="badWord">The bad word (a regular expression).</param>
    /// <param name="goodWord">The good word (text, html is removed).</param>
    /// <returns>False when the bad word exists already.</returns>
    Task<bool> SaveReplaceWordAsync(IForumActor admin, int? id, string badWord, string goodWord);
}
