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

namespace SpinYaff.Types.Interfaces.Data.Stores;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;

/// <summary>
/// The data operations of <see cref="DeviceSubscription"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface IDeviceSubscriptionStore
{
    /// <summary>
    /// Adds new push subscription for that user and device, or updates the existing one
    /// (the browser renews the subscription with a new endpoint and keys).
    /// </summary>
    /// <param name="deviceSubscription">The device subscription.</param>
    Task AddSubscriptionAsync(DeviceSubscription deviceSubscription);

    /// <summary>
    /// Adds new push subscription for a user and device, or updates the existing one.
    /// </summary>
    /// <param name="deviceSubscription">The device subscription.</param>
    /// <param name="userId">The user.</param>
    /// <param name="boardId">The board.</param>
    Task AddSubscriptionAsync(DeviceSubscription deviceSubscription, int userId, int boardId);

    /// <summary>
    /// Deletes the existing push subscription for that user and device (if exist).
    /// </summary>
    /// <param name="userAgent">The Useragent.</param>
    Task DeleteSubscriptionAsync(string userAgent);

    /// <summary>
    /// Deletes the existing push subscription for a user and device (if exist).
    /// </summary>
    /// <param name="userAgent">The device.</param>
    /// <param name="userId">The user.</param>
    /// <param name="boardId">The board.</param>
    Task DeleteSubscriptionAsync(string userAgent, int userId, int boardId);

    /// <summary>
    /// Gets the subscriptions by user.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns></returns>
    Task<List<DeviceSubscription>> GetSubscriptionsByUserAsync(int userId);
}
