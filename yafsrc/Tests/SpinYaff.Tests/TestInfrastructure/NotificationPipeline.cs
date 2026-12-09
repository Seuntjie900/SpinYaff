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

namespace SpinYaff.Tests.TestInfrastructure;

using Autofac;

using SpinYaff.Core.Notifications;
using SpinYaff.Types.Notifications;

/// <summary>
/// Registers the notification pipeline (40-x) in a test container: the registry with the types of the forum, the
/// preferences, the service and the channels of the forum.
/// </summary>
internal static class NotificationPipeline
{
    /// <summary>
    /// The key of the builder property that marks the pipeline as registered.
    /// </summary>
    private const string RegisteredKey = "SpinYaff.Tests.NotificationPipeline";

    /// <summary>
    /// Registers the pipeline. The board of the tests registers it for every test with a database; a test that
    /// registers it again only replaces the registry (the channels and resolvers are not registered twice).
    /// </summary>
    /// <param name="builder">The container builder.</param>
    /// <param name="registry">The registry; null for one with the types of the forum.</param>
    /// <returns>The registry.</returns>
    public static NotificationTypeRegistry Register(ContainerBuilder builder, NotificationTypeRegistry registry = null)
    {
        registry ??= new NotificationTypeRegistry([new CoreNotificationTypes()]);

        builder.RegisterInstance(registry).As<INotificationTypeRegistry>();

        if (!builder.Properties.TryAdd(RegisteredKey, true))
        {
            return registry;
        }

        builder.RegisterType<NotificationPreferenceService>().As<INotificationPreferenceService>();
        builder.RegisterType<NotificationService>().As<INotificationService>();
        builder.RegisterType<NotificationRenderService>().As<INotificationRenderService>();
        builder.RegisterType<InAppChannel>().As<INotificationChannel>();
        builder.RegisterType<EmailChannel>().As<INotificationChannel>();
        builder.RegisterType<PushChannel>().As<INotificationChannel>();
        builder.RegisterType<RoleRecipientResolver>().As<IRecipientResolver>();
        builder.RegisterType<AdminsRecipientResolver>().As<IRecipientResolver>();
        builder.RegisterType<ForumModeratorsRecipientResolver>().As<IRecipientResolver>();
        builder.RegisterType<TopicWatchersRecipientResolver>().As<IRecipientResolver>();
        builder.RegisterType<ForumWatchersRecipientResolver>().As<IRecipientResolver>();

        // the board without push notifications (a test registers its own configuration after this one)
        builder.RegisterInstance(new SpinYaff.Types.Objects.VapidConfiguration());

        return registry;
    }
}
