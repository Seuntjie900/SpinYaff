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
/// The base class of the page security rules of the forum.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
internal abstract class PageSecurityRule(IServiceLocator serviceLocator) : IPageSecurityRule, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public abstract int Order { get; }

    /// <inheritdoc />
    public abstract Task<IActionResult> EvaluateAsync(PageSecurityContext context);

    /// <summary>
    /// The result of a denied access: a guest is sent to the login, anyone else to the access denied page.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>The result.</returns>
    protected IActionResult Deny(PageSecurityContext context)
    {
        return context.Board.IsGuest
                   ? this.Get<IPermissions>().HandleRequest(ViewPermissions.RegisteredUsers) ?? this.Get<ILinkBuilder>().AccessDenied()
                   : this.Get<ILinkBuilder>().AccessDenied();
    }
}
