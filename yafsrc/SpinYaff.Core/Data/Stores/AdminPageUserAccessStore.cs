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
/// The implementation of <see cref="IAdminPageUserAccessStore"/> over the generic operations of the repository (the bodies of the former repository extensions).
/// </summary>
internal class AdminPageUserAccessStore : IAdminPageUserAccessStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<AdminPageUserAccess> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="AdminPageUserAccessStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public AdminPageUserAccessStore(IRepository<AdminPageUserAccess> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public IEnumerable<AdminPageUserAccess> List(int userId)
    {
        return repository.Get(a => a.UserID == userId).Select(
            a => new AdminPageUserAccess { PageName = a.PageName, UserID = a.UserID, ReadAccess = true });
    }

    /// <inheritdoc />
    public List<AdminPageUserAccess> ListGranted(int userId)
    {
        var pages = repository.List(userId).ToList();

        pages.AddRange(
            BoardContext.Current.GetRepository<GroupPageAccess>().ListForUser(userId)
                .Where(page => !pages.Exists(p => p.PageName == page))
                .Select(page => new AdminPageUserAccess { PageName = page, UserID = userId, ReadAccess = true }));

        return pages;
    }

    /// <inheritdoc />
    public bool HasAccess(int userId, string pageName)
    {
        var access = repository.GetSingle(a => a.UserID == userId && a.PageName == pageName);

        // the page is granted to the admin or to one of the groups of the admin
        return access != null || BoardContext.Current.GetRepository<GroupPageAccess>().HasAccess(userId, pageName);
    }

    /// <inheritdoc />
    public void Save(int userId, string pageName)
    {
        if (!repository.Exists(a => a.UserID == userId && a.PageName == pageName))
        {
            repository.Insert(new AdminPageUserAccess { UserID = userId, PageName = pageName });
        }
    }

    /// <inheritdoc />
    public void Delete(int userId, string pageName)
    {
        repository.Delete(u => u.UserID == userId && u.PageName == pageName);
    }
}
