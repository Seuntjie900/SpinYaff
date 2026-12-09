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

using System.Threading.Tasks;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// Emails from one user to another (the email page of a user).
/// </summary>
public interface IUserMailService
{
    /// <summary>
    /// Gets the user the actor can send an email to: an approved user of the board who is not the actor and does
    /// not block the actor (admins and friends of the user are not blocked).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="userId">The user.</param>
    /// <returns>The user, null when the actor can not send an email to the user.</returns>
    Task<User> GetRecipientAsync(IForumActor actor, int userId);

    /// <summary>
    /// Sends an email to a user (at most 5 emails of a user per hour).
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="userId">The user.</param>
    /// <param name="subject">The subject.</param>
    /// <param name="body">The text.</param>
    /// <returns>The result (NotFound: the actor can not send an email to the user).</returns>
    Task<ServiceResult> SendToUserAsync(IForumActor actor, int userId, string subject, string body);
}
