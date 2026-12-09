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

namespace SpinYaff.Pages.Profile;

using System.Threading.Tasks;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Objects.Commands.Accounts;

/// <summary>
/// User Page To Delete (deactivate) his account
/// </summary>
public class DeleteAccountModel : ProfilePage
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "DeleteAccountModel" /> class.
    /// </summary>
    public DeleteAccountModel()
        : base("DELETE_ACCOUNT", ForumPages.Profile_DeleteAccount)
    {
    }

    /// <summary>
    /// Gets or sets the options.
    /// </summary>
    public string[] Options { get; set; } = ["suspend", "delete"];

    /// <summary>
    /// Gets or sets the option.
    /// </summary>
    [BindProperty]
    public string Option { get; set; } = "suspend";

    /// <summary>
    /// Gets or sets the current password (needed to suspend or delete the account).
    /// </summary>
    [BindProperty]
    public string CurrentPassword { get; set; }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(this.PageBoardContext.PageUser.DisplayOrUserName(),
            this.Get<ILinkBuilder>().GetLink(ForumPages.MyAccount));

        this.PageBoardContext.PageLinks.AddLink(
            string.Format(this.GetText("DELETE_ACCOUNT", "TITLE"), this.PageBoardContext.BoardSettings.Name),
            string.Empty);
    }

    /// <summary>
    /// The on get.
    /// </summary>
    public IActionResult OnGet()
    {
        return this.Page();
    }

    /// <summary>
    /// Host admins can not suspend or delete their own account (all handlers).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        if (this.PageBoardContext.PageUser.UserFlags.IsHostAdmin)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Delete or Suspend User
    /// </summary>
    public async Task<IActionResult> OnPostAsync()
    {
        DeleteAccountMode mode;

        switch (this.Option)
        {
            case "suspend":
                mode = DeleteAccountMode.Suspend;
                break;
            case "delete":
                mode = DeleteAccountMode.Delete;
                break;
            default:
                // only the two options of the form
                return this.Page();
        }

        // the password is needed, a session alone can not remove the account
        var result = await this.Get<IAccountService>().DeleteAccountAsync(
                         this.Get<ICurrentForumUser>(),
                         this.CurrentPassword,
                         mode);

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
    }
}