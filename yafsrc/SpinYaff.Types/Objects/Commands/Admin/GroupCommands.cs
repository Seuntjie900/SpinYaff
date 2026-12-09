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

namespace SpinYaff.Types.Objects.Commands.Admin;

using System.Collections.Generic;

using SpinYaff.Types.Models;

/// <summary>
/// Saves a role (group) of the board.
/// </summary>
/// <param name="Id">The role, null for a new one.</param>
/// <param name="Name">The name (unique in the board).</param>
/// <param name="IsAdmin">The role has admin rights (the last admin role keeps them).</param>
/// <param name="IsModerator">The role is a moderator role.</param>
/// <param name="IsStart">New users get the role.</param>
/// <param name="AllowUpload">The role can upload.</param>
/// <param name="AllowDownload">The role can download.</param>
/// <param name="NewAccessMaskId">The access mask of the forums for a new role.</param>
/// <param name="Style">The style.</param>
/// <param name="Priority">The sort order.</param>
/// <param name="Description">The description.</param>
/// <param name="SignatureChars">The number of characters of the signature.</param>
/// <param name="SignatureBBCodes">The bb codes of the signature.</param>
/// <param name="Albums">The number of albums.</param>
/// <param name="AlbumImages">The number of images per album.</param>
/// <param name="ForumAccessMasks">The access masks of the forums (sent by the client; only forums and masks of the
/// board, only for an existing role that is not the guest role).</param>
public record SaveGroupCommand(
    int? Id,
    string Name,
    bool IsAdmin,
    bool IsModerator,
    bool IsStart,
    bool AllowUpload,
    bool AllowDownload,
    int NewAccessMaskId,
    string Style,
    short Priority,
    string Description,
    int SignatureChars,
    string SignatureBBCodes,
    int Albums,
    int AlbumImages,
    IReadOnlyList<(int ForumId, int AccessMaskId)> ForumAccessMasks);

/// <summary>
/// The roles of the board with the number of members, and the roles of the identity provider without a role of the
/// board.
/// </summary>
/// <param name="Groups">The roles of the board.</param>
/// <param name="MemberCounts">The number of members per role.</param>
/// <param name="UnlinkedRoles">The roles of the provider without a role of the board.</param>
public record GroupList(IList<Group> Groups, Dictionary<int, int> MemberCounts, List<string> UnlinkedRoles);
