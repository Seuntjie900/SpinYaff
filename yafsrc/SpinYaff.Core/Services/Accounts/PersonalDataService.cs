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

namespace SpinYaff.Core.Services.Accounts;

using System;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Helpers;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Objects;

/// <summary>
/// The data the forum keeps about a member (the archive is created by <see cref="PersonalDataHelper"/>).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class PersonalDataService : IPersonalDataService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PersonalDataService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public PersonalDataService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<PersonalDataArchive> CreateArchiveAsync(IForumActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IsGuest || actor.User is null)
        {
            return null;
        }

        var now = DateTime.UtcNow;
        var user = actor.User;

        var membershipUser = await this.Get<IAspNetUsersHelper>().GetMembershipUserByIdAsync(actor.UserId);

        var archive = await PersonalDataHelper.CreateArchiveAsync(user, membershipUser, now);

        this.Get<ILogger<PersonalDataService>>().Log(
            actor.UserId,
            "Data export",
            $"{user.Name} downloaded the own data ({archive.Length} bytes).",
            EventLogTypes.Information);

        return new PersonalDataArchive(archive, PersonalDataHelper.FileName(user, now));
    }
}
