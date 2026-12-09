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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace SpinYaff.Pages.Account;

using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;

/// <summary>
/// The login model.
/// </summary>
[AllowAnonymous]
public class LogoutModel : AccountPage
{
    /// <summary>
    /// The logger.
    /// </summary>
    private readonly ILogger<LogoutModel> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="LogoutModel"/> class.
    /// </summary>
    /// <param name="logger">
    /// The logger.
    /// </param>
    public LogoutModel(ILogger<LogoutModel> logger)
        : base("LOGOUT", ForumPages.Account_Logout)
    {
        this.logger = logger;
    }

    /// <summary>
    /// A GET does not log out (any other site could log the user out with a link or an image).
    /// </summary>
    /// <returns>
    /// The <see cref="IActionResult"/>.
    /// </returns>
    public IActionResult OnGet()
    {
        return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
    }

    /// <summary>
    /// Logs out the user (the form of the logout dialog, with the antiforgery token).
    /// </summary>
    /// <returns>
    /// The <see cref="Task"/>.
    /// </returns>
    public async Task<IActionResult> OnPostAsync()
    {
        await this.Get<IAccountService>().SignOutAsync(this.Get<ICurrentForumUser>());

        this.logger.LogInformation("User logged out.");

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
    }
}