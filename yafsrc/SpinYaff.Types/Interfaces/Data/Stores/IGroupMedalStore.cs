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
/// The data operations of <see cref="GroupMedal"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IGroupMedalStore
{
    /// <summary>
    /// Lists all Groups assigned to the medal
    /// </summary>
    /// <param name="groupId">
    /// The group Id.
    /// </param>
    /// <param name="medalId">
    /// The medal Id.
    /// </param>
    List<Tuple<Medal, GroupMedal, Group>> List(int? groupId, int medalId);

    /// <summary>
    /// Update existing group-medal allocation.
    /// </summary>
    /// <param name="groupId">
    /// The group ID.
    /// </param>
    /// <param name="medalId">
    /// ID of medal.
    /// </param>
    /// <param name="message">
    /// Medal message, to override medal's default one. Can be null.
    /// </param>
    /// <param name="hide">
    /// Hide medal in user box.
    /// </param>
    /// <param name="sortOrder">
    /// Sort order in user box. Overrides medal's default sort order.
    /// </param>
    void Save(int groupId, int medalId, string message, bool hide, byte sortOrder);

    /// <summary>
    /// Saves new group-medal allocation.
    /// </summary>
    /// <param name="groupId">
    /// The group ID.
    /// </param>
    /// <param name="medalId">
    /// ID of medal.
    /// </param>
    /// <param name="message">
    /// Medal message, to override medal's default one. Can be null.
    /// </param>
    /// <param name="hide">
    /// Hide medal in user box.
    /// </param>
    /// <param name="sortOrder">
    /// Sort order in user box. Overrides medal's default sort order.
    /// </param>
    void SaveNew(int groupId, int medalId, string message, bool hide, byte sortOrder);
}
