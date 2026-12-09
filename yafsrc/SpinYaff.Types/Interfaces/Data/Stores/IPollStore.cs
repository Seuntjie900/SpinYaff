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
/// The data operations of <see cref="Poll"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IPollStore
{
    /// <summary>
    /// Get the Poll with all Choices
    /// </summary>
    /// <param name="pollId">
    /// The poll id.
    /// </param>
    List<Tuple<Poll, Choice>> GetPollAndChoices(int pollId);

    /// <summary>
    /// Remove Poll
    /// </summary>
    /// <param name="pollId">
    /// The poll Id.
    /// </param>
    void Remove(int pollId);

    /// <summary>
    /// Update an existing Poll
    /// </summary>
    /// <param name="pollId">
    /// The poll id.
    /// </param>
    /// <param name="question">
    /// The question.
    /// </param>
    /// <param name="closes">
    /// The closes.
    /// </param>
    /// <param name="isClosedBounded">
    /// The is closed bounded.
    /// </param>
    /// <param name="allowMultipleChoices">
    /// The allow multiple choices.
    /// </param>
    /// <param name="showVoters">
    /// The show voters.
    /// </param>
    /// <param name="questionPath">
    /// The question path.
    /// </param>
    void Update(int pollId, string question, DateTime? closes, bool isClosedBounded, bool allowMultipleChoices, bool showVoters, string questionPath);

    /// <summary>
    /// Create new Poll
    /// </summary>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <param name="question">
    /// The question.
    /// </param>
    /// <param name="closes">
    /// The closes.
    /// </param>
    /// <param name="isClosedBounded">
    /// The is closed bounded.
    /// </param>
    /// <param name="allowMultipleChoices">
    /// The allow multiple choices.
    /// </param>
    /// <param name="showVoters">
    /// The show voters.
    /// </param>
    /// <param name="questionPath">
    /// The question path.
    /// </param>
    /// <returns>
    /// The <see cref="int"/>.
    /// </returns>
    int Create(int userId, string question, DateTime? closes, bool isClosedBounded, bool allowMultipleChoices, bool showVoters, string questionPath);
}
