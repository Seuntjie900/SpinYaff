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

namespace SpinYaff.Pages;

using System.Threading.Tasks;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;

/// <summary>
/// Send Email from one user to the user
/// </summary>
public class EmailModel : ForumPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EmailModel"/> class.
    /// </summary>
    public EmailModel()
        : base("IM_EMAIL", ForumPages.Email)
    {
    }

    /// <summary>
    /// Gets or sets the email user (not sent with the form, it is loaded for the page).
    /// </summary>
    public User EmailUser { get; set; }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public EmailInputModel Input { get; set; }

    /// <summary>
    /// The on get.
    /// </summary>
    /// <param name="u">
    /// The u.
    /// </param>
    public async Task<IActionResult> OnGetAsync(int? u)
    {
        if (!u.HasValue)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        // get user data...
        this.EmailUser = await this.GetRecipientAsync(u.Value);

        if (this.EmailUser is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        this.PageBoardContext.PageLinks.AddUser(this.EmailUser.ID, this.EmailUser.DisplayOrUserName());
        this.PageBoardContext.PageLinks.AddLink(this.GetText("TITLE"), string.Empty);

        return this.Page();
    }

    /// <summary>
    /// Send the Email
    /// </summary>
    /// <param name="u">
    /// The u.
    /// </param>
    public async Task<IActionResult> OnPostAsync(int u)
    {
        // the same checks as for the page, the user id is sent by the client
        this.EmailUser = await this.GetRecipientAsync(u);

        if (this.EmailUser is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        var result = await this.Get<IUserMailService>().SendToUserAsync(
            this.Get<ICurrentForumUser>(),
            u,
            this.Input?.Subject,
            this.Input?.Body);

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        // the email was sent without a message
        this.PageBoardContext.SessionNotify(
            this.GetTextFormatted("SENT", this.HtmlEncode(this.EmailUser.DisplayOrUserName())),
            MessageTypes.success);

        // redirect to profile page...
        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.UserProfile,
            new { u, name = this.Get<IUserDisplayName>().GetNameById(u) });
    }

    /// <summary>
    /// Checks if the current user can send an email to the user
    /// (admins and users in the friend list of the user are excluded from the email blocking,
    /// a user who is ignored by the user can't send emails, like private messages).
    /// </summary>
    /// <param name="user">The user.</param>
    /// <returns>Returns if an email can be sent.</returns>
    private async Task<User> GetRecipientAsync(int userId)
    {
        // only signed in users with an account can send emails
        return this.AspNetUser is null
                   ? null
                   : await this.Get<IUserMailService>().GetRecipientAsync(this.Get<ICurrentForumUser>(), userId);
    }
}