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

namespace SpinYaff.Pages.Admin;

using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Objects.Commands.Accounts;

/// <summary>
/// The Admin Page for manually user registration
/// </summary>
public class RegisterUserModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public RegisterUserInputModel Input { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="RegisterUserModel"/> class.
    /// </summary>
    public RegisterUserModel()
        : base("ADMIN_REGUSER", ForumPages.Admin_RegisterUser)
    {
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();

        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("ADMIN_USERS", "TITLE"),
            this.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Users));

        // current page label (no link)
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_REGUSER", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Handles the Click event of the ForumRegister control.
    /// </summary>
    public async Task<IActionResult> OnPostForumRegisterAsync()
    {
        // the fields are checked in the browser as well (the messages of the model are not localized)
        string missing = null;

        if (this.Input?.UserName.IsNotSet() != false)
        {
            missing = "NEED_USERNAME";
        }
        else if (this.Input.Email.IsNotSet())
        {
            missing = "NEED_EMAIL";
        }
        else if (this.Input.Password.IsNotSet())
        {
            missing = "NEED_PASSWORD";
        }
        else if (this.Input.Password2.IsNotSet())
        {
            missing = "RETYPE_PASSWORD";
        }

        if (missing != null)
        {
            this.Input ??= new RegisterUserInputModel();

            return this.PageBoardContext.Notify(this.GetText("REGISTER", missing), MessageTypes.danger);
        }

        if (this.Input.Password != this.Input.Password2)
        {
            return this.PageBoardContext.Notify(this.GetText("REGISTER", "PASSWORD_NOTMATCH"), MessageTypes.danger);
        }

        var result = await this.Get<IAccountService>().RegisterAsync(
                         this.Get<ICurrentForumUser>(),
                         new RegisterCommand(this.Input.UserName, this.Input.Email, this.Input.Password),
                         new RegistrationOptions { CreatedByAdmin = true, Approve = this.Input.Approve });

        if (!result.Succeeded)
        {
            return result.Error.Tag == AccountErrors.CreateFailedTag
                       ? this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Failure)
                       : this.FailureResult(result);
        }

        var created = this.GetTextFormatted("MSG_CREATED", this.HtmlEncode(result.Value.User.UserName));

        // the new user is opened in the user editor
        var editUser = new { u = result.Value.UserId };

        if (result.Value.State == RegistrationState.MailFailed)
        {
            // the user is created, the verification mail can be sent again on the admin index
            this.PageBoardContext.SessionNotify($"{created} {this.HtmlEncode(result.Value.MailError)}", MessageTypes.warning);

            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, editUser);
        }

        // success
        this.PageBoardContext.SessionNotify(created, MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, editUser);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public void OnGet()
    {
        this.Input = new RegisterUserInputModel();
    }
}