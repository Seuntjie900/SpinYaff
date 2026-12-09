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

namespace SpinYaff.Core.Notifications;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;

/// <summary>
/// Shows the notifications of the registered types: with the renderer of the type, or the
/// <see cref="NotificationType.InboxTextTag"/> with the user and the <c>Title</c> of the payload, linked to the
/// <see cref="Activity.Url"/>.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class NotificationRenderService(IServiceLocator serviceLocator) : INotificationRenderService, IHaveServiceLocator
{
    /// <summary>
    /// The icon of a type without one.
    /// </summary>
    private const string DefaultIcon = "bell";

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public async Task<RenderedNotification> RenderAsync(
        Activity notification,
        NotificationView view,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(notification);

        var type = notification.TypeKey.IsSet() ? this.Get<INotificationTypeRegistry>().Get(notification.TypeKey) : null;

        if (type is null)
        {
            return null;
        }

        var renderer = this.GetRenderer(type);

        if (renderer is null)
        {
            return this.RenderDefault(notification, type, view);
        }

        var rendered = await renderer.RenderAsync(notification, type, view, ct);

        if (rendered is null)
        {
            return null;
        }

        var icon = rendered.Icon.IsSet() ? rendered.Icon : type.Icon;

        return rendered with { Icon = icon.IsSet() ? icon : DefaultIcon, Url = GetSafeUrl(rendered.Url) };
    }

    /// <summary>
    /// Gets the link if it is a link of the forum or a web address (not e.g. a <c>javascript:</c> link).
    /// </summary>
    /// <param name="url">The link.</param>
    /// <returns>The link, null if it is not set or not allowed.</returns>
    public static string GetSafeUrl(string url)
    {
        if (url.IsNotSet())
        {
            return null;
        }

        url = url.Trim();

        // a link of the forum, but not to another host (//host or /\host)
        if (url.StartsWith('/'))
        {
            return url.Length > 1 && (url[1] == '/' || url[1] == '\\') ? null : url;
        }

        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
                   ? url
                   : null;
    }

    /// <summary>
    /// The default: the text of the type with the user (<c>{0}</c>) and the title of the payload (<c>{1}</c>).
    /// </summary>
    /// <param name="notification">The notification.</param>
    /// <param name="type">The type.</param>
    /// <param name="view">Where the notification is shown.</param>
    /// <returns>The notification.</returns>
    private RenderedNotification RenderDefault(Activity notification, NotificationType type, NotificationView view)
    {
        var url = GetSafeUrl(notification.Url);

        // the texts are html, the names and titles are user input
        var user = string.Empty;

        if (notification.FromUserID.HasValue)
        {
            var name = this.Get<IUserDisplayName>().GetNameById(notification.FromUserID.Value);

            user = view == NotificationView.List
                       ? $"<a href=\"{WebUtility.HtmlEncode(this.Get<ILinkBuilder>().GetUserProfileLink(notification.FromUserID.Value, name))}\">{WebUtility.HtmlEncode(name)}</a>"
                       : $"<span class=\"fw-semibold\">{WebUtility.HtmlEncode(name)}</span>";
        }

        var titleText = PushChannel.GetTitle(notification.Data);
        var title = string.Empty;

        if (titleText.IsSet())
        {
            title = view == NotificationView.List && url is not null
                        ? $"<a href=\"{WebUtility.HtmlEncode(url)}\">{WebUtility.HtmlEncode(titleText)}</a>"
                        : $"<span class=\"fw-semibold\">{WebUtility.HtmlEncode(titleText)}</span>";
        }

        var localization = this.Get<ILocalization>();
        var typeName = localization.GetText(type.TextPage, type.TitleTag);

        string html;

        if (type.InboxTextTag.IsSet())
        {
            try
            {
                html = string.Format(localization.GetText(type.TextPage, type.InboxTextTag), user, title);
            }
            catch (FormatException)
            {
                // a text of an extension with other placeholders
                html = Join(WebUtility.HtmlEncode(typeName), title);
            }
        }
        else
        {
            html = Join(WebUtility.HtmlEncode(typeName), title);
        }

        return new RenderedNotification(type.Icon.IsSet() ? type.Icon : DefaultIcon, html, url);
    }

    /// <summary>
    /// The name of the type and the title.
    /// </summary>
    private static string Join(string typeName, string title)
    {
        return title.IsSet() ? $"{typeName}: {title}" : typeName;
    }

    /// <summary>
    /// Gets the renderer of the type: a service of the forum, null for the default.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The renderer.</returns>
    private INotificationRenderer GetRenderer(NotificationType type)
    {
        if (type.RendererType is null)
        {
            return null;
        }

        var renderer = this.Get<IEnumerable<INotificationRenderer>>().FirstOrDefault(r => r.GetType() == type.RendererType);

        if (renderer is not null)
        {
            return renderer;
        }

        return this.ServiceLocator.TryGet(type.RendererType, out var instance) ? instance as INotificationRenderer : null;
    }
}
