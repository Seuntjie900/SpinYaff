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

using System;
using System.Threading.Tasks;

/// <summary>
/// A board setting says who is allowed (a <see cref="ViewPermissions"/> value, e.g.
/// <see cref="BoardSettings.MembersListViewPermissions"/>): everyone, registered users or admins.
/// </summary>
/// <param name="setting">Reads the setting.</param>
public sealed class BoardPermissionSettingRequirement(Func<BoardSettings, int> setting) : IForumRequirement
{
    /// <summary>
    /// Gets the setting.
    /// </summary>
    public Func<BoardSettings, int> Setting { get; } = setting ?? throw new ArgumentNullException(nameof(setting));

    /// <summary>
    /// Checks a view permission for a user: everyone, a registered user, an admin.
    /// </summary>
    /// <param name="permission">The permission.</param>
    /// <param name="isGuest">Whether the user is a guest.</param>
    /// <param name="isAdmin">Whether the user is an admin.</param>
    /// <returns>True if the user is allowed.</returns>
    public static bool IsAllowed(ViewPermissions permission, bool isGuest, bool isAdmin)
    {
        return permission switch
            {
                ViewPermissions.Everyone => true,
                ViewPermissions.RegisteredUsers => !isGuest,
                _ => isAdmin
            };
    }

    /// <inheritdoc />
    public Task<bool> IsMetAsync(ForumRequirementContext context)
    {
        var actor = context.Actor;

        if (actor is null)
        {
            return Task.FromResult(false);
        }

        var permission = (ViewPermissions)this.Setting(context.Get<BoardSettings>());

        return Task.FromResult(IsAllowed(permission, actor.IsGuest, actor.IsAdmin));
    }
}
