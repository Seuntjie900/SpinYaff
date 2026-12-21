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


namespace SpinYaff.Types.Interfaces.Services;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Objects;

/// <summary>
/// The experts of the forums (upstream YAF.NET d5bdb7e518): the members whose replies were accepted most often as the
/// answer and whose posts got the most reactions of other members in a forum in the last 12 months.
/// </summary>
public interface IForumExpertsService
{
    /// <summary>
    /// Gets the experts of a forum, the best first (cached for an hour).
    /// </summary>
    /// <param name="forumId">The forum.</param>
    /// <returns>The experts.</returns>
    IReadOnlyList<ForumExpertise> GetExperts(int forumId);

    /// <summary>
    /// Gets whether a member is one of the experts of a forum.
    /// </summary>
    /// <param name="forumId">The forum.</param>
    /// <param name="userId">The member.</param>
    /// <returns>The expertise of the member, or <see langword="null"/> when the member isn't an expert of the forum.</returns>
    ForumExpertise GetExpert(int forumId, int userId);

    /// <summary>
    /// Gets the experts of a forum with their members (the experts whose members exist), the best first.
    /// </summary>
    /// <param name="forumId">The forum.</param>
    /// <returns>The experts.</returns>
    IReadOnlyList<ForumExpert> GetExpertMembers(int forumId);

    /// <summary>
    /// Gets the forums a member is known for: the forums the reader can read where the member has accepted answers and
    /// reactions (at least the score of an expert), the best first.
    /// </summary>
    /// <param name="reader">The reader.</param>
    /// <param name="userId">The member.</param>
    /// <returns>The forums.</returns>
    Task<IReadOnlyList<ForumKnownFor>> GetKnownForAsync(IForumActor reader, int userId);

    /// <summary>
    /// Forgets the cached experts (an answer was accepted or removed).
    /// </summary>
    void Reset();

    /// <summary>
    /// Computes the accepted answers and reactions of the members in the forums.
    /// </summary>
    /// <param name="now">The time the 12 months end.</param>
    /// <returns>The expertise of each member in each forum.</returns>
    IReadOnlyList<ForumExpertise> Compute(DateTime now);
}
