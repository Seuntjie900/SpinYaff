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

namespace SpinYaff.Tests.Extensibility;

using System.Threading;
using System.Threading.Tasks;

using Autofac;
using Autofac.Extensions.DependencyInjection;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using MimeKit;

using SpinYaff.Core.Extensibility;
using SpinYaff.Core.Modules;
using SpinYaff.Core.Services;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Objects;

/// <summary>
/// A mail provider of the host (<see cref="MailSenderServiceCollectionExtensions.AddForumMailSender{T}"/>) replaces
/// the SMTP sender, which is only the default of the services module.
/// </summary>
[TestFixture]
public class MailSenderRegistrationTests
{
    [Test]
    public void Without_A_Provider_The_Mails_Are_Sent_With_Smtp()
    {
        using var container = Build(new ServiceCollection());

        container.Resolve<IMailSender>().Should().BeOfType<SmtpMailSender>();
    }

    [Test]
    public void A_Provider_Of_The_Host_Replaces_Smtp()
    {
        using var container = Build(new ServiceCollection().AddForumMailSender<ApiMailSender>());

        var sender = container.Resolve<IMailSender>();

        sender.Should().BeOfType<ApiMailSender>();
        container.Resolve<IMailSender>().Should().BeSameAs(sender, "the provider is a single instance");
    }

    [Test]
    public void The_Last_Provider_Wins()
    {
        var provider = new ApiMailSender();

        using var container = Build(
            new ServiceCollection().AddForumMailSender<ApiMailSender>().AddForumMailSender(_ => provider));

        container.Resolve<IMailSender>().Should().BeSameAs(provider);
    }

    /// <summary>
    /// Builds the container like the host: the services of Microsoft DI first, then the modules of the forum.
    /// </summary>
    private static IContainer Build(IServiceCollection services)
    {
        services.AddSingleton(Options.Create(new MailConfiguration()));

        var builder = new AutofacServiceProviderFactory().CreateBuilder(services);

        builder.RegisterModule(new ServicesModule());

        return builder.Build();
    }

    private sealed class ApiMailSender : IMailSender
    {
        public DateTimeOffset? PausedUntil => null;

        public async Task SendAsync(
            IReadOnlyList<MimeMessage> messages,
            Func<int, MailSendResult, Task> onResult,
            CancellationToken cancellationToken = default)
        {
            for (var i = 0; i < messages.Count; i++)
            {
                await onResult(i, new MailSendResult(MailSendOutcome.Sent));
            }
        }
    }
}
