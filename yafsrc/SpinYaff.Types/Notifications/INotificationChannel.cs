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

namespace SpinYaff.Types.Notifications;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// A way to deliver notifications (the notification list, e-mail, push). An extension can add a channel (e.g. a chat
/// service) with a bit from 16 up as its <see cref="Channel"/>; the channels are services.
/// </summary>
public interface INotificationChannel
{
    /// <summary>
    /// Gets the channel bit.
    /// </summary>
    NotificationChannels Channel { get; }

    /// <summary>
    /// Delivers a notification to the recipients that get it through the channel (all for the same request, so
    /// e.g. the e-mails are sent through one connection). An error is logged by the channel, never thrown.
    /// </summary>
    /// <param name="deliveries">The deliveries, one per recipient.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The number of delivered notifications.</returns>
    Task<int> DeliverAsync(IReadOnlyList<NotificationDelivery> deliveries, CancellationToken ct);
}
