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

namespace SpinYaff.Types.Interfaces.Data.Stores;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;

/// <summary>
/// The data operations of <see cref="AdminPageUserAccess"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IAdminPageUserAccessStore
{
    /// <summary>
    /// Lists all Pages
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    IEnumerable<AdminPageUserAccess> List(int userId);

    /// <summary>
    /// The pages granted to the admin or to one of the groups of the admin (e.g. for the admin menu).
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns>The granted pages.</returns>
    List<AdminPageUserAccess> ListGranted(int userId);

    /// <summary>
    /// Checks if the Admin user has Access to the Admin Page (granted to the user or to one of the groups of the user).
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="pageName">
    /// The page name.
    /// </param>
    /// <returns>
    /// The <see cref="bool"/>.
    /// </returns>
    bool HasAccess(int userId, string pageName);

    /// <summary>
    /// The save.
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="pageName">
    /// The page name.
    /// </param>
    void Save(int userId, string pageName);

    /// <summary>
    /// The delete.
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="pageName">
    /// The page name.
    /// </param>
    void Delete(int userId, string pageName);
}
