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

namespace SpinYaff.Core.Data.Stores;

using System.Collections.Generic;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The implementation of <see cref="IGroupPageAccessStore"/> over the generic operations of the repository (the bodies of the former repository extensions).
/// </summary>
internal class GroupPageAccessStore : IGroupPageAccessStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<GroupPageAccess> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="GroupPageAccessStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public GroupPageAccessStore(IRepository<GroupPageAccess> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public List<string> List(int groupId)
    {
        return [.. repository.Get(a => a.GroupID == groupId).Select(a => a.PageName)];
    }

    /// <inheritdoc />
    public List<string> ListForUser(int userId)
    {
        var groupIds = BoardContext.Current.GetRepository<UserGroup>().Get(g => g.UserID == userId)
            .Select(g => g.GroupID).ToList();

        return groupIds.Count == 0
                   ? []
                   : [.. repository.Get(a => groupIds.Contains(a.GroupID)).Select(a => a.PageName).Distinct()];
    }

    /// <inheritdoc />
    public bool HasAccess(int userId, string pageName)
    {
        var groupIds = BoardContext.Current.GetRepository<UserGroup>().Get(g => g.UserID == userId)
            .Select(g => g.GroupID).ToList();

        return groupIds.Count > 0 && repository.Exists(a => groupIds.Contains(a.GroupID) && a.PageName == pageName);
    }

    /// <inheritdoc />
    public void Save(int groupId, string pageName)
    {
        if (!repository.Exists(a => a.GroupID == groupId && a.PageName == pageName))
        {
            repository.Insert(new GroupPageAccess { GroupID = groupId, PageName = pageName });
        }
    }

    /// <inheritdoc />
    public void Delete(int groupId, string pageName)
    {
        repository.Delete(a => a.GroupID == groupId && a.PageName == pageName);
    }
}
