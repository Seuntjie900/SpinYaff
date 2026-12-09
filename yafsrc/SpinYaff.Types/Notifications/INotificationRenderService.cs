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

using System.ComponentModel;

using System.Threading;
using System.Threading.Tasks;

using SpinYaff.Types.Models;

/// <summary>
/// Shows the notifications of the registered types in the notification list: with the renderer of the type, or the
/// default text.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface INotificationRenderService
{
    /// <summary>
    /// Shows a notification.
    /// </summary>
    /// <param name="notification">The notification.</param>
    /// <param name="view">Where the notification is shown.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The notification; null when its type is not registered (anymore) or the renderer leaves it out.</returns>
    Task<RenderedNotification> RenderAsync(
        Activity notification,
        NotificationView view,
        CancellationToken ct = default);
}
