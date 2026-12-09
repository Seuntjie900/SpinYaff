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
using SpinYaff.Types.Objects;

/// <summary>
/// The data operations of <see cref="Group"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IGroupStore
{
    /// <summary>
    /// The list.
    /// </summary>
    /// <param name="groupId">
    /// The group id.
    /// </param>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    IList<Group> List(int? groupId = null, int? boardId = null);

    /// <summary>
    /// Gets All Roles by User indicating if User is Member or not
    /// </summary>
    /// <param name="boardId">
    /// The board Id.
    /// </param>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    List<GroupMember> Member(int boardId, int userId);

    /// <summary>
    /// Save or Add new Group
    /// </summary>
    /// <param name="groupId">
    /// The group Id.
    /// </param>
    /// <param name="boardId">
    /// The board Id.
    /// </param>
    /// <param name="name">
    /// The name.
    /// </param>
    /// <param name="flags">
    /// The flags.
    /// </param>
    /// <param name="accessMaskId">
    /// The access mask id.
    /// </param>
    /// <param name="style">
    /// The style.
    /// </param>
    /// <param name="sortOrder">
    /// The sort order.
    /// </param>
    /// <param name="description">
    /// The description.
    /// </param>
    /// <param name="signatureChars">
    /// Defines number of allowed characters in user signature.
    /// </param>
    /// <param name="signatureBBCodes">
    /// The signature BBCodes.
    /// </param>
    /// <param name="userAlbums">
    /// Defines allowed number of albums.
    /// </param>
    /// <param name="userAlbumImages">
    /// Defines number of images allowed for an album.
    /// </param>
    /// <returns>
    /// Returns the group Id
    /// </returns>
    Task<int> SaveAsync(int? groupId, int boardId, string name, GroupFlags flags, int accessMaskId, string style, short sortOrder, string description, int signatureChars, string signatureBBCodes, int userAlbums, int userAlbumImages);
}
