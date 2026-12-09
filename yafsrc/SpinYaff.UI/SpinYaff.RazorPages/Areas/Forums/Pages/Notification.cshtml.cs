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

using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Primitives;

using Types.Models;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Notifications;
using SpinYaff.Types.Notifications;

/// <summary>
/// The notifications of the user.
/// </summary>
public class NotificationModel : ForumPageRegistered
{
    /// <summary>
    /// The names of the filters before the notification types (they still work in links): the type of each.
    /// </summary>
    private static readonly Dictionary<string, string> LegacyFilterNames = new(StringComparer.OrdinalIgnoreCase)
        {
            ["WasMentioned"] = NotificationTypeKeys.Mention,
            ["WasQuoted"] = NotificationTypeKeys.Quote,
            ["ReceivedThanks"] = NotificationTypeKeys.ThanksReceived,
            ["WatchForumReply"] = NotificationTypeKeys.WatchForumReply,
            ["WatchTopicReply"] = NotificationTypeKeys.WatchTopicReply,
            ["BecomeFriends"] = NotificationTypeKeys.BecameFriends,
            ["UnlockedAchievement"] = NotificationTypeKeys.AchievementUnlocked
        };

    /// <summary>
    ///   Initializes a new instance of the <see cref = "NotificationModel" /> class.
    /// </summary>
    public NotificationModel()
        : base("NOTIFICATION", ForumPages.Notification)
    {
    }

    /// <summary>
    /// Gets or sets the notifications.
    /// </summary>
    public List<Tuple<Activity, User, Topic>> Notifications { get; set; }

    /// <summary>
    /// Gets or sets the filters: the notification types of the list, by category.
    /// </summary>
    public List<IGrouping<string, NotificationType>> FilterTypes { get; set; }

    /// <summary>
    /// Gets or sets the types the user does not want to see.
    /// </summary>
    public HashSet<string> HiddenTypes { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets or sets the number of the unread notifications (all, not only the filtered).
    /// </summary>
    public int UnreadCount { get; set; }

    /// <summary>
    /// The name of the filter (checkbox) of a type.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The name.</returns>
    public static string FilterName(NotificationType type)
    {
        return $"Filters[{type.Key}]";
    }

    /// <summary>
    /// The id of the filter (checkbox) of a type.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The id.</returns>
    public static string FilterId(NotificationType type)
    {
        return $"filter_{Regex.Replace(type.Key, "[^A-Za-z0-9]", "_", RegexOptions.None, TimeSpan.FromMilliseconds(100))}";
    }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(
            this.PageBoardContext.PageUser.DisplayOrUserName(),
            this.Get<ILinkBuilder>().GetLink(ForumPages.MyAccount));
        this.PageBoardContext.PageLinks.AddLink(this.GetText("NOTIFICATION", "TITLE"), string.Empty);
    }

    /// <summary>
    /// The on get.
    /// </summary>
    public void OnGet()
    {
        this.BindData(this.ReadHiddenTypes());
    }

    /// <summary>
    /// Called when [post update].
    /// </summary>
    public void OnPost()
    {
        this.BindData(this.ReadHiddenTypes());
    }

    /// <summary>
    /// Mark all Activity as read
    /// </summary>
    public void OnPostMarkAll()
    {
        this.Get<IUserNotificationService>().MarkAllRead(this.Get<ICurrentForumUser>());

        this.BindData(this.ReadHiddenTypes());
    }

    /// <summary>
    /// Reset Filter
    /// </summary>
    public void OnPostReset()
    {
        // Clear stale posted checkbox values so the reset state below is what gets rendered.
        this.ModelState.Clear();

        this.BindData([]);
    }

    /// <summary>
    /// Marks the notifications of a message as read.
    /// </summary>
    /// <param name="id">The message id.</param>
    public void OnPostMarkRead(int id)
    {
        this.Get<IUserNotificationService>().MarkRead(this.Get<ICurrentForumUser>(), id);

        this.BindData(this.ReadHiddenTypes());
    }

    /// <summary>
    /// Marks the notification of an unlocked achievement as read.
    /// </summary>
    /// <param name="id">The achievement id.</param>
    public void OnPostMarkAchievementRead(int id)
    {
        this.Get<IUserNotificationService>().MarkAchievementRead(this.Get<ICurrentForumUser>(), id);

        this.BindData(this.ReadHiddenTypes());
    }

    /// <summary>
    /// Marks a notification as read by its id (the notification types without activity flags, e.g. of extensions).
    /// </summary>
    /// <param name="id">The notification id.</param>
    public async Task OnPostMarkNotificationReadAsync(int id)
    {
        await this.Get<IUserNotificationService>().MarkNotificationReadAsync(this.Get<ICurrentForumUser>(), id);

        this.BindData(this.ReadHiddenTypes());
    }

    /// <summary>
    /// Loads more Notifications for infinite scrolling, also used to (re-)apply the filter checkboxes via AJAX.
    /// The filters are the query values <c>Filters[type key]</c> (and the names before the notification types,
    /// e.g. <c>wasMentioned</c>).
    /// </summary>
    /// <param name="pageIndex">
    /// The zero-based page index to load ("page" is the route value of the razor page).
    /// </param>
    /// <param name="size">
    /// The page size to load.
    /// </param>
    public IActionResult OnGetLoadMoreNotifications(int pageIndex, int size)
    {
        // the values come from the client (the page offers at most 50 entries)
        // "page" is the route value of the razor page (its path), the query value of the page index is "pageIndex"
        var page = Math.Max(pageIndex, 0);
        size = Math.Clamp(size, 1, 100);

        var stream = this.GetFilteredNotifications(this.ReadHiddenTypes());

        var paged = stream.Skip(page * size).Take(size).ToList();

        return new PartialViewResult
        {
            ViewName = "_NotificationListItems",
            ViewData = new ViewDataDictionary<List<Tuple<Activity, User, Topic>>>(this.ViewData, paged)
        };
    }

    /// <summary>
    /// The notification types of the filters: the types shown in the notification list.
    /// </summary>
    /// <returns>The types.</returns>
    private List<NotificationType> GetListTypes()
    {
        return
        [
            .. this.Get<INotificationTypeRegistry>().All.Where(
                t => t.Supported.HasFlag(NotificationChannels.InApp)
                     && (t.Key != NotificationTypeKeys.AchievementUnlocked
                         || this.PageBoardContext.BoardSettings.EnableAchievements))
        ];
    }

    /// <summary>
    /// Reads the filters of the request (query or form): the types the user does not want to see.
    /// </summary>
    /// <returns>The type keys.</returns>
    private HashSet<string> ReadHiddenTypes()
    {
        var hidden = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var type in this.GetListTypes())
        {
            var value = this.GetRequestValue(FilterName(type));

            if (StringValues.IsNullOrEmpty(value))
            {
                var legacyName = LegacyFilterNames.FirstOrDefault(n => n.Value == type.Key).Key;

                value = legacyName is null ? StringValues.Empty : this.GetRequestValue(legacyName);
            }

            // a checkbox and its hidden field: the first value
            if (!StringValues.IsNullOrEmpty(value) && bool.TryParse(value[0], out var shown) && !shown)
            {
                hidden.Add(type.Key);
            }
        }

        return hidden;
    }

    /// <summary>
    /// Gets a value of the query or of the form.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The values.</returns>
    private StringValues GetRequestValue(string name)
    {
        var request = this.Request;

        if (request is null)
        {
            return StringValues.Empty;
        }

        if (request.HasFormContentType && request.Form.TryGetValue(name, out var formValue))
        {
            return formValue;
        }

        return request.Query.TryGetValue(name, out var queryValue) ? queryValue : StringValues.Empty;
    }

    /// <summary>
    /// Gets the current user's notifications without the types the user does not want to see.
    /// </summary>
    /// <param name="hiddenTypes">The types the user does not want to see.</param>
    /// <returns>The notifications.</returns>
    private List<Tuple<Activity, User, Topic>> GetFilteredNotifications(HashSet<string> hiddenTypes)
    {
        var stream = this.Get<IUserNotificationService>().GetNotifications(this.Get<ICurrentForumUser>());
        var registry = this.Get<INotificationTypeRegistry>();
        var enableAchievements = this.PageBoardContext.BoardSettings.EnableAchievements;

        stream.RemoveAll(
            a =>
            {
                var flags = a.Item1.ActivityFlags;

                if (flags.GivenThanks || (flags.UnlockedAchievement && !enableAchievements))
                {
                    return true;
                }

                var key = ActivityTypeResolver.GetTypeKey(a.Item1);

                // the notifications of a type that is not registered (anymore, e.g. of a removed extension)
                if (a.Item1.Flags == 0 && (key is null || registry.Get(key) is null))
                {
                    return true;
                }

                return key is not null && hiddenTypes.Contains(key);
            });

        return stream;
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    /// <param name="hiddenTypes">The types the user does not want to see.</param>
    private void BindData(HashSet<string> hiddenTypes)
    {
        this.HiddenTypes = hiddenTypes;

        this.FilterTypes = [.. this.GetListTypes().GroupBy(t => t.Category ?? string.Empty)];

        var all = this.GetFilteredNotifications([]);

        this.UnreadCount = all.Count(a => a.Item1.Notification);

        var stream = hiddenTypes.Count == 0 ? all : this.GetFilteredNotifications(hiddenTypes);

        this.Notifications =
        [
            .. stream
                .Skip(this.PageBoardContext.PageIndex * this.Size).Take(this.Size)
        ];
    }
}
