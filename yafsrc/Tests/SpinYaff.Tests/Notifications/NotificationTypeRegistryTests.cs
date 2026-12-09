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

namespace SpinYaff.Tests.Notifications;

using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.Extensions.DependencyInjection;

using SpinYaff.Core.Extensibility;
using SpinYaff.Core.Notifications;
using SpinYaff.Types.Notifications;

/// <summary>
/// The registry of the notification types (40-01).
/// </summary>
[TestFixture]
[NonParallelizable]
public class NotificationTypeRegistryTests
{
    [SetUp]
    public void SetUp()
    {
        ForumExtensionRegistry.Default.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        ForumExtensionRegistry.Default.Clear();
    }

    [Test]
    [Description("The forum's types are registered, with unique keys; the activity stream entries are no types")]
    public void Core_Types_Test()
    {
        var registry = new NotificationTypeRegistry([new CoreNotificationTypes()]);

        registry.All.Select(t => t.Key).Should().OnlyHaveUniqueItems();

        registry.Get(NotificationTypeKeys.Mention).Icon.Should().Be("at");
        registry.Get("forum.mention").Should().BeSameAs(registry.Get(NotificationTypeKeys.Mention), "the case is ignored");
        registry.Get(NotificationTypeKeys.WatchTopicReply).Supported.Should()
            .Be(NotificationChannels.InApp | NotificationChannels.Email | NotificationChannels.Push);
        registry.Get(NotificationTypeKeys.PasswordReset).Mandatory.Should().Be(NotificationChannels.Email);
        registry.Get(NotificationTypeKeys.BecameFriends).CountsAsAlert.Should().BeFalse("new friends are stored as read today");

        registry.Get(NotificationTypeKeys.TopicCreated).Should().BeNull("the activity stream is no notification");
        registry.Get(NotificationTypeKeys.ThanksGiven).Should().BeNull();
        registry.Get("Unknown.Type").Should().BeNull();
        registry.Get(null).Should().BeNull();

        foreach (var type in registry.All)
        {
            type.Category.Should().NotBeNullOrEmpty(type.Key);
            type.TitleTag.Should().NotBeNullOrEmpty(type.Key);
            (type.DefaultEnabled & ~type.Supported).Should().Be(NotificationChannels.None, type.Key);
        }
    }

    [Test]
    [Description("A key that is registered already, or default channels that are not supported, fail")]
    public void Invalid_Types_Test()
    {
        var registry = new NotificationTypeRegistry([new CoreNotificationTypes()]);

        var duplicate = () => registry.Register(new NotificationType { Key = "Forum.MENTION", Category = "X" });
        duplicate.Should().Throw<InvalidOperationException>();

        var noKey = () => registry.Register(new NotificationType { Category = "X" });
        noKey.Should().Throw<ArgumentException>();

        var unsupported = () => registry.Register(
            new NotificationType
                {
                    Key = "Test.Unsupported",
                    Supported = NotificationChannels.InApp,
                    DefaultEnabled = NotificationChannels.Email
                });
        unsupported.Should().Throw<ArgumentException>();

        registry.Get("Test.Unsupported").Should().BeNull();
    }

    [Test]
    [Description("An extension adds types with AddNotificationTypes; they come after the types of the forum")]
    public void Extension_Types_Test()
    {
        var services = new ServiceCollection();

        services.AddForumExtension<NotificationSampleExtension>();

        using var provider = services.BuildServiceProvider();

        var providers = provider.GetServices<INotificationTypeProvider>().ToList();
        providers.Should().ContainSingle();

        // the extension's provider first: the registry still puts the forum's types first
        var registry = new NotificationTypeRegistry([.. providers, new CoreNotificationTypes()]);

        registry.All.First().Key.Should().Be(NotificationTypeKeys.Mention);
        registry.All.Last().Key.Should().Be("NotificationSample.Approved");
        registry.Get("NotificationSample.Pending").Supported.Should().Be(NotificationChannels.InApp | NotificationChannels.Email);

        ForumExtensionRegistry.Default.Assemblies.Should().Contain(typeof(NotificationSampleProvider).Assembly);
    }

    /// <summary>
    /// An extension with notification types.
    /// </summary>
    private sealed class NotificationSampleExtension : IForumExtension
    {
        public string Name => "NotificationSample";

        public Version Version => new(1, 0);

        public void ConfigureForum(IForumExtensionBuilder forum)
        {
            forum.AddNotificationTypes(
                    new NotificationType
                        {
                            Key = "NotificationSample.Pending",
                            Category = "NotificationSample",
                            Supported = NotificationChannels.InApp | NotificationChannels.Email,
                            DefaultEnabled = NotificationChannels.InApp,
                            TitleTag = "PENDING"
                        },
                    new NotificationType
                        {
                            Key = "NotificationSample.Approved",
                            Category = "NotificationSample",
                            Supported = NotificationChannels.InApp,
                            DefaultEnabled = NotificationChannels.InApp,
                            TitleTag = "APPROVED"
                        })
                .AddNotificationTypes<NotificationSampleProvider>();
        }
    }

    /// <summary>
    /// A provider (found by the scan of the assemblies in the forum; not registered in this test).
    /// </summary>
    private sealed class NotificationSampleProvider : INotificationTypeProvider
    {
        public IEnumerable<NotificationType> GetTypes() => [];
    }
}
