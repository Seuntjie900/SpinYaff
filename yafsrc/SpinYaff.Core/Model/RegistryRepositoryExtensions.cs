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

namespace SpinYaff.Core.Model;

using System;
using System.Collections.Generic;

using SpinYaff.Core.Data;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
///     The Registry repository extensions.
/// </summary>
public static class RegistryRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<Registry> repository)
    {
        /// <summary>
        /// Update Max User Stats
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        public void UpdateMaxStats(int boardId)
        {
            repository.Stores.Get<IRegistryStore>().UpdateMaxStats(boardId);
        }

        /// <summary>
        /// Increment the Denied User Registration Count.
        /// </summary>
        public void IncrementDeniedRegistrations()
        {
            repository.Stores.Get<IRegistryStore>().IncrementDeniedRegistrations();
        }

        /// <summary>
        /// Increment the Banned users count.
        /// </summary>
        public void IncrementBannedUsers()
        {
            repository.Stores.Get<IRegistryStore>().IncrementBannedUsers();
        }

        /// <summary>
        /// Increment the reported spammers count.
        /// </summary>
        public void IncrementReportedSpammers()
        {
            repository.Stores.Get<IRegistryStore>().IncrementReportedSpammers();
        }

        /// <summary>
        /// The list.
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        public List<Registry> List(int? boardId = null)
        {
            return repository.Stores.Get<IRegistryStore>().List(boardId);
        }

        /// <summary>
        /// Saves the specified repository.
        /// </summary>
        /// <param name="settingName">Name of the setting.</param>
        /// <param name="settingValue">The setting value.</param>
        /// <param name="boardId">The board identifier.</param>
        public void Save(string settingName, object settingValue, int? boardId = null)
        {
            repository.Stores.Get<IRegistryStore>().Save(settingName, settingValue, boardId);
        }

        /// <summary>
        /// Gets the Current YAF DB Version
        /// </summary>
        /// <returns>
        /// Returns the Current YAF DB Version
        /// </returns>
        public int GetDbVersion()
        {
            return repository.Stores.Get<IRegistryStore>().GetDbVersion();
        }

        /// <summary>
        /// The validate version.
        /// </summary>
        /// <param name="appVersion">
        ///     The app version.
        /// </param>
        public DbVersionType ValidateVersion(int appVersion)
        {
            return repository.Stores.Get<IRegistryStore>().ValidateVersion(appVersion);
        }

        /// <summary>
        /// Gets the current YAF DB version.
        /// </summary>
        /// <returns>Returns the YAF DB Version</returns>
        public int GetCurrentVersion()
        {
            return repository.Stores.Get<IRegistryStore>().GetCurrentVersion();
        }

        /// <summary>
        /// Delete old registry Settings
        /// </summary>
        public void DeleteLegacy()
        {
            repository.Stores.Get<IRegistryStore>().DeleteLegacy();
        }
    }
}