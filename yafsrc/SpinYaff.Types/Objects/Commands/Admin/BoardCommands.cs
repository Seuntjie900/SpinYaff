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
/// Saves a board, or creates a new one.
/// </summary>
/// <param name="Id">The board, null for a new board.</param>
/// <param name="Name">The name.</param>
/// <param name="Description">The description (optional).</param>
/// <param name="Culture">The culture.</param>
/// <param name="CreateAdminUser">A new board gets a new admin user (otherwise the actor is the admin).</param>
/// <param name="UserName">The name of the new admin user.</param>
/// <param name="UserEmail">The email of the new admin user.</param>
/// <param name="Password">The password of the new admin user.</param>
/// <param name="ConfirmPassword">The repeated password.</param>
public record SaveBoardCommand(
    int? Id,
    string Name,
    string Description,
    string Culture,
    bool CreateAdminUser,
    string UserName,
    string UserEmail,
    string Password,
    string ConfirmPassword);

/// <summary>
/// The boards with their statistics and cultures.
/// </summary>
/// <param name="Boards">The boards.</param>
/// <param name="Stats">The statistics of each board.</param>
/// <param name="Cultures">The native names of the cultures of the boards with a culture.</param>
public record BoardList(List<Board> Boards, Dictionary<int, BoardStat> Stats, Dictionary<int, string> Cultures);
