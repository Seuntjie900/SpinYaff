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
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

using static SpinYaff.Core.Model.CheckEmailRepositoryExtensions;

/// <summary>
/// The implementation of <see cref="ICheckEmailStore"/> over the generic operations of the repository (the bodies of the former repository extensions).
/// </summary>
internal class CheckEmailStore : ICheckEmailStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<CheckEmail> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="CheckEmailStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public CheckEmailStore(IRepository<CheckEmail> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public Task SaveAsync(int userId, string key, string email)
    {
        return repository.InsertAsync(
            new CheckEmail
            {
                UserID = userId, Email = email.ToLower(), Created = DateTime.UtcNow, Hash = HashKey(key)
            });
    }

    /// <inheritdoc />
    public async Task<CheckEmail> UpdateAsync(string key)
    {
        if (key.IsNotSet())
        {
            return null;
        }

        var hash = HashKey(key);

        // links sent before the update contain the stored key itself
        var mail = await repository.GetSingleAsync(c => c.Hash == hash || c.Hash == key);

        return mail;
    }
}
