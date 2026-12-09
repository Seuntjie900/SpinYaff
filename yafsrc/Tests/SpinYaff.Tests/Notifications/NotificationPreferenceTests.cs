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

using System.Linq;
using System.Threading.Tasks;

using Autofac;


using SpinYaff.Core.Model;
using SpinYaff.Core.Notifications;
using SpinYaff.Core.Services.Profiles;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Notifications;
using SpinYaff.Types.Objects;

/// <summary>
/// The channels per user and notification type (40-03).
/// </summary>
public class NotificationPreferenceTests : ServiceTestBase
{
    private const NotificationChannels All = NotificationChannels.InApp | NotificationChannels.Email | NotificationChannels.Push;

    private VapidConfiguration vapid;

    private NotificationTypeRegistry registry;

    private INotificationPreferenceService Preferences => this.Resolve<INotificationPreferenceService>();

    private NotificationType Watch => this.registry.Get(NotificationTypeKeys.WatchTopicReply);

    private NotificationType Custom => this.registry.Get("Test.Custom");

    protected override void RegisterServices(ContainerBuilder builder)
    {
        this.vapid = new VapidConfiguration { PublicKey = "public", PrivateKey = "private" };
        this.registry = new NotificationTypeRegistry([new CoreNotificationTypes()]);
        this.registry.Register(
            new NotificationType
                {
                    Key = "Test.Custom",
                    Category = "Test",
                    Supported = NotificationChannels.InApp | NotificationChannels.Email,
                    DefaultEnabled = NotificationChannels.InApp,
                    TitleTag = "CUSTOM"
                });

        builder.RegisterInstance(this.registry).As<INotificationTypeRegistry>();
        builder.RegisterInstance(this.vapid).As<VapidConfiguration>();
        builder.RegisterType<NotificationPreferenceService>().As<INotificationPreferenceService>();
        builder.RegisterType<SubscriptionService>().As<ISubscriptionService>();
    }

    [Test]
    [Description("Without a choice: the older settings of the user for the types of the forum, the default for the others")]
    public void Defaults_And_Legacy_Settings_Test()
    {
        var user = new User { ID = 1, Activity = true, NotificationType = (int)UserNotificationSetting.TopicsISubscribeTo };

        this.Preferences.Resolve(user, this.Watch, null).Should().Be(All);
        this.Preferences.Resolve(user, this.Custom, null).Should().Be(NotificationChannels.InApp);

        user.Activity = false;
        this.Preferences.Resolve(user, this.Watch, null).Should().Be(NotificationChannels.Email | NotificationChannels.Push,
            "no activity stream: no notification in the list");
        this.Preferences.Resolve(user, this.registry.Get(NotificationTypeKeys.BecameFriends), null).Should()
            .Be(NotificationChannels.None);
        this.Preferences.Resolve(user, this.registry.Get(NotificationTypeKeys.Mention), null).Should()
            .Be(NotificationChannels.InApp, "mentions are written without the activity setting today");

        user.NotificationType = (int)UserNotificationSetting.NoNotification;
        this.Preferences.Resolve(user, this.Watch, null).Should().Be(NotificationChannels.Push);
    }

    [Test]
    [Description("A choice wins over the default, the mandatory channels stay on, only supported channels count")]
    public void Stored_And_Mandatory_Test()
    {
        var user = new User { ID = 1, Activity = true };

        this.Preferences.Resolve(user, this.Watch, NotificationChannels.InApp).Should().Be(NotificationChannels.InApp);
        this.Preferences.Resolve(user, this.Custom, All).Should().Be(NotificationChannels.InApp | NotificationChannels.Email);

        var reset = this.registry.Get(NotificationTypeKeys.PasswordReset);
        this.Preferences.Resolve(user, reset, NotificationChannels.None).Should().Be(NotificationChannels.Email);
    }

    [Test]
    [Description("The push notifications are off for everyone without the VAPID keys")]
    public void Board_Disabled_Channels_Test()
    {
        var user = new User { ID = 1, Activity = true };

        this.vapid.PrivateKey = null;

        this.Preferences.BoardDisabledChannels.Should().Be(NotificationChannels.Push);
        this.Preferences.Resolve(user, this.Watch, null).Should().Be(NotificationChannels.InApp | NotificationChannels.Email);
        this.Preferences.Resolve(user, this.Watch, All).Should().Be(NotificationChannels.InApp | NotificationChannels.Email);
    }

    [Test]
    [Description("A choice is stored per user and type; the default again removes it")]
    public async Task Set_And_Reset_Test()
    {
        var member = this.Actors.Member;
        var subscriptions = this.Resolve<ISubscriptionService>();

        (await subscriptions.SetPreferenceAsync(member, "Test.Custom", NotificationChannels.Email | NotificationChannels.Push))
            .Succeeded.Should().BeTrue();

        using (var db = this.Database.Open())
        {
            db.Single<UserNotificationPreference>(p => p.UserID == member.UserId).Channels.Should()
                .Be((int)NotificationChannels.Email, "only the supported channels are stored");
        }

        (await this.Preferences.GetEffectiveChannelsAsync(member.User, this.Custom)).Should().Be(NotificationChannels.Email);
        (await this.Preferences.GetStoredChannelsAsync([member.UserId, this.Actors.AdminId], "Test.Custom")).Should()
            .ContainSingle().Which.Key.Should().Be(member.UserId);

        var preferences = await subscriptions.GetPreferencesAsync(member);
        preferences.Select(p => p.Type.Key).Should().Equal(this.registry.All.Select(t => t.Key));

        var custom = preferences.Single(p => p.Type.Key == "Test.Custom");
        custom.Stored.Should().Be(NotificationChannels.Email);
        custom.Effective.Should().Be(NotificationChannels.Email);
        custom.Available.Should().Be(NotificationChannels.InApp | NotificationChannels.Email);

        preferences.Single(p => p.Type.Key == NotificationTypeKeys.PasswordReset).Available.Should()
            .Be(NotificationChannels.None, "the mandatory e-mail can't be switched");

        // the default again: no row
        await subscriptions.SetPreferenceAsync(member, "Test.Custom", NotificationChannels.InApp);

        using (var db = this.Database.Open())
        {
            db.Count<UserNotificationPreference>().Should().Be(0);
        }

        (await subscriptions.SetPreferenceAsync(member, "Unknown.Type", NotificationChannels.InApp)).Failure.Should()
            .Be(ServiceFailure.NotFound);
        (await subscriptions.SetPreferenceAsync(this.Actors.Guest, "Test.Custom", NotificationChannels.InApp)).Failure
            .Should().Be(ServiceFailure.AccessDenied);
        (await subscriptions.GetPreferencesAsync(this.Actors.Guest)).Should().BeEmpty();
    }
}
