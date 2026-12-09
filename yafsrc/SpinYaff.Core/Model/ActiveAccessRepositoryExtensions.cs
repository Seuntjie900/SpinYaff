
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

#pragma warning disable S1125

/// <summary>
/// The active access repository extensions.
/// </summary>
public static class ActiveAccessRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<ActiveAccess> repository)
    {
        /// <summary>
        /// Sets the Page Access for the specified user
        /// </summary>
        /// <param name="boardId">
        /// The board identifier.
        /// </param>
        /// <param name="userId">
        /// The user identifier.
        /// </param>
        /// <param name="isGuest">
        /// The is guest.
        /// </param>
        public void InsertPageAccess(int boardId, int userId, bool isGuest)
        {
            repository.Stores.Get<IActiveAccessStore>().InsertPageAccess(boardId, userId, isGuest);
        }

        /// <summary>
        /// Delete all old
        /// </summary>
        /// <param name="activeTime">
        /// The active Time.
        /// </param>
        public void Delete(int activeTime)
        {
            repository.Stores.Get<IActiveAccessStore>().Delete(activeTime);
        }
    }
}