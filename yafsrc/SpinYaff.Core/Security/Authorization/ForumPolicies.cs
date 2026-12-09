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
/// The names of the authorization policies of the forum (<see cref="ForumAuthorizationServiceCollectionExtensions.AddForumAuthorization"/>),
/// e.g. <c>[Authorize(Policy = ForumPolicies.Moderator)]</c> or the <see cref="PageSecurity.Policy"/> of a page.
/// </summary>
public static class ForumPolicies
{
    /// <summary>
    /// A registered user (not a guest).
    /// </summary>
    public const string Registered = "Forum.Registered";

    /// <summary>
    /// An admin of the board.
    /// </summary>
    public const string Admin = "Forum.Admin";

    /// <summary>
    /// A host admin.
    /// </summary>
    public const string HostAdmin = "Forum.HostAdmin";

    /// <summary>
    /// A moderator: of the forum given as the resource (the id of a forum, a topic or a message), of any forum
    /// without a resource. An admin is a moderator.
    /// </summary>
    public const string Moderator = "Forum.Moderator";
}
