/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bj�rnar Henden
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

using SpinYaff.Types.Objects;

namespace SpinYaff.Pages.Profile;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Core.Extensions;
using Core.Helpers;

using Microsoft.AspNetCore.Mvc.Rendering;

using Types.Extensions;
using Types.Models;

using SpinYaff.Core.Context;
using SpinYaff.Core.Notifications;
using SpinYaff.Types.Notifications;

/// <summary>
/// User Page To Manage Email Subscriptions
/// </summary>
public class SubscriptionsModel : ProfilePage
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "SubscriptionsModel" /> class.
    /// </summary>
    public SubscriptionsModel()
        : base("SUBSCRIPTIONS", ForumPages.Profile_Subscriptions)
    {
    }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public SubscriptionsInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the size forums.
    /// </summary>
    [BindProperty]
    public int SizeForums { get; set; } = BoardContext.Current.PageUser.PageSize;

    /// <summary>
    /// Gets or sets the page size forums.
    /// </summary>
    public SelectList PageSizeForums { get; set; }

    /// <summary>
    /// Gets or sets the size topics.
    /// </summary>
    [BindProperty]
    public int SizeTopics { get; set; } = BoardContext.Current.PageUser.PageSize;

    /// <summary>
    /// Gets or sets the page size topics.
    /// </summary>
    public SelectList PageSizeTopics { get; set; }

    /// <summary>
    /// Gets or sets the notification types.
    /// </summary>
    public List<SelectListItem> NotificationTypes { get; set; }

    [BindProperty]
    public string ApplicationServerKey { get; set; }

    public List<DeviceSubscription> DeviceSubscriptions { get; set; }

    /// <summary>
    /// Gets or sets the number of the watched forums.
    /// </summary>
    public int ForumCount { get; set; }

    /// <summary>
    /// Gets or sets the number of the watched topics.
    /// </summary>
    public int TopicCount { get; set; }

    /// <summary>
    /// Gets or sets the notification settings of the user (the types the user can choose a channel of), by category.
    /// </summary>
    public List<IGrouping<string, NotificationPreference>> Preferences { get; set; } = [];

    /// <summary>
    /// Gets or sets the channels of the notification settings (the columns).
    /// </summary>
    public List<NotificationChannels> PreferenceChannels { get; set; } = [];

    /// <summary>
    /// The name of the checkboxes of the channels of a notification type.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The name.</returns>
    public static string ChannelsName(NotificationType type)
    {
        return $"Channels[{type.Key}]";
    }

    /// <summary>
    /// Gets the name of a channel.
    /// </summary>
    /// <param name="channel">The channel.</param>
    /// <returns>The name.</returns>
    public string GetChannelName(NotificationChannels channel)
    {
        var name = Enum.IsDefined(channel) ? channel.ToString().ToUpperInvariant() : ((int)channel).ToString();

        return this.Get<ILocalization>().GetTextExists("NOTIFICATION", $"CHANNEL_{name}")
                   ? this.GetText("NOTIFICATION", $"CHANNEL_{name}")
                   : name;
    }

    /// <summary>
    /// Gets the name of a category of notification types.
    /// </summary>
    /// <param name="category">The category.</param>
    /// <returns>The name.</returns>
    public string GetCategoryName(string category)
    {
        var tag = $"CATEGORY_{category.ToUpperInvariant()}";

        return this.Get<ILocalization>().GetTextExists("NOTIFICATION", tag) ? this.GetText("NOTIFICATION", tag) : category;
    }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(this.PageBoardContext.PageUser.DisplayOrUserName(), this.Get<ILinkBuilder>().GetLink(ForumPages.MyAccount));
        this.PageBoardContext.PageLinks.AddLink(this.GetText("SUBSCRIPTIONS","TITLE"), string.Empty);
    }

    /// <summary>
    /// The on get.
    /// </summary>
    /// <param name="forums">
    /// The forums.
    /// </param>
    /// <param name="topics">
    /// The topics.
    /// </param>
    public async Task<IActionResult> OnGetAsync(int forums = 0, int topics = 0)
    {
        this.Input = new SubscriptionsInputModel
        {
                                        NotificationType = this.PageBoardContext.PageUser.NotificationSetting.ToInt().ToString(),
                                        DailyDigestEnabled = this.PageBoardContext.PageUser.DailyDigest
                                    };

        await this.BindDataAsync();

        await this.BindDataForumsAsync(forums);
        await this.BindDataTopicsAsync(topics);

        this.UpdateSubscribeUi(this.PageBoardContext.PageUser.NotificationSetting);

        return this.Page();
    }

    /// <summary>
    /// The on post.
    /// </summary>
    /// <param name="forums">
    /// The forums.
    /// </param>
    /// <param name="topics">
    /// The topics.
    /// </param>
    public async Task OnPostAsync(int forums = 0, int topics = 0)
    {
        await this.BindDataAsync();

        var selectedValue = this.GetSelectedNotificationType();

        await this.BindDataForumsAsync(forums);
        await this.BindDataTopicsAsync(topics);

        this.UpdateSubscribeUi(selectedValue);
    }

    /// <summary>
    /// The on post save.
    /// </summary>
    /// <param name="forums">
    /// The forums.
    /// </param>
    /// <param name="topics">
    /// The topics.
    /// </param>
    public async Task OnPostSaveAsync(int forums = 0, int topics = 0)
    {
        await this.BindDataAsync();

        await this.BindDataForumsAsync(forums);
        await this.BindDataTopicsAsync(topics);

        var selectedValue = this.GetSelectedNotificationType();

        this.UpdateSubscribeUi(selectedValue);

        // save the settings (the digest keeps its value when the digest is turned off)...
        var result = await this.Get<ISubscriptionService>().UpdateNotificationSettingsAsync(
            this.Get<ICurrentForumUser>(),
            selectedValue,
            this.Input.DailyDigestEnabled);

        if (this.NotifyIfFailed(result))
        {
            return;
        }

        this.PageBoardContext.Notify(this.GetText("SAVED_NOTIFICATION_SETTING"), MessageTypes.success);
    }

    /// <summary>
    /// Saves the notification settings: the channels of each notification type.
    /// </summary>
    /// <param name="forums">
    /// The forums.
    /// </param>
    /// <param name="topics">
    /// The topics.
    /// </param>
    public async Task OnPostSaveNotificationsAsync(int forums = 0, int topics = 0)
    {
        await this.BindDataAsync();

        await this.BindDataForumsAsync(forums);
        await this.BindDataTopicsAsync(topics);

        this.UpdateSubscribeUi(this.GetSelectedNotificationType());

        var actor = this.Get<ICurrentForumUser>();
        var preferences = (await this.Get<ISubscriptionService>().GetPreferencesAsync(actor))
            .ToDictionary(p => p.Type.Key, StringComparer.OrdinalIgnoreCase);

        // the types of the page (the values are sent by the client: only the types the user can change)
        foreach (var key in this.Request.Form["NotificationTypeKeys"].Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (key is null || !preferences.TryGetValue(key, out var preference) || preference.Available == NotificationChannels.None)
            {
                continue;
            }

            var posted = NotificationChannels.None;

            foreach (var value in this.Request.Form[ChannelsName(preference.Type)])
            {
                if (int.TryParse(value, out var channel))
                {
                    posted |= (NotificationChannels)channel;
                }
            }

            // the channels the user can't change keep their value: the mandatory channels are on, the channels the
            // board does not offer (now) keep the stored or default value
            var type = preference.Type;
            var kept = (preference.Effective & type.Mandatory)
                       | ((preference.Stored ?? type.DefaultEnabled) & type.Supported & ~preference.Available & ~type.Mandatory);

            var channels = (posted & preference.Available) | kept;
            var current = (preference.Effective & preference.Available) | kept;

            // unchanged settings are not stored: they keep following the defaults (e.g. the settings for the forum notifications)
            if (channels != current)
            {
                var result = await this.Get<ISubscriptionService>().SetPreferenceAsync(actor, key, channels);

                if (this.NotifyIfFailed(result))
                {
                    return;
                }
            }
        }

        await this.BindPreferencesAsync();

        this.PageBoardContext.Notify(this.GetText("SAVED_NOTIFICATION_SETTING"), MessageTypes.success);
    }

    /// <summary>
    /// The on post unsubscribe forums.
    /// </summary>
    /// <param name="forums">
    /// The forums.
    /// </param>
    /// <param name="topics">
    /// The topics.
    /// </param>
    public async Task<IActionResult> OnPostUnsubscribeForumsAsync(int forums = 0, int topics = 0)
    {
        var items = (this.Input.Forums ?? []).Where(x => x.Selected).Select(x => x.ID).ToList();

        if (items.Count != 0)
        {
            // only own subscriptions (the ids are sent by the client)
            var deleted = (await this.Get<ISubscriptionService>().UnwatchForumsAsync(this.Get<ICurrentForumUser>(), items)).Value;

            // the forums were removed without a message
            this.PageBoardContext.SessionNotify(this.GetTextFormatted("UNSUBSCRIBED", deleted), MessageTypes.success);
        }
        else
        {
            this.PageBoardContext.SessionNotify(this.GetText("WARN_SELECTFORUMS"), MessageTypes.warning);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Profile_Subscriptions);
    }

    /// <summary>
    /// The on post unsubscribe topics.
    /// </summary>
    /// <param name="forums">
    /// The forums.
    /// </param>
    /// <param name="topics">
    /// The topics.
    /// </param>
    public async Task<IActionResult> OnPostUnsubscribeTopicsAsync(int forums = 0, int topics = 0)
    {
        var items = (this.Input.Topics ?? []).Where(x => x.Selected).Select(x => x.ID).ToList();

        if (items.Count != 0)
        {
            // only own subscriptions (the ids are sent by the client)
            var deleted = (await this.Get<ISubscriptionService>().UnwatchTopicsAsync(this.Get<ICurrentForumUser>(), items)).Value;

            // the topics were removed without a message
            this.PageBoardContext.SessionNotify(this.GetTextFormatted("UNSUBSCRIBED", deleted), MessageTypes.success);
        }
        else
        {
            this.PageBoardContext.SessionNotify(this.GetText("WARN_SELECTTOPICS"), MessageTypes.warning);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Profile_Subscriptions);
    }

    /// <summary>
    /// Gets the selected notification type, the value is sent by the client: a value that is not
    /// in the list keeps the current setting of the user.
    /// </summary>
    /// <returns>The notification type.</returns>
    private UserNotificationSetting GetSelectedNotificationType()
    {
        var selectedValue =
            int.TryParse(this.Input.NotificationType, out var value)
            && Enum.IsDefined(typeof(UserNotificationSetting), value)
                ? (UserNotificationSetting)value
                : this.PageBoardContext.PageUser.NotificationSetting;

        this.Input.NotificationType = selectedValue.ToInt().ToString();

        return selectedValue;
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private async Task BindDataAsync()
    {
        this.PageSizeForums = new SelectList(
            StaticDataHelper.PageEntries(),
            nameof(SelectListItem.Value),
            nameof(SelectListItem.Text));

        this.PageSizeTopics = new SelectList(
            StaticDataHelper.PageEntries(),
            nameof(SelectListItem.Value),
            nameof(SelectListItem.Text));

        this.NotificationTypes = [];

        var items = EnumHelper.EnumToDictionary<UserNotificationSetting>();

        items.ForEach(x => this.NotificationTypes.Add(new SelectListItem(this.GetText(x.Value), x.Key.ToString())));

        this.ApplicationServerKey = this.Get<VapidConfiguration>().PublicKey;

        if (this.Get<VapidConfiguration>().IsPwaEnabled())
        {
            this.DeviceSubscriptions = await this.Get<ISubscriptionService>().GetDeviceSubscriptionsAsync(this.Get<ICurrentForumUser>());
        }

        await this.BindPreferencesAsync();
    }

    /// <summary>
    /// Binds the notification settings: the types the user can choose a channel of, the types of the moderators only
    /// for moderators.
    /// </summary>
    private async Task BindPreferencesAsync()
    {
        var preferences = await this.Get<ISubscriptionService>().GetPreferencesAsync(this.Get<ICurrentForumUser>());

        var moderator = this.PageBoardContext.IsAdmin || this.PageBoardContext.IsModeratorInAnyForum;

        var shown = preferences.Where(
            p => p.Available != NotificationChannels.None
                 && (moderator || p.Type.Category != CoreNotificationTypes.ModerationCategory)
                 && (p.Type.Key != NotificationTypeKeys.AchievementUnlocked
                     || this.PageBoardContext.BoardSettings.EnableAchievements)).ToList();

        // the channels of the forum and of the extensions
        var columns = shown.Aggregate(NotificationChannels.None, (all, p) => all | p.Available | p.Type.Mandatory);

        this.PreferenceChannels =
        [
            .. this.Get<IEnumerable<INotificationChannel>>().Select(c => c.Channel).Where(c => columns.HasFlag(c))
                .Distinct().OrderBy(c => (int)c)
        ];

        this.Preferences = [.. shown.GroupBy(p => p.Type.Category ?? string.Empty)];
    }

    /// <summary>
    /// The update subscribe UI.
    /// </summary>
    /// <param name="selectedValue">
    /// The selected value.
    /// </param>
    private void UpdateSubscribeUi(UserNotificationSetting selectedValue)
    {
        var showSubscribe = selectedValue is not UserNotificationSetting.NoNotification;

        this.Input.ShowSubscribeList = showSubscribe;
    }

    /// <summary>
    /// The bind data forums.
    /// </summary>
    /// <param name="pageIndex">
    /// The page Index.
    /// </param>
    private async Task BindDataForumsAsync(int pageIndex)
    {
        if (pageIndex > 0)
        {
            pageIndex--;
        }

        var (list, count) = await this.Get<ISubscriptionService>().GetWatchedForumsAsync(
            this.Get<ICurrentForumUser>(),
            pageIndex,
            this.SizeForums);

        this.ClearPostedList("Input.Forums");

        this.ForumCount = count;

        if (list is null)
        {
            return;
        }

        this.Input.Forums = list;
    }

    /// <summary>
    /// The bind data topics.
    /// </summary>
    /// <param name="pageIndex">
    /// The page Index.
    /// </param>
    private async Task BindDataTopicsAsync(int pageIndex)
    {
        if (pageIndex > 0)
        {
            pageIndex--;
        }

        var (list, count) = await this.Get<ISubscriptionService>().GetWatchedTopicsAsync(
            this.Get<ICurrentForumUser>(),
            pageIndex,
            this.SizeTopics);

        this.ClearPostedList("Input.Topics");

        this.TopicCount = count;

        if (list is null)
        {
            return;
        }

        this.Input.Topics = list;
    }
}