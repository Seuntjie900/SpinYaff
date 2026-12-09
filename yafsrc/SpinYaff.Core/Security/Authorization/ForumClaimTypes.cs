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

namespace SpinYaff.Core.Security.Authorization;

/// <summary>
/// The claims the forum adds to the user of a request (<see cref="ForumClaimsTransformation"/>). The groups of the
/// forum are role claims (<see cref="System.Security.Claims.ClaimTypes.Role"/>), so <c>User.IsInRole("Moderators")</c>
/// and <c>[Authorize(Roles = "Moderators")]</c> work with them.
/// </summary>
public static class ForumClaimTypes
{
    /// <summary>
    /// The id of the user of the forum.
    /// </summary>
    public const string UserId = "yaf:userId";

    /// <summary>
    /// The id of the board of the user.
    /// </summary>
    public const string BoardId = "yaf:boardId";

    /// <summary>
    /// The authentication type of the identity with the claims of the forum.
    /// </summary>
    public const string AuthenticationType = "YAF";
}
