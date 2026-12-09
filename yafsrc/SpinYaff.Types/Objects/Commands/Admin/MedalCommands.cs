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
/// Saves a medal of the board.
/// </summary>
/// <param name="Id">The medal, 0 for a new medal.</param>
/// <param name="Name">The name.</param>
/// <param name="Description">The description.</param>
/// <param name="Message">The default message of the award.</param>
/// <param name="Category">The category.</param>
/// <param name="Image">The file name of the image.</param>
/// <param name="ShowMessage">The message is shown.</param>
/// <param name="AllowHiding">The users can hide the medal.</param>
/// <param name="Images">The images of the medals folder (the image has to be one of them).</param>
public record SaveMedalCommand(
    int Id,
    string Name,
    string Description,
    string Message,
    string Category,
    string Image,
    bool ShowMessage,
    bool AllowHiding,
    IReadOnlyCollection<string> Images);

/// <summary>
/// The medals of the board (by category, then by name) with the number of users and roles that have them.
/// </summary>
/// <param name="Medals">The medals.</param>
/// <param name="UserCounts">The number of users of each medal.</param>
/// <param name="GroupCounts">The number of roles of each medal.</param>
public record MedalList(List<Medal> Medals, Dictionary<int, int> UserCounts, Dictionary<int, int> GroupCounts);
