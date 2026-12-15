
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

using Microsoft.Extensions.Logging;

using SpinYaff.Types.Extensions;

namespace SpinYaff.Pages.Admin;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
///     Admin Interface to send Mass email's to user groups.
/// </summary>
public class MailModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public MailInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the list.
    /// </summary>
    /// <value>The list.</value>
    public List<SelectListItem> List { get; set; }

    /// <summary>
    /// Gets or sets the roles of the board with the number of the users that get a mail to the role.
    /// </summary>
    public List<(int Id, string Name, int Recipients)> Roles { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="MailModel"/> class.
    /// </summary>
    public MailModel()
        : base("ADMIN_MAIL", ForumPages.Admin_Mail)
    {
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_MAIL", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public void OnGet()
    {
        this.Input = new MailInputModel();
        this.BindData();
    }

    /// <summary>
    /// Handles the Click event of the Send control.
    /// </summary>
    public async Task<IActionResult> OnPostSendAsync()
    {
        // only groups of the board
        var result = await this.Get<IMailAdminService>().SendToRoleAsync(
                         this.Get<ICurrentForumUser>(),
                         this.Input.ToListItem,
                         this.Input.Subject,
                         this.Input.Body);

        if (result.Failure == ServiceFailure.AccessDenied)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        if (!result.Succeeded)
        {
            // nobody to send to, or the error of the mail server
            this.BindData();

            return this.PageBoardContext.Notify(this.Localization.GetErrorText(result.Error), result.Severity);
        }

        // the fields are empty after the mail was sent (the posted values were shown again, a second click sent the
        // mail again)
        this.ModelState.Remove("Input.Subject");
        this.ModelState.Remove("Input.Body");

        this.Input.Subject = string.Empty;
        this.Input.Body = string.Empty;

        this.BindData();

        // the mails are queued and sent in the background
        return this.PageBoardContext.Notify(
            this.GetTextFormatted("MSG_QUEUED", result.Value),
            MessageTypes.success);
    }

    /// <summary>
    /// Send a test email
    /// </summary>
    public async Task<IActionResult> OnPostTestSmtpAsync()
    {
        try
        {
            // at once, not queued: the admin sees the error of the mail server
            await this.Get<IMailService>().SendNowAsync(
                this.Input.TestFromEmail,
                this.Input.TestToEmail,
                this.Input.TestFromEmail,
                this.Input.TestSubject,
                this.Input.TestBody);

            this.BindData();

            return this.PageBoardContext.Notify(this.GetText("TEST_SUCCESS"), MessageTypes.success);
        }
        catch (Exception x)
        {
            this.Get<ILogger<MailModel>>().Error(
                x,
                x.Message);

            // the page is shown again with the list of the groups
            this.BindData();

            return this.PageBoardContext.Notify(x.Message, MessageTypes.danger);
        }
    }

    /// <summary>
    ///     The bind data.
    /// </summary>
    private void BindData()
    {
        // the roles of the board without the guests
        this.Roles = this.Get<IMailAdminService>().GetRoles(this.Get<ICurrentForumUser>());

        this.List = [.. this.Roles.Select(r => new SelectListItem(r.Name, r.Id.ToString()))];

        this.Input.TestSubject = this.GetText("TEST_SUBJECT");
        this.Input.TestBody = this.GetText("TEST_BODY");
        this.Input.TestFromEmail = this.PageBoardContext.BoardSettings.ForumEmail;
    }
}