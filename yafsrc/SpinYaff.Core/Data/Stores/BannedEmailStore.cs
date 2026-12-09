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

namespace SpinYaff.Core.Data.Stores;

using System;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The implementation of <see cref="IBannedEmailStore"/> over the generic operations of the repository (the bodies of the former repository extensions).
/// </summary>
internal class BannedEmailStore : IBannedEmailStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<BannedEmail> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="BannedEmailStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public BannedEmailStore(IRepository<BannedEmail> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public bool Save(int? id, string mask, string reason, int? boardId = null)
    {
        // the mask of another entry (also when an entry is changed to it)
        if (repository.Exists(b => b.BoardID == repository.BoardID && b.Mask == mask && b.ID != (id ?? 0)))
        {
            return false;
        }

        if (id.HasValue)
        {
            repository.UpdateOnly(
                () => new BannedEmail { Mask = mask, Reason = reason },
                b => b.ID == id.Value && b.BoardID == repository.BoardID);

            // UpdateOnly raises no event, it is raised like for every other change of the bans (the banned emails are not cached)
            repository.FireUpdated();

            return true;
        }

        repository.Insert(
            new BannedEmail
                {
                    BoardID = boardId ?? repository.BoardID,
                    Mask = mask,
                    Reason = reason,
                    Since = DateTime.UtcNow
                });

        return true;
    }
}
