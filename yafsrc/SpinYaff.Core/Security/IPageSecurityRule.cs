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

using System.Threading.Tasks;

/// <summary>
/// A security rule of the pages. The rules run in their <see cref="Order"/> before a page (also a custom page) runs;
/// the first result (a redirect to the login, the access denied page...) stops the page. Extensions add rules as
/// services (e.g. "the content section is closed for maintenance").
/// </summary>
/// <remarks>
/// The rules of the forum: 100 host managed accounts, 110 registrations disabled, 150 account pages (skip the rest),
/// 200 require login, 300 suspension, 400 registered users, 500 admin, 510 host admin, 520 moderator, 700 view
/// permission setting, 800 roles, 850 forum right, 900 policy.
/// </remarks>
public interface IPageSecurityRule
{
    /// <summary>
    /// Gets the order of the rule.
    /// </summary>
    int Order { get; }

    /// <summary>
    /// Checks the page.
    /// </summary>
    /// <param name="context">The page, user and request.</param>
    /// <returns>The result that replaces the page, or null to continue.</returns>
    Task<IActionResult> EvaluateAsync(PageSecurityContext context);
}
