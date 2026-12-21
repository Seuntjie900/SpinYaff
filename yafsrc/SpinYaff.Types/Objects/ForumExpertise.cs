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


namespace SpinYaff.Types.Objects;

/// <summary>
/// What a member did in a forum in the last 12 months (upstream YAF.NET d5bdb7e518): the replies of the member that were
/// accepted as the answer of a topic of another member, and the reactions of other members to the posts of the member.
/// </summary>
/// <param name="UserID">The member.</param>
/// <param name="ForumID">The forum.</param>
/// <param name="Answers">The accepted answers.</param>
/// <param name="Reactions">The reactions of other members.</param>
public record ForumExpertise(int UserID, int ForumID, int Answers, int Reactions)
{
    /// <summary>
    /// The reactions an accepted answer counts as.
    /// </summary>
    public const int AnswerWeight = 5;

    /// <summary>
    /// The score an expert has at least.
    /// </summary>
    public const int MinScore = 10;

    /// <summary>
    /// The experts of a forum at most.
    /// </summary>
    public const int MaxExperts = 5;

    /// <summary>
    /// The days the answers and reactions count.
    /// </summary>
    public const int Days = 365;

    /// <summary>
    /// Gets the score: the accepted answers (each counts as <see cref="AnswerWeight"/> reactions) and the reactions.
    /// </summary>
    public int Score => this.Answers * AnswerWeight + this.Reactions;
}
