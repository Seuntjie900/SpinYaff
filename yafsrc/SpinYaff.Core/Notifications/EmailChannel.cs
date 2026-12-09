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

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using MimeKit;

using SpinYaff.Types.Attributes;
using SpinYaff.Types.Notifications;

/// <summary>
/// The e-mails: the template of the type in the language of each recipient, sent together (one connection).
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class EmailChannel(IServiceLocator serviceLocator) : INotificationChannel, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public NotificationChannels Channel => NotificationChannels.Email;

    /// <summary>
    /// Gets the subject of the e-mail (and of the default push notification) in the language of the recipient.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    /// <param name="delivery">The delivery.</param>
    /// <returns>The subject.</returns>
    public static string GetSubject(IServiceLocator serviceLocator, NotificationDelivery delivery)
    {
        var type = delivery.Type;
        var boardName = serviceLocator.Get<BoardSettings>().Name;
        var tag = delivery.Request.EmailSubjectTag ?? type.EmailSubjectTag;

        if (tag.IsNotSet())
        {
            return boardName;
        }

        var page = type.EmailSubjectPage ?? type.TextPage;
        var language = delivery.Recipient.LanguageFile;

        var text = language.IsSet()
                       ? serviceLocator.Get<ILocalization>().GetText(page, tag, language)
                       : serviceLocator.Get<ILocalization>().GetText(page, tag);

        return string.Format(text, boardName);
    }

    /// <inheritdoc />
    public async Task<int> DeliverAsync(IReadOnlyList<NotificationDelivery> deliveries, CancellationToken ct)
    {
        var boardSettings = this.Get<BoardSettings>();
        var messages = new List<MimeMessage>();

        foreach (var delivery in deliveries)
        {
            var template = delivery.Request.EmailTemplate ?? delivery.Type.EmailTemplate;

            // a stored address that is no mail address (e.g. of an imported user) gets no mail
            if (template.IsNotSet() || delivery.Recipient.Email.IsNotSet()
                                    || !MailboxAddress.TryParse(delivery.Recipient.Email, out var toAddress))
            {
                continue;
            }

            // the name of an address without a user is kept (e.g. "Admin <admin@example.com>")
            if (delivery.Recipient.DisplayName.IsSet())
            {
                toAddress.Name = delivery.Recipient.DisplayName;
            }

            var email = new TemplateEmail(template) { TemplateLanguageFile = delivery.Recipient.LanguageFile };

            foreach (var param in delivery.Request.TemplateParams)
            {
                email.TemplateParams[param.Key] = param.Value;
            }

            email.TemplateParams.TryAdd(
                "{user}",
                delivery.Request.EmailUserName ? delivery.Recipient.Name : delivery.Recipient.DisplayName);

            // as the mails of the forum before: the forum address with the name of the board
            var fromAddress = MailboxAddress.Parse(boardSettings.ForumEmail);
            fromAddress.Name = boardSettings.Name;

            messages.Add(await email.CreateEmailAsync(fromAddress, toAddress, GetSubject(this.ServiceLocator, delivery)));
        }

        if (messages.Count == 0)
        {
            return 0;
        }

        try
        {
            await this.Get<IMailService>().SendAllAsync(messages);
        }
        catch (MailThrottledException) when (!deliveries[0].Request.ThrowOnFailure)
        {
            // the mail service wrote one warning to the event log when the mail server throttled the sending
            return 0;
        }

        return messages.Count;
    }
}
