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

namespace SpinYaff.Core.Security.PageRules;

using System.Threading.Tasks;

/// <summary>
/// A board that requires a login sends guests to the login, except on the unprotected pages.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
internal class RequireLoginRule(IServiceLocator serviceLocator) : PageSecurityRule(serviceLocator)
{
    /// <inheritdoc />
    public override int Order => 200;

    /// <inheritdoc />
    public override Task<IActionResult> EvaluateAsync(PageSecurityContext context)
    {
        return Task.FromResult(
            context.Settings.RequireLogin && context.Board.IsGuest && context.Security.IsProtected
                ? this.Get<IPermissions>().HandleRequest(ViewPermissions.RegisteredUsers)
                : null);
    }
}
