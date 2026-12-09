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

#pragma warning disable IDE0075
#pragma warning disable S1125

/// <summary>
///     The medal repository extensions.
/// </summary>
public static class MedalRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<Medal> repository)
    {
        /// <summary>
        /// Lists users assigned to the medal
        /// </summary>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        public List<(int MedalID, string Name, string Message, string MedalURL, byte SortOrder, bool Hide, int Flags, DateTime DateAwarded)> ListUserMedals(int userId)
        {
            return repository.Stores.Get<IMedalStore>().ListUserMedals(userId);
        }

        /// <summary>
        /// The save.
        /// </summary>
        /// <param name="medalId">
        /// The medal Id.
        /// </param>
        /// <param name="name">
        /// The name.
        /// </param>
        /// <param name="description">
        /// The description.
        /// </param>
        /// <param name="message">
        /// The message.
        /// </param>
        /// <param name="category">
        /// The category.
        /// </param>
        /// <param name="medalUrl">
        /// The medal url.
        /// </param>
        /// <param name="flags">
        /// The flags.
        /// </param>
        /// <param name="boardId">
        /// The board Id.
        /// </param>
        public void Save(int? medalId, string name, string description, string message, string category, string medalUrl, int flags, int? boardId = null)
        {
            repository.Stores.Get<IMedalStore>().Save(medalId, name, description, message, category, medalUrl, flags, boardId);
        }
    }
}