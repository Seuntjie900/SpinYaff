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

namespace YAF.Core.Security.PageRules;

using System;
using System.Threading.Tasks;

using YAF.Core.Model;
using YAF.Types.Models;

/// <summary>
/// The user must be in one of the groups of the forum (roles) of the page (<see cref="PageSecurity.RequiredRoles"/>).
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
public class RoleRule(IServiceLocator serviceLocator) : PageSecurityRule(serviceLocator)
{
    /// <inheritdoc />
    public override int Order => 800;

    /// <inheritdoc />
    public override Task<IActionResult> EvaluateAsync(PageSecurityContext context)
    {
        var roles = context.Security.RequiredRoles;

        if (roles is null || roles.Length == 0)
        {
            return Task.FromResult<IActionResult>(null);
        }

        var groups = context.Board.IsGuest ? [] : this.GetRepository<UserGroup>().List(context.Board.PageUserID);

        var inRole = groups.Exists(g => roles.Contains(g.Name, StringComparer.OrdinalIgnoreCase));

        return Task.FromResult(inRole ? null : this.Deny(context));
    }
}
