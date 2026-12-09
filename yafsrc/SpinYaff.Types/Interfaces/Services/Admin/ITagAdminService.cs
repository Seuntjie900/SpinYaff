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
/// The tags of the board (the Tags admin page).
/// </summary>
/// <remarks>
/// The access to the admin pages is checked by the pages; the methods only work on the items of the board of the
/// actor.
/// </remarks>
public interface ITagAdminService
{
    /// <summary>
    /// Gets a page of the tags of the board with the number of their topics.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="filter">The text the name contains, or null for all tags.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The tags of the page, the number of matching tags and the topics of each listed tag.</returns>
    Task<(PagedItems<Tag> Tags, Dictionary<int, int> UsageCounts)> ListAsync(
        IForumActor admin,
        string filter,
        int pageIndex,
        int pageSize);

    /// <summary>
    /// Deletes a tag of the board (it is removed from the topics).
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="tagId">The tag.</param>
    /// <returns>False for a tag of another board.</returns>
    Task<bool> DeleteAsync(IForumActor admin, int tagId);
}
