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

namespace SpinYaff.Pages;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.RazorPages;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;

/// <summary>
/// The Private Message Page
/// </summary>
public class MyMessagesModel : ForumPageRegistered
{
    /// <summary>
    /// Gets or sets the private messages.
    /// </summary>
    /// <value>The private messages.</value>
    [BindProperty]
    public IList<PrivateMessage> PrivateMessages { get; set; }

    /// <summary>
    /// Gets or sets the users.
    /// </summary>
    /// <value>The users.</value>
    [BindProperty]
    public List<User> Users { get; set; }

    /// <summary>
    /// Gets or sets the number of unread messages of each conversation (by the user id of the sender).
    /// </summary>
    public Dictionary<int, int> UnreadCounts { get; set; } = [];

    /// <summary>
    /// Gets or sets the last message of each conversation (by the user id of the other user).
    /// </summary>
    public Dictionary<int, PrivateMessage> LastMessages { get; set; } = [];

    /// <summary>
    /// Gets the preview (plain text, shortened) of the last message of the conversation with the user.
    /// </summary>
    /// <param name="userId">The user id of the other user.</param>
    /// <returns>The preview or null if the conversation has no messages.</returns>
    public string GetLastMessagePreview(int userId)
    {
        if (!this.LastMessages.TryGetValue(userId, out var message) || message.Body.IsNotSet())
        {
            return null;
        }

        var text = BBCodeHelper.StripBBCode(HtmlTagHelper.StripHtml(message.Body)).Replace('\n', ' ').Trim();

        return text.Truncate(60);
    }

    /// <summary>
    ///   Initializes a new instance of the <see cref = "MyMessagesModel" /> class.
    /// </summary>
    public MyMessagesModel()
        : base("PM", ForumPages.MyMessages)
    {
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public async Task<IActionResult> OnGetAsync(int? u = null)
    {
        // check if this feature is disabled
        if (!this.PageBoardContext.BoardSettings.AllowPrivateMessages)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Disabled);
        }

        return await this.BindDataAsync(u);
    }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(this.PageBoardContext.PageUser.DisplayOrUserName(),
            this.Get<ILinkBuilder>().GetLink(ForumPages.MyAccount));
        this.PageBoardContext.PageLinks.AddLink(this.GetText("PM", "TITLE"));
    }

    /// <summary>
    /// The bind data.
    /// </summary>
    private async Task<IActionResult> BindDataAsync(int? u = null)
    {
        this.PrivateMessages = [];

        this.Users = [];

        // the conversations with unread messages first, then the latest conversation first
        var conversations = await this.Get<IPrivateMessageService>().GetConversationsAsync(this.Get<ICurrentForumUser>());

        this.Users = conversations.Users;
        this.UnreadCounts = conversations.UnreadCounts;
        this.LastMessages = conversations.LastMessages;

        User conversationUser;

        if (u.HasValue)
        {
            conversationUser = await this.Get<IPrivateMessageService>().GetConversationPartnerAsync(this.Get<ICurrentForumUser>(), u.Value);

            // only a member of the board who does not block the actor can be selected (the page shows the name,
            // avatar and last visit of the user)
            if (conversationUser != null)
            {
                return this.OpenUserChat(conversationUser);
            }
        }

        // Get last conversation ?!
        conversationUser = await this.Get<IPrivateMessageService>().GetLatestConversationUserAsync(this.Get<ICurrentForumUser>());

        if (conversationUser != null && conversationUser.ID != this.PageBoardContext.PageUserID)
        {
            // Open existing with user or open new conversation
            return this.OpenUserChat(conversationUser);
        }

        // no conversations yet, the page shows the button to start a new conversation
        return this.Users.NullOrEmpty()
            ? this.Page()
            :
            // If no user is selected open the latest conversation
            this.OpenUserChat(this.Users[0]);
    }

    /// <summary>
    /// Opens the user chat with the conversation user
    /// </summary>
    /// <param name="conversationUser">The conversation user.</param>
    /// <returns>PageResult.</returns>
    private PageResult OpenUserChat(User conversationUser)
    {
        // Open existing with user or open new conversation
        if (this.Users.Exists(x => x.ID == conversationUser.ID))
        {
            this.Users.Find(x => x.ID == conversationUser.ID).Selected = true;
        }
        else
        {
            // a new conversation is shown on top of the list
            conversationUser.Selected = true;
            this.Users.Insert(0, conversationUser);
        }

        return this.Page();
    }
}