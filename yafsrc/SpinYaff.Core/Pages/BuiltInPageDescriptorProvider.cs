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

namespace SpinYaff.Core.Pages;

using System;
using System.Collections.Generic;

using SpinYaff.Types.Pages;

/// <summary>
/// The pages of the forum: one descriptor per value of <see cref="ForumPages"/> (except
/// <see cref="ForumPages.Custom"/>), with the security the page classes (<c>ForumPage</c>, <c>ForumPageRegistered</c>,
/// <c>ProfilePage</c>, <c>AccountPage</c>, <c>ModerateForumPage</c>, <c>AdminPage</c>) and
/// <see cref="ForumPagesExtensions.HostAdminPages"/> encode.
/// </summary>
public class BuiltInPageDescriptorProvider : IPageDescriptorProvider
{
    /// <summary>
    /// The pages of the forum that need a registered user (besides the profile pages).
    /// </summary>
    private readonly static HashSet<ForumPages> RegisteredPages =
    [
        ForumPages.EditAlbumImages, ForumPages.MessageHistory, ForumPages.MoveMessage, ForumPages.MyAccount,
        ForumPages.MyAchievements, ForumPages.MyFriends, ForumPages.MyMessages, ForumPages.MyTopics,
        ForumPages.Notification, ForumPages.MyDrafts, ForumPages.MyBookmarks, ForumPages.MergeTopic,
        ForumPages.SplitTopic, ForumPages.WarnUser
    ];

    /// <summary>
    /// The pages a guest can open also when the board requires a login (besides the account pages).
    /// </summary>
    private readonly static HashSet<ForumPages> UnprotectedPages = [ForumPages.Cookies, ForumPages.Privacy];

    /// <summary>
    /// The pages that are not available when the host application manages the accounts.
    /// </summary>
    private readonly static HashSet<ForumPages> HostManagedAccountPages =
    [
        ForumPages.Account_ForgotPassword, ForumPages.Account_ResetPassword, ForumPages.Account_Approve,
        ForumPages.Account_Authorize, ForumPages.Profile_ChangePassword, ForumPages.Profile_DeleteAccount,
        ForumPages.Admin_RegisterUser
    ];

    /// <summary>
    /// The pages a board setting says who can see.
    /// </summary>
    private readonly static Dictionary<ForumPages, string> ViewPermissionSettings = new()
    {
        { ForumPages.ActiveUsers, "ActiveUsersViewPermissions" },
        { ForumPages.Members, "MembersListViewPermissions" },
        { ForumPages.UserProfile, "ProfileViewPermissions" },
        { ForumPages.Albums, "ProfileViewPermissions" },
        { ForumPages.Album, "ProfileViewPermissions" },
        { ForumPages.Search, "SearchPermissions" },
        { ForumPages.PrintTopic, "PrintTopicViewPermissions" },
        { ForumPages.Calendar, "ShowCalendarTo" }
    };

    /// <summary>
    /// The tags of the location texts (page ACTIVELOCATION) of the pages whose name is not the tag.
    /// </summary>


    /// <summary>
    /// The tags of the location texts (page ACTIVELOCATION) of the pages whose name is not the tag.
    /// </summary>
    private readonly static Dictionary<ForumPages, string> LocationTags = new()
    {
        { ForumPages.Post, "POSTS" },
        { ForumPages.PostTopic, "POSTTOPIC" },
        { ForumPages.PostMessage, "POSTMESSAGE_FULL" },
        { ForumPages.EditMessage, "POSTS" },
        { ForumPages.PollEdit, "POSTS" },
        { ForumPages.MyMessages, "PM" },
        { ForumPages.MyFriends, "FRIENDS" },
        { ForumPages.Notification, "NOTIFICATION" },
        { ForumPages.EditAlbumImages, "EDIT_ALBUMIMAGES" },
        { ForumPages.Privacy, "RULES" },
        { ForumPages.Moderate_Moderate, "MODERATE" },
        { ForumPages.Moderate_Forums, "MODERATE" },
        { ForumPages.Email, "IM_EMAIL" },
        { ForumPages.Help, "HELP_INDEX" },
        { ForumPages.Digest, "ADMINTASK" },
        { ForumPages.SiteMap, "NODATA" },
        { ForumPages.Account_Approve, "APPROVE" },
        { ForumPages.Account_ForgotPassword, "RECOVERPASSWORD" },
        { ForumPages.Account_ResetPassword, "RECOVERPASSWORD" },
        { ForumPages.Account_Logout, "LOGOUT" },
        { ForumPages.Account_Register, "REGISTER" },
        { ForumPages.Account_Login, "LOGIN" },
        { ForumPages.Account_Authorize, "LOGIN" },
        { ForumPages.MyAccount, "ACCOUNT" },
        { ForumPages.Admin_HostSettings, "ADMIN_HOSTSETTING" },
        { ForumPages.Admin_Settings, "ADMIN_BOARDSETTINGS" },
        { ForumPages.Admin_BannedCountries, "ADMIN_BANNED_COUNTRIES" },
        { ForumPages.Admin_BannedEmails, "ADMIN_BANNEDEMAIL" },
        { ForumPages.Admin_BannedIps, "ADMIN_BANNEDIP" },
        { ForumPages.Admin_BannedNames, "ADMIN_BANNEDNAME" },
        { ForumPages.Admin_BannedUserAgents, "ADMIN_BANNED_USERAGENTS" },
        { ForumPages.Admin_RegisterUser, "ADMIN_REGUSER" },
        { ForumPages.Admin_BBCodes, "ADMIN_BBCODE" },
        { ForumPages.Admin_EditBBCode, "ADMIN_BBCODE_EDIT" },
        { ForumPages.Admin_BoardAnnouncement, "ADMINTASK" },
        { ForumPages.Admin_PageAccessList, "ADMINTASK" },
        { ForumPages.Admin_PageAccessEdit, "ADMINTASK" },
        { ForumPages.Admin_Restore, "ADMINTASK" },
        { ForumPages.Admin_TestData, "ADMINTASK" },
        { ForumPages.Admin_Digest, "ADMINTASK" },
        { ForumPages.Admin_Attachments, "ADMINTASK" },
        { ForumPages.Admin_Tags, "ADMINTASK" },
        { ForumPages.Profile_Attachments, "ATTACHMENTS" },
        { ForumPages.Profile_BlockOptions, "BLOCK_OPTIONS" },
        { ForumPages.Profile_ChangePassword, "CHANGE_PASSWORD" },
        { ForumPages.Profile_DeleteAccount, "DELETE_ACCOUNT" },
        { ForumPages.Profile_EditAvatar, "EDIT_AVATAR" },
        { ForumPages.Profile_EditProfile, "EDIT_PROFILE" },
        { ForumPages.Profile_EditSettings, "EDIT_SETTINGS" },
        { ForumPages.Profile_EditSignature, "EDIT_SIGNATURE" },
        { ForumPages.Profile_Subscriptions, "SUBSCRIPTIONS" }
    };

    /// <summary>
    /// The language page of each page (the first argument of the constructor of its page model).
    /// </summary>
    private readonly static Dictionary<ForumPages, string> TranslationPages = new()
    {
        { ForumPages.Index, "DEFAULT" },
        { ForumPages.Error, "Error" },
        { ForumPages.Topics, "TOPICS" },
        { ForumPages.Posts, "POSTS" },
        { ForumPages.Post, "POSTS" },
        { ForumPages.UserProfile, "PROFILE" },
        { ForumPages.ActiveUsers, "ACTIVEUSERS" },
        { ForumPages.SiteMap, "SITEMAP" },
        { ForumPages.PostTopic, "POSTTOPIC" },
        { ForumPages.EditMessage, "POSTMESSAGE" },
        { ForumPages.PostMessage, "POSTMESSAGE" },
        { ForumPages.DeleteMessage, "DELETEMESSAGE" },
        { ForumPages.MoveMessage, "MOVEMESSAGE" },
        { ForumPages.MessageHistory, "MESSAGEHISTORY" },
        { ForumPages.EmailTopic, "EMAILTOPIC" },
        { ForumPages.PrintTopic, "PRINTTOPIC" },
        { ForumPages.Members, "MEMBERS" },
        { ForumPages.ReportPost, "REPORTPOST" },
        { ForumPages.Notification, "NOTIFICATION" },
        { ForumPages.Album, "ALBUM" },
        { ForumPages.Albums, "ALBUMS" },
        { ForumPages.EditAlbumImages, "EDIT_ALBUMIMAGES" },
        { ForumPages.Info, "INFO" },
        { ForumPages.Cookies, "COOKIES" },
        { ForumPages.Privacy, "RULES" },
        { ForumPages.Search, "SEARCH" },
        { ForumPages.Moderate_Moderate, "MODERATE_DEFAULT" },
        { ForumPages.Moderate_Forums, "MODERATING" },
        { ForumPages.Moderate_ReportedPosts, "MODERATE_FORUM" },
        { ForumPages.Moderate_UnapprovedPosts, "MODERATE_FORUM" },
        { ForumPages.Moderate_CannedReplies, "CANNED_REPLIES" },
        { ForumPages.Moderate_Appeals, "MODERATION_LOG" },
        { ForumPages.ModerationLog, "MODERATION_LOG" },
        { ForumPages.Conversation, "CONVERSATION" },
        { ForumPages.Calendar, "CALENDAR" },
        { ForumPages.Email, "IM_EMAIL" },
        { ForumPages.PollEdit, "POLLEDIT" },
        { ForumPages.Help, "HELP_INDEX" },
        { ForumPages.Team, "TEAM" },
        { ForumPages.Account_Approve, "APPROVE" },
        { ForumPages.Account_ForgotPassword, "RECOVER_PASSWORD" },
        { ForumPages.Account_Logout, "LOGOUT" },
        { ForumPages.Account_ResetPassword, "ACCOUNT_RESEST_PASSWORD" },
        { ForumPages.Account_Register, "REGISTER" },
        { ForumPages.Account_Login, "LOGIN" },
        { ForumPages.Account_Authorize, "LOGIN" },
        { ForumPages.MyAccount, "ACCOUNT" },
        { ForumPages.Admin_Admin, "ADMIN_ADMIN" },
        { ForumPages.Admin_HostSettings, "ADMIN_HOSTSETTINGS" },
        { ForumPages.Admin_Boards, "ADMIN_BOARDS" },
        { ForumPages.Admin_BoardAnnouncement, "ADMIN_BOARDSETTINGS" },
        { ForumPages.Admin_Settings, "ADMIN_BOARDSETTINGS" },
        { ForumPages.Admin_Forums, "ADMIN_FORUMS" },
        { ForumPages.Admin_BannedCountries, "ADMIN_BANNED_COUNTRIES" },
        { ForumPages.Admin_BannedEmails, "ADMIN_BANNEDEMAIL" },
        { ForumPages.Admin_BannedIps, "ADMIN_BANNEDIP" },
        { ForumPages.Admin_BannedNames, "ADMIN_BANNEDNAME" },
        { ForumPages.Admin_BannedUserAgents, "ADMIN_BANNED_USERAGENTS" },
        { ForumPages.Admin_AccessMasks, "ADMIN_ACCESSMASKS" },
        { ForumPages.Admin_Groups, "ADMIN_GROUPS" },
        { ForumPages.Admin_Users, "ADMIN_USERS" },
        { ForumPages.Admin_Ranks, "ADMIN_RANKS" },
        { ForumPages.Admin_Mail, "ADMIN_MAIL" },
        { ForumPages.Admin_Medals, "ADMIN_MEDALS" },
        { ForumPages.Admin_PageAccessList, "ADMIN_PAGEACCESSLIST" },
        { ForumPages.Admin_PageAccessEdit, "ADMIN_PAGEACCESSEDIT" },
        { ForumPages.Admin_ProfileDefinitions, "ADMIN_PROFILEDEFINITIONS" },
        { ForumPages.Admin_Prune, "ADMIN_PRUNE" },
        { ForumPages.Admin_Restore, "ADMIN_RESTORE" },
        { ForumPages.Admin_Pm, "ADMIN_PM" },
        { ForumPages.Admin_EventLog, "ADMIN_EVENTLOG" },
        { ForumPages.Admin_SpamLog, "ADMIN_SPAMLOG" },
        { ForumPages.Admin_EditAccessMask, "ADMIN_EDITACCESSMASKS" },
        { ForumPages.Admin_EditBoard, "ADMIN_EDITBOARD" },
        { ForumPages.Admin_EditCategory, "ADMIN_EDITCATEGORY" },
        { ForumPages.Admin_EditForum, "ADMIN_EDITFORUM" },
        { ForumPages.Admin_DeleteForum, "ADMIN_DELETEFORUM" },
        { ForumPages.Admin_EditGroup, "ADMIN_EDITGROUP" },
        { ForumPages.Admin_EditMedal, "ADMIN_EDITMEDAL" },
        { ForumPages.Admin_EditRank, "ADMIN_EDITRANK" },
        { ForumPages.Admin_EditUser, "ADMIN_EDITUSER" },
        { ForumPages.Admin_RegisterUser, "ADMIN_REGUSER" },
        { ForumPages.Admin_ReplaceWords, "ADMIN_REPLACEWORDS" },
        { ForumPages.Admin_SpamWords, "ADMIN_SPAMWORDS" },
        { ForumPages.Admin_BBCodes, "ADMIN_BBCODE" },
        { ForumPages.Admin_EditBBCode, "ADMIN_BBCODE_EDIT" },
        { ForumPages.Admin_Languages, "ADMIN_LANGUAGES" },
        { ForumPages.Admin_EditLanguage, "ADMIN_EDITLANGUAGE" },
        { ForumPages.Admin_ReIndex, "ADMIN_REINDEX" },
        { ForumPages.Admin_RunSql, "ADMIN_RUNSQL" },
        { ForumPages.Admin_Backup, "ADMIN_BACKUP" },
        { ForumPages.Admin_TestData, "ADMIN_TESTDATA" },
        { ForumPages.Admin_RestartApp, "ADMIN_RESTARTAPP" },
        { ForumPages.Admin_Digest, "ADMIN_DIGEST" },
        { ForumPages.Admin_Attachments, "ADMIN_ATTACHMENTS" },
        { ForumPages.Admin_Tags, "ADMIN_TAGS" },
        { ForumPages.Admin_MailQueue, "ADMIN_MAILQUEUE" },
        { ForumPages.Admin_SettingsHistory, "ADMIN_SETTINGSHISTORY" },
        { ForumPages.Admin_CommunityHealth, "ADMIN_COMMUNITYHEALTH" },
        { ForumPages.Admin_AccessCheck, "ADMIN_ACCESSCHECK" },
        { ForumPages.Profile_Attachments, "ATTACHMENTS" },
        { ForumPages.Profile_BlockOptions, "BLOCK_OPTIONS" },
        { ForumPages.Profile_ChangePassword, "CHANGE_PASSWORD" },
        { ForumPages.Profile_DeleteAccount, "DELETE_ACCOUNT" },
        { ForumPages.Profile_EditAvatar, "EDIT_AVATAR" },
        { ForumPages.Profile_EditProfile, "EDIT_PROFILE" },
        { ForumPages.Profile_EditSettings, "EDIT_SETTINGS" },
        { ForumPages.Profile_EditSignature, "EDIT_SIGNATURE" },
        { ForumPages.MyFriends, "FRIENDS" },
        { ForumPages.MyMessages, "PM" },
        { ForumPages.MyTopics, "MYTOPICS" },
        { ForumPages.Profile_Subscriptions, "SUBSCRIPTIONS" },
        { ForumPages.MyAchievements, "ACHIEVEMENTS" },
        { ForumPages.MyDrafts, "DRAFTS" },
        { ForumPages.MyBookmarks, "BOOKMARKS" },
        { ForumPages.MergeTopic, "MERGETOPIC" },
        { ForumPages.SplitTopic, "SPLITTOPIC" },
        { ForumPages.WarnUser, "WARNUSER" },
        { ForumPages.Admin_Achievements, "ADMIN_ACHIEVEMENTS" },
        { ForumPages.Admin_EditAchievement, "ADMIN_EDITACHIEVEMENT" }
    };

    /// <summary>
    /// The descriptors of the pages of the forum.
    /// </summary>
    private readonly static Lazy<Dictionary<ForumPages, PageDescriptor>> Descriptors = new(
        () => Enum.GetValues<ForumPages>().Where(p => p != ForumPages.Custom).ToDictionary(p => p, Create));

    /// <summary>
    /// Gets the descriptor of a page of the forum (without the registry, e.g. in a static helper).
    /// </summary>
    /// <param name="page">The page.</param>
    /// <returns>The descriptor.</returns>
    public static PageDescriptor Get(ForumPages page)
    {
        return Descriptors.Value[page];
    }

    /// <summary>
    /// Creates the descriptor of a page of the forum.
    /// </summary>
    /// <param name="page">The page.</param>
    /// <returns>The descriptor.</returns>
    public static PageDescriptor Create(ForumPages page)
    {
        var name = page.ToString();

        var kind = PageKind.Forum;
        var audience = PageAudience.Everyone;
        var isAccountPage = false;
        var isProtected = !UnprotectedPages.Contains(page);
        var grantable = false;
        var translationPage = TranslationPages.GetValueOrDefault(page);

        if (name.StartsWith("Account_", StringComparison.Ordinal))
        {
            kind = PageKind.Account;
            isAccountPage = true;
            isProtected = false;
        }
        else if (name.StartsWith("Admin_", StringComparison.Ordinal))
        {
            var hostAdmin = page.IsHostAdminPage();

            kind = hostAdmin ? PageKind.HostAdmin : PageKind.Admin;
            audience = hostAdmin ? PageAudience.HostAdmin : PageAudience.Admin;

            // every admin can open the admin index
            grantable = !hostAdmin && page != ForumPages.Admin_Admin;
        }
        else if (name.StartsWith("Host_", StringComparison.Ordinal))
        {
            // the tabs of the host settings
            kind = PageKind.HostAdmin;
            audience = PageAudience.HostAdmin;
            translationPage = "ADMIN_HOSTSETTINGS";
        }
        else if (name.StartsWith("Moderate_", StringComparison.Ordinal))
        {
            kind = PageKind.Moderate;
            audience = PageAudience.Moderator;
        }
        else if (name.StartsWith("Profile_", StringComparison.Ordinal))
        {
            kind = PageKind.Profile;
            audience = PageAudience.Registered;
        }
        else if (RegisteredPages.Contains(page))
        {
            audience = PageAudience.Registered;
        }

        return new PageDescriptor
                   {
                       Key = PageKey.From(page),
                       BuiltIn = page,
                       Kind = kind,
                       TranslationPage = translationPage,
                       ShortRouteSegment = ForumRouteHelper.PageSegments.GetValueOrDefault(name),
                       LocationTextTag = LocationTags.GetValueOrDefault(page) ?? name.ToUpperInvariant(),
                       Security = new PageSecurity
                                      {
                                          Audience = audience,
                                          IsAccountPage = isAccountPage,
                                          IsProtected = isProtected,
                                          AdminPageAccessGrantable = grantable,
                                          HostManagedAccountsBlock = HostManagedAccountPages.Contains(page),
                                          ViewPermissionSetting = ViewPermissionSettings.GetValueOrDefault(page)
                                      }
                   };
    }

    /// <inheritdoc />
    public IEnumerable<PageDescriptor> GetDescriptors()
    {
        return Descriptors.Value.Values;
    }
}
