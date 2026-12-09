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
/// The data operations of <see cref="Registry"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IRegistryStore
{
    /// <summary>
    /// Update Max User Stats
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    void UpdateMaxStats(int boardId);

    /// <summary>
    /// Increment the Denied User Registration Count.
    /// </summary>
    void IncrementDeniedRegistrations();

    /// <summary>
    /// Increment the Banned users count.
    /// </summary>
    void IncrementBannedUsers();

    /// <summary>
    /// Increment the reported spammers count.
    /// </summary>
    void IncrementReportedSpammers();

    /// <summary>
    /// The list.
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    List<Registry> List(int? boardId = null);

    /// <summary>
    /// Saves the specified repository.
    /// </summary>
    /// <param name="settingName">Name of the setting.</param>
    /// <param name="settingValue">The setting value.</param>
    /// <param name="boardId">The board identifier.</param>
    void Save(string settingName, object settingValue, int? boardId = null);

    /// <summary>
    /// Gets the Current YAF DB Version
    /// </summary>
    /// <returns>
    /// Returns the Current YAF DB Version
    /// </returns>
    int GetDbVersion();

    /// <summary>
    /// The validate version.
    /// </summary>
    /// <param name="appVersion">
    ///     The app version.
    /// </param>
    DbVersionType ValidateVersion(int appVersion);

    /// <summary>
    /// Gets the current YAF DB version.
    /// </summary>
    /// <returns>Returns the YAF DB Version</returns>
    int GetCurrentVersion();

    /// <summary>
    /// Delete old registry Settings
    /// </summary>
    void DeleteLegacy();
}
