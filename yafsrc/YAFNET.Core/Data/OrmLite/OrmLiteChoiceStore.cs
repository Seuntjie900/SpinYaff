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

namespace YAF.Core.Data.OrmLite;

using System.Threading.Tasks;

using YAF.Core.Model;
using YAF.Types.Interfaces.Data.Stores;
using YAF.Types.Models;

/// <summary>
/// The OrmLite implementation of <see cref="IChoiceStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteChoiceStore : IChoiceStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<Choice> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteChoiceStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteChoiceStore(IRepository<Choice> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public int AddChoice(int pollId, string choice, string objectPath)
    {
        var entity = new Choice { PollID = pollId, ChoiceName = choice, Votes = 0, ObjectPath = objectPath };

        var newId = repository.Insert(entity);

        return newId;
    }

    /// <inheritdoc />
    public void UpdateChoice(int choiceId, string choice, string objectPath)
    {
        repository.UpdateOnly(
            () => new Choice { ChoiceName = choice, ObjectPath = objectPath },
            c => c.ID == choiceId);
    }

    /// <inheritdoc />
    public Task VoteAsync(int choiceId)
    {
        return repository.UpdateAddAsync(() => new Choice { Votes = 1 }, a => a.ID == choiceId);
    }
}
