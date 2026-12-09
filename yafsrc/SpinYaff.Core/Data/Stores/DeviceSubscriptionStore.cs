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

namespace SpinYaff.Core.Data.Stores;

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The implementation of <see cref="IDeviceSubscriptionStore"/> over the generic operations of the repository (the bodies of the former repository extensions).
/// </summary>
internal class DeviceSubscriptionStore : IDeviceSubscriptionStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<DeviceSubscription> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeviceSubscriptionStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public DeviceSubscriptionStore(IRepository<DeviceSubscription> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public Task AddSubscriptionAsync(DeviceSubscription deviceSubscription)
    {
        return repository.AddSubscriptionAsync(
            deviceSubscription,
            BoardContext.Current.PageUserID,
            BoardContext.Current.PageBoardID);
    }

    /// <inheritdoc />
    public async Task AddSubscriptionAsync(DeviceSubscription deviceSubscription, int userId, int boardId)
    {
        var device = deviceSubscription.Device;

        if (await repository.ExistsAsync(x => x.UserID == userId && x.BoardID == boardId && x.Device == device))
        {
            await repository.UpdateOnlyAsync(
                () => new DeviceSubscription
                      {
                          UserAgent = deviceSubscription.UserAgent,
                          EndPoint = deviceSubscription.EndPoint,
                          P256dh = deviceSubscription.P256dh,
                          Auth = deviceSubscription.Auth
                      },
                x => x.UserID == userId && x.BoardID == boardId && x.Device == device);

            return;
        }

        deviceSubscription.BoardID = boardId;
        deviceSubscription.UserID = userId;

        await repository.InsertAsync(deviceSubscription);
    }

    /// <inheritdoc />
    public Task DeleteSubscriptionAsync(string userAgent)
    {
        return repository.DeleteSubscriptionAsync(
            userAgent,
            BoardContext.Current.PageUserID,
            BoardContext.Current.PageBoardID);
    }

    /// <inheritdoc />
    public async Task DeleteSubscriptionAsync(string userAgent, int userId, int boardId)
    {
        if (await repository.ExistsAsync(x => x.UserID == userId && x.BoardID == boardId && x.Device == userAgent))
        {
            await repository.DeleteAsync(x => x.UserID == userId && x.BoardID == boardId && x.Device == userAgent);
        }
    }

    /// <inheritdoc />
    public async Task<List<DeviceSubscription>> GetSubscriptionsByUserAsync(int userId)
    {
        return await repository.GetAsync(d => d.BoardID == repository.BoardID && d.UserID == userId);
    }
}
