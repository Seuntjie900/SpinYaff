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

using SpinYaff.Types.Flags;
using SpinYaff.Types.Models;

/// <summary>
/// Saves an access mask of the board.
/// </summary>
/// <param name="Id">The access mask, null for a new one.</param>
/// <param name="Name">The name.</param>
/// <param name="Flags">The access flags.</param>
/// <param name="SortOrder">The sort order.</param>
public record SaveAccessMaskCommand(int? Id, string Name, AccessFlags Flags, short SortOrder);

/// <summary>
/// The access masks of the board with the number of roles and users that use them (a used mask can't be deleted).
/// </summary>
/// <param name="Masks">The access masks.</param>
/// <param name="Usage">The number of roles (forum access) and users (user forum access) per mask.</param>
public record AccessMaskList(IList<AccessMask> Masks, Dictionary<int, (int Roles, int Users)> Usage);

/// <summary>
/// The admins of the board (without host admins) with the number of admin pages granted to them.
/// </summary>
/// <param name="Admins">The admins.</param>
/// <param name="GrantedPages">The number of granted pages per admin.</param>
/// <param name="PageCount">The number of pages that can be granted.</param>
public record AdminPageAccessOverview(List<User> Admins, Dictionary<int, int> GrantedPages, int PageCount);
