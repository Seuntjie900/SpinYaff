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
using System.Threading;

using SpinYaff.Types.Notifications;

/// <summary>
/// The notification types: the types of the forum (<see cref="CoreNotificationTypes"/>) first, then the types of
/// the other providers (the extensions) and the types registered later.
/// </summary>
internal sealed class NotificationTypeRegistry : INotificationTypeRegistry
{
    private readonly Lock sync = new();

    private readonly List<NotificationType> types = [];

    private readonly Dictionary<string, NotificationType> byKey = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new instance of the <see cref="NotificationTypeRegistry"/> class.
    /// </summary>
    /// <param name="providers">The providers.</param>
    public NotificationTypeRegistry(IEnumerable<INotificationTypeProvider> providers)
    {
        ArgumentNullException.ThrowIfNull(providers);

        // the forum's types first, so their order (the order of the settings) doesn't depend on the scan
        foreach (var provider in providers.OrderBy(p => p is CoreNotificationTypes ? 0 : 1))
        {
            foreach (var type in provider.GetTypes())
            {
                this.Register(type);
            }
        }
    }

    /// <inheritdoc />
    public IReadOnlyCollection<NotificationType> All
    {
        get
        {
            lock (this.sync)
            {
                return [.. this.types];
            }
        }
    }

    /// <inheritdoc />
    public void Register(NotificationType type)
    {
        ArgumentNullException.ThrowIfNull(type);

        if (string.IsNullOrWhiteSpace(type.Key))
        {
            throw new ArgumentException("A notification type needs a key.", nameof(type));
        }

        if ((type.DefaultEnabled & ~type.Supported) != NotificationChannels.None
            || (type.Mandatory & ~type.Supported) != NotificationChannels.None)
        {
            throw new ArgumentException(
                $"The default and mandatory channels of the notification type '{type.Key}' must be supported channels.",
                nameof(type));
        }

        lock (this.sync)
        {
            if (!this.byKey.TryAdd(type.Key, type))
            {
                throw new InvalidOperationException($"A notification type with the key '{type.Key}' is registered already.");
            }

            this.types.Add(type);
        }
    }

    /// <inheritdoc />
    public NotificationType Get(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return null;
        }

        lock (this.sync)
        {
            return this.byKey.GetValueOrDefault(key);
        }
    }
}
