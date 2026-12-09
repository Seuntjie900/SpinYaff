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
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;
using SpinYaff.Types.Objects;

/// <summary>
/// Sends the notifications: resolves the recipients, the channels of each recipient, and delivers through the
/// channels.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class NotificationService(IServiceLocator serviceLocator) : INotificationService, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public async Task<NotificationResult> SendAsync(NotificationRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var type = this.Get<INotificationTypeRegistry>().Get(request.TypeKey)
                   ?? throw new ArgumentException($"The notification type '{request.TypeKey}' is not registered.", nameof(request));

        if (request.Payload is not null && type.PayloadType is not null && !type.PayloadType.IsInstanceOfType(request.Payload))
        {
            throw new ArgumentException(
                $"The payload of the notification type '{type.Key}' must be a {type.PayloadType.Name}.",
                nameof(request));
        }

        var data = request.Payload is null
                       ? null
                       : JsonSerializer.Serialize(request.Payload, type.PayloadType ?? request.Payload.GetType(), JsonDefaults.Default);

        var recipients = await this.ResolveRecipientsAsync(request, type, ct);

        // the channels of each recipient
        var registered = this.GetChannels();
        var byChannel = registered.ToDictionary(c => c, _ => new List<NotificationDelivery>());

        var preferences = this.Get<INotificationPreferenceService>();
        var stored = await preferences.GetStoredChannelsAsync(
                         [.. recipients.Where(r => r.User is not null).Select(r => r.User.ID)],
                         type.Key);

        foreach (var recipient in recipients)
        {
            // an e-mail address without a user only gets the e-mail
            NotificationChannels channels;

            if (recipient.User is null)
            {
                channels = type.Supported & NotificationChannels.Email;
            }
            else
            {
                NotificationChannels? choice = stored.TryGetValue(recipient.User.ID, out var value) ? value : null;
                channels = preferences.Resolve(recipient.User, type, choice);
            }

            // the channels of the forum and of the extensions
            foreach (var channel in registered.Where(c => channels.HasFlag(c.Channel)))
            {
                byChannel[channel].Add(new NotificationDelivery(type, request, recipient, data));
            }
        }

        var delivered = new Dictionary<NotificationChannels, int>();
        var failures = 0;

        foreach (var channel in registered)
        {
            var deliveries = byChannel[channel];

            if (deliveries.Count == 0)
            {
                continue;
            }

            try
            {
                delivered[channel.Channel] = await channel.DeliverAsync(deliveries, ct);
            }
            catch (Exception x) when (x is not OperationCanceledException && !request.ThrowOnFailure)
            {
                // a channel must not fail the action the notification is sent for
                failures++;
                this.Get<ILogger<NotificationService>>().Error(x, $"{type.Key} Notification Error ({channel.Channel})");
            }
        }

        return new NotificationResult { Recipients = recipients.Count, Delivered = delivered, Failures = failures };
    }

    /// <inheritdoc />
    public Task<int> MarkReadAsync(int userId, EntityRef entity)
    {
        return this.GetRepository<Activity>().MarkReadByEntityAsync(userId, entity);
    }

    /// <summary>
    /// The channels in the order they deliver (the notification list first, it shows up at once).
    /// </summary>
    /// <returns>The channels.</returns>
    private List<INotificationChannel> GetChannels()
    {
        return [.. this.Get<IEnumerable<INotificationChannel>>().OrderBy(c => (int)c.Channel)];
    }

    /// <summary>
    /// Resolves the recipients: each user once, without the excluded user; for the types of extensions without the
    /// users who should not get it.
    /// </summary>
    private async Task<List<NotificationRecipient>> ResolveRecipientsAsync(
        NotificationRequest request,
        NotificationType type,
        CancellationToken ct)
    {
        var userIds = new List<int>();
        var emails = new List<RecipientSpec.EmailSpec>();

        await this.CollectAsync(request.Recipients, userIds, emails, ct);

        var ids = userIds.Distinct().Where(id => id != request.ExcludeUserId).ToList();

        var users = ids.Count == 0 ? [] : await this.GetRepository<User>().GetAsync(u => ids.Contains(u.ID), ct);

        if (type.FilterRecipients)
        {
            var now = DateTime.UtcNow;

            users.RemoveAll(
                u => !u.UserFlags.IsApproved || u.UserFlags.IsDeleted || u.UserFlags.IsGuest
                     || (u.Suspended.HasValue && u.Suspended.Value > now));

            if (request.FromUserId.HasValue && users.Count > 0)
            {
                var userList = users.ConvertAll(u => u.ID);
                var fromUserId = request.FromUserId.Value;

                var ignoring = (await this.GetRepository<IgnoreUser>()
                                    .GetAsync(i => i.IgnoredUserID == fromUserId && userList.Contains(i.UserID), ct))
                    .Select(i => i.UserID).ToHashSet();

                users.RemoveAll(u => ignoring.Contains(u.ID));
            }
        }

        // in the order of the spec
        var order = ids.Select((id, index) => (id, index)).ToDictionary(x => x.id, x => x.index);

        var recipients = users.OrderBy(u => order[u.ID]).Select(
            u => new NotificationRecipient
                     {
                         User = u,
                         Email = u.Email,
                         Name = u.Name,
                         DisplayName = u.DisplayOrUserName(),
                         LanguageFile = UserHelper.GetUserLanguageFile(u)
                     }).ToList();

        recipients.AddRange(
            emails.Where(e => e.Address.IsSet()).DistinctBy(e => e.Address.Trim(), StringComparer.OrdinalIgnoreCase).Select(
                e => new NotificationRecipient
                         {
                             Email = e.Address.Trim(), Name = e.Name, DisplayName = e.Name, LanguageFile = e.LanguageFile
                         }));

        return recipients;
    }

    /// <summary>
    /// Collects the users and e-mail addresses of a spec.
    /// </summary>
    private async Task CollectAsync(
        RecipientSpec spec,
        List<int> userIds,
        List<RecipientSpec.EmailSpec> emails,
        CancellationToken ct)
    {
        switch (spec)
        {
            case null:
                return;
            case RecipientSpec.UsersSpec users:
                userIds.AddRange(users.UserIds);
                return;
            case RecipientSpec.EmailSpec email:
                emails.Add(email);
                return;
            case RecipientSpec.UnionSpec union:
                foreach (var part in union.Specs)
                {
                    await this.CollectAsync(part, userIds, emails, ct);
                }

                return;
        }

        var key = spec is RecipientSpec.CustomSpec custom ? custom.ResolverKey : spec.GetType().Name;

        var resolver = this.Get<IEnumerable<IRecipientResolver>>()
                           .FirstOrDefault(r => string.Equals(r.Key, key, StringComparison.OrdinalIgnoreCase))
                       ?? throw new ArgumentException($"No recipient resolver for '{key}'.", nameof(spec));

        userIds.AddRange(await resolver.ResolveAsync(spec, ct));
    }
}
