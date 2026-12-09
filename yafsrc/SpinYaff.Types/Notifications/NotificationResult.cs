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

/// <summary>
/// The result of <see cref="INotificationService.SendAsync"/>.
/// </summary>
public sealed class NotificationResult
{
    /// <summary>
    /// Gets the number of recipients.
    /// </summary>
    public int Recipients { get; init; }

    /// <summary>
    /// Gets the number of delivered notifications per channel.
    /// </summary>
    public IReadOnlyDictionary<NotificationChannels, int> Delivered { get; init; } =
        new Dictionary<NotificationChannels, int>();

    /// <summary>
    /// Gets the number of channels that failed (the errors are logged).
    /// </summary>
    public int Failures { get; init; }

    /// <summary>
    /// Gets the number of delivered notifications of a channel.
    /// </summary>
    /// <param name="channel">The channel.</param>
    /// <returns>The number.</returns>
    public int Count(NotificationChannels channel) => this.Delivered.GetValueOrDefault(channel);
}
