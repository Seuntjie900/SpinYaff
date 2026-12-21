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

using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The User Profile Page.
/// </summary>
public class UserProfileModel : ForumPage
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "UserProfileModel" /> class.
    /// </summary>
    public UserProfileModel()
        : base("PROFILE", ForumPages.UserProfile)
    {
    }

    /// <summary>
    /// Gets or sets the combined user.
    /// </summary>
    /// <value>The combined user.</value>
    public Tuple<User, AspNetUsers, Rank, VAccess> CombinedUser { get; set; }

    /// <summary>
    /// Gets or sets the custom profile.
    /// </summary>
    /// <value>The custom profile.</value>
    public List<Tuple<ProfileCustom, ProfileDefinition>> CustomProfile { get; set; }

    /// <summary>
    /// Gets or sets the groups.
    /// </summary>
    /// <value>The groups.</value>
    public List<Group> Groups { get; set; }

    /// <summary>
    /// Gets or sets the last posts.
    /// </summary>
    /// <value>The last posts.</value>
    public List<Tuple<Message, Topic, User>> LastPosts { get; set; }

    /// <summary>
    /// Gets or sets the friends.
    /// </summary>
    /// <value>The friends.</value>
    public List<BuddyUser> Friends { get; set; }

    /// <summary>
    /// Gets or sets the thanks.
    /// </summary>
    /// <value>The thanks.</value>
    public (int Posts, string ThanksReceived) Thanks { get; set; }

    /// <summary>
    /// Gets or sets the stats.
    /// </summary>
    /// <value>The stats.</value>
    [BindProperty] public string Stats { get; set; }

    /// <summary>
    /// Gets or sets the medals.
    /// </summary>
    /// <value>The medals.</value>
    [BindProperty] public string Medals { get; set; }

    /// <summary>
    /// Gets or sets the achievements the user has unlocked (the shown ones first).
    /// </summary>
    public List<AchievementInfo> Achievements { get; set; } = [];

    /// <summary>
    /// Gets or sets the blog URL.
    /// </summary>
    /// <value>The blog URL.</value>
    [BindProperty] public string BlogUrl { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether [show add buddy link].
    /// </summary>
    /// <value><c>true</c> if [show add buddy link]; otherwise, <c>false</c>.</value>
    [BindProperty] public bool ShowAddBuddyLink { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether [show remove buddy link].
    /// </summary>
    /// <value><c>true</c> if [show remove buddy link]; otherwise, <c>false</c>.</value>
    [BindProperty] public bool ShowRemoveBuddyLink { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether [show pm link].
    /// </summary>
    /// <value><c>true</c> if [show pm link]; otherwise, <c>false</c>.</value>
    [BindProperty] public bool ShowPmLink { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether [show email link].
    /// </summary>
    /// <value><c>true</c> if [show email link]; otherwise, <c>false</c>.</value>
    [BindProperty] public bool ShowEmailLink { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether [show social media card].
    /// </summary>
    /// <value><c>true</c> if [show social media card]; otherwise, <c>false</c>.</value>
    [BindProperty] public bool ShowSocialMediaCard { get; set; }

    /// <summary>
    /// Gets or sets the suspend reason.
    /// </summary>
    /// <value>The suspend reason.</value>
    [BindProperty] public string SuspendReason { get; set; }

    /// <summary>
    /// Gets or sets the suspend count.
    /// </summary>
    /// <value>The suspend count.</value>
    [BindProperty] public int SuspendCount { get; set; }

    /// <summary>
    /// Gets or sets the suspend unit.
    /// </summary>
    /// <value>The suspend unit.</value>
    [BindProperty] public string SuspendUnit { get; set; }

    /// <summary>
    /// Gets or sets the albums.
    /// </summary>
    [BindProperty]
    public List<UserAlbum> Albums { get; set; }

    /// <summary>
    /// Gets or sets the notes of the moderators about the user (null: the current user can not see them).
    /// </summary>
    public List<(UserNote Note, User Author)> Notes { get; set; }

    /// <summary>
    /// Gets or sets the forums the user is known for: the accepted answers and reactions in the forums the reader can
    /// read, and whether the user is one of the experts of the forum.
    /// </summary>
    public IReadOnlyList<ForumKnownFor> KnownFor { get; set; } = [];

    /// <summary>
    /// Gets or sets the new note.
    /// </summary>
    [BindProperty]
    public string NewNote { get; set; }

    /// <summary>
    /// Adds a note about the user (admins and moderators).
    /// </summary>
    /// <param name="u">The user.</param>
    /// <returns>The profile.</returns>
    public async Task<IActionResult> OnPostAddNoteAsync(int u)
    {
        var result = await this.Get<IUserNoteService>().AddAsync(this.Get<ICurrentForumUser>(), u, this.NewNote);

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        if (this.NewNote.IsSet() && this.NewNote.Trim().Length > 0)
        {
            this.PageBoardContext.SessionNotify(this.GetText("PROFILE", "NOTE_ADDED"), MessageTypes.success);
        }

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.UserProfile,
            new { u = result.Value.ID, name = result.Value.DisplayOrUserName() });
    }

    /// <summary>
    /// Deletes a note about the user: the own note, or any note for admins.
    /// </summary>
    /// <param name="u">The user.</param>
    /// <param name="noteId">The note.</param>
    /// <returns>The profile.</returns>
    public async Task<IActionResult> OnPostDeleteNoteAsync(int u, int noteId)
    {
        var result = await this.Get<IUserNoteService>().DeleteAsync(this.Get<ICurrentForumUser>(), u, noteId);

        if (!result.Succeeded)
        {
            return this.FailureResult(result);
        }

        this.PageBoardContext.SessionNotify(this.GetText("PROFILE", "NOTE_DELETED"), MessageTypes.info);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.UserProfile,
            new { u = result.Value.ID, name = result.Value.DisplayOrUserName() });
    }

    /// <summary>
    /// Gets the suspend units.
    /// </summary>
    /// <value>The suspend units.</value>
    public List<SelectListItem> SuspendUnits =>
    [
        new(this.GetText("PROFILE", "DAYS"), "1"),
        new(this.GetText("PROFILE", "HOURS"), "2"),
        new(this.GetText("PROFILE", "MINUTES"), "3")
    ];

    /// <summary>
    /// add page links.
    /// </summary>
    /// <param name="userDisplayName">
    /// The user display name.
    /// </param>
    private void AddPageLinks(string userDisplayName)
    {
        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("MEMBERS"),
            this.Get<IPermissions>().Check(this.PageBoardContext.BoardSettings.MembersListViewPermissions)
                ? this.Get<ILinkBuilder>().GetLink(ForumPages.Members)
                : null);
        this.PageBoardContext.PageLinks.AddLink(userDisplayName, string.Empty);
    }

    /// <summary>
    /// The on get.
    /// </summary>
    public async Task<IActionResult> OnGetAsync(int u)
    {
        return u == 0
            ?
            // No such user exists
            this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid)
            : await this.BindDataAsync(u);
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private async Task<IActionResult> BindDataAsync(int userId)
    {
        this.CombinedUser = await this.Get<IAspNetUsersHelper>().GetBoardUserAsync(userId);

        if (this.CombinedUser is null || this.CombinedUser.Item1.ID == 0)
        {
            // No such user exists or this is a nntp user ("0")
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        var slugRedirect = this.RedirectToCurrentSlug(this.CombinedUser.Item1.DisplayOrUserName());

        if (slugRedirect is not null)
        {
            return slugRedirect;
        }

        // the notes of the moderators (null when the user can not see them)
        this.Notes = await this.Get<IUserNoteService>().GetNotesAsync(this.Get<ICurrentForumUser>(), userId);

        // populate user information controls...
        // Is BuddyList feature enabled?
        if (this.PageBoardContext.BoardSettings.EnableBuddyList && !this.PageBoardContext.IsGuest)
        {
            this.SetupBuddyList();
        }

        // Show User Medals
        if (this.PageBoardContext.BoardSettings.ShowMedals)
        {
            this.Medals = this.Get<IUserMedalService>().GetUserMedals(userId);
        }

        // the achievements of the user (the ones the user shows first)
        if (this.PageBoardContext.BoardSettings.EnableAchievements)
        {
            this.Achievements =
            [
                .. (await this.Get<IAchievementService>().GetAchievementInfosAsync(
                        this.PageBoardContext.PageBoardID,
                        userId,
                        false)).Where(a => a.Unlocked).OrderByDescending(a => a.Featured)
                    .ThenByDescending(a => a.Rarity).ThenByDescending(a => a.Points)
            ];
        }

        this.AddPageLinks(this.CombinedUser.Item1.DisplayOrUserName());

        this.SetupUserStatistics();

        this.SetupUserLinks();

        this.Groups = this.Get<IMemberQueryService>().GetGroups(this.CombinedUser.Item1.ID);

        this.Thanks = this.Get<IMemberQueryService>().GetThanksReceived(this.CombinedUser.Item1.ID);

        // the forums the member is known for (upstream YAF.NET d5bdb7e518)
        if (this.PageBoardContext.BoardSettings.ShowForumExperts)
        {
            this.KnownFor = await this.Get<IForumExpertsService>().GetKnownForAsync(
                                this.Get<ICurrentForumUser>(),
                                this.CombinedUser.Item1.ID);
        }

        this.LastPosts = this.Get<IMemberQueryService>().GetLastPosts(this.Get<ICurrentForumUser>(), userId, 10);

        // select hours
        this.SuspendUnit = "1";

        // default number of hours to suspend user for
        this.SuspendCount = 2;

        if (!this.PageBoardContext.BoardSettings.EnableAlbum)
        {
            return this.Page();
        }

        var albums = this.Get<IMemberQueryService>().GetAlbums(
            userId,
            this.PageBoardContext.PageIndex,
            this.PageBoardContext.BoardSettings.AlbumsPerPage);

        this.Albums = !albums.NullOrEmpty() ? albums : [];

        return this.Page();
    }

    /// <summary>
    /// The setup buddy list.
    /// </summary>
    private void SetupBuddyList()
    {
        if (this.CombinedUser.Item1.ID == this.PageBoardContext.PageUserID)
        {
            this.ShowAddBuddyLink = false;
            this.ShowRemoveBuddyLink = false;
        }
        else
        {
            if (this.Get<IFriends>().IsBuddy(this.Get<ICurrentForumUser>(), this.CombinedUser.Item1.ID))
            {
                this.ShowAddBuddyLink = false;
                this.ShowRemoveBuddyLink = true;
            }
            else
            {
                this.ShowAddBuddyLink = true;
                this.ShowRemoveBuddyLink = false;
            }

            if (this.CombinedUser.Item1.Block.BlockFriendRequests)
            {
                this.ShowAddBuddyLink = false;
                this.ShowRemoveBuddyLink = false;
            }
        }

        this.Friends = this.Get<IMemberQueryService>().GetFriends(this.CombinedUser.Item1.ID);
    }

    /// <summary>
    /// The setup user links.
    /// </summary>
    private void SetupUserLinks()
    {
        if (this.CombinedUser.Item2.Profile_Blog.IsSet())
        {
            var link = this.CombinedUser.Item2.Profile_Blog.Replace("\"", string.Empty);

            if (!link.StartsWith("http", StringComparison.CurrentCultureIgnoreCase))
            {
                link = $"https://{link}";
            }

            this.BlogUrl = link;
        }

        this.ShowSocialMediaCard = this.BlogUrl.IsSet();

        // only the fields the current user may see (the view permission of the field, the own values always)
        var permissions = this.Get<IPermissions>();

        this.CustomProfile = [.. this.Get<IMemberQueryService>().GetCustomProfile(this.CombinedUser.Item1.ID)
            .Where(x => permissions.CanViewProfileField(x.Item2, this.CombinedUser.Item1.ID))];

        // no contact buttons on the own profile and for guests (a guest can't send messages or emails)
        if (this.CombinedUser.Item1.ID == this.PageBoardContext.PageUserID || this.PageBoardContext.IsGuest)
        {
            return;
        }

        // admins and users in the friend list of the user (not just a request) are excluded from the blocking
        var isFriend = this.Get<IMemberQueryService>().HasFriend(this.CombinedUser.Item1.ID, this.PageBoardContext.PageUserID);

        this.ShowPmLink = !this.CombinedUser.Item1.UserFlags.IsGuest &&
                          this.PageBoardContext.BoardSettings.AllowPrivateMessages;

        if (this.ShowPmLink)
        {
            if (this.CombinedUser.Item1.Block.BlockPMs)
            {
                this.ShowPmLink = false;
            }

            if (this.PageBoardContext.IsAdmin || isFriend)
            {
                this.ShowPmLink = true;
            }
        }

        // email link
        this.ShowEmailLink = !this.CombinedUser.Item1.UserFlags.IsGuest &&
                             this.PageBoardContext.BoardSettings.AllowEmailSending;

        if (!this.ShowEmailLink)
        {
            return;
        }

        if (this.CombinedUser.Item1.Block.BlockEmails && !this.PageBoardContext.IsAdmin)
        {
            this.ShowEmailLink = false;
        }

        if (this.PageBoardContext.IsAdmin || isFriend)
        {
            this.ShowEmailLink = true;
        }
    }

    /// <summary>
    /// The setup user statistics.
    /// </summary>
    private void SetupUserStatistics()
    {
        this.Stats = this.CombinedUser.Item1.NumPosts.ToString();
    }
}