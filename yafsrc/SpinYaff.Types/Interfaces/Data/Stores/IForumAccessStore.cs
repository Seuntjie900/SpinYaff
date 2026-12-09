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
/// The data operations of <see cref="ForumAccess"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IForumAccessStore
{
    /// <summary>
    /// Assign New Role with Initial Access Mask for all forums.
    /// </summary>
    /// <param name="groupId">
    /// The group identifier.
    /// </param>
    /// <param name="accessMaskId">
    /// The access mask identifier.
    /// </param>
    Task InitialAssignGroupAsync(int groupId, int accessMaskId);

    /// <summary>
    /// Lists the by groups.
    /// </summary>
    /// <param name="groupId">
    /// The group identifier.
    /// </param>
    List<(int ForumID, string ForumName, int? ParentID, int AccessMaskID)> ListByGroups(int groupId);

    /// <summary>
    /// Save Updated Forum Access
    /// </summary>
    /// <param name="forumId">The forum identifier.</param>
    /// <param name="groupId">The group identifier.</param>
    /// <param name="accessMaskId">The access mask identifier.</param>
    Task SaveAsync(int forumId, int groupId, int accessMaskId);

    /// <summary>
    /// Creates new Forum Access
    /// </summary>
    /// <param name="forumId">
    /// The forum id.
    /// </param>
    /// <param name="groupId">
    /// The group id.
    /// </param>
    /// <param name="accessMaskId">
    /// The access mask id.
    /// </param>
    void Create(int forumId, int groupId, int accessMaskId);

    /// <summary>
    /// Gets the forum access mask as List
    /// </summary>
    /// <param name="forumId">
    /// The forum id.
    /// </param>
    List<Tuple<ForumAccess, Group>> GetForumAccessList(int forumId);
}
