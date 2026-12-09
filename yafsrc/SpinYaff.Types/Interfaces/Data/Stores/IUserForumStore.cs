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
/// The data operations of <see cref="UserForum"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IUserForumStore
{
    /// <summary>
    /// Deletes the specified user identifier.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <param name="forumId">The forum identifier.</param>
    /// <returns>Returns if deleting was successful or not</returns>
    bool Delete(int userId, int forumId);

    /// <summary>
    /// Gets the User (Moderator) Forum List
    /// </summary>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <param name="forumId">
    /// The forum Id.
    /// </param>
    List<Tuple<User, UserForum, AccessMask>> List(int? userId, int forumId);

    /// <summary>
    /// Save the User Forum
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="forumId">
    /// The forum id.
    /// </param>
    /// <param name="accessMaskId">
    /// The access mask id.
    /// </param>
    void Save(int userId, int forumId, int accessMaskId);
}
