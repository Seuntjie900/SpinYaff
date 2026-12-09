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

namespace SpinYaff.Core.Security;

using System;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Http;

/// <summary>
/// Runs the page security rules for a controller or action (e.g. an API endpoint of a custom page), with the security
/// given here. A denied request gets 401 (a guest) or 403, not the redirects of the pages.
/// </summary>
/// <example>
/// <code>
/// [ForumSecurity(Audience = PageAudience.Registered, RequiredRoles = ["Reviewers"])]
/// public async Task&lt;IActionResult&gt; ApproveAsync(int id) { ... }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class ForumSecurityAttribute : Attribute, IAsyncActionFilter
{
    /// <summary>
    /// Gets or sets who can call the action.
    /// </summary>
    public PageAudience Audience { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a guest is refused when the board requires a login.
    /// </summary>
    public bool IsProtected { get; set; } = true;

    /// <summary>
    /// Gets or sets the groups of the forum, the user must be in one of them.
    /// </summary>
    public string[] RequiredRoles { get; set; }

    /// <summary>
    /// Gets or sets the authorization policy the user must meet.
    /// </summary>
    public string Policy { get; set; }

    /// <summary>
    /// Gets or sets the board setting that says who can call the action (see <see cref="PageSecurity.ViewPermissionSetting"/>).
    /// </summary>
    public string ViewPermissionSetting { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the access to an admin action can be granted to an admin (its key is
    /// <c>Api/&lt;controller&gt;/&lt;action&gt;</c>).
    /// </summary>
    public bool AdminPageAccessGrantable { get; set; }

    /// <inheritdoc />
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var board = BoardContext.Current;

        var security = new PageSecurityContext
                           {
                               Page = this.CreateDescriptor(context), Board = board, Http = context.HttpContext
                           };

        var result = await board.Get<IPageSecurityPipeline>().EvaluateAsync(security);

        if (result is not null)
        {
            context.Result = new StatusCodeResult(
                board.IsGuest ? StatusCodes.Status401Unauthorized : StatusCodes.Status403Forbidden);
            return;
        }

        await next();
    }

    /// <summary>
    /// The descriptor of the action.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>The descriptor.</returns>
    private PageDescriptor CreateDescriptor(ActionExecutingContext context)
    {
        var values = context.ActionDescriptor.RouteValues;

        values.TryGetValue("controller", out var controller);
        values.TryGetValue("action", out var action);

        return new PageDescriptor
                   {
                       Key = new PageKey($"Api/{controller}/{action}"),
                       Kind = PageKind.Custom,
                       Security = new PageSecurity
                                      {
                                          Audience = this.Audience,
                                          IsProtected = this.IsProtected,
                                          RequiredRoles = this.RequiredRoles,
                                          Policy = this.Policy,
                                          ViewPermissionSetting = this.ViewPermissionSetting,
                                          AdminPageAccessGrantable = this.AdminPageAccessGrantable
                                      }
                   };
    }
}
