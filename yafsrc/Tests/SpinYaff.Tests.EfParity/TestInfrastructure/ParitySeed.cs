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


namespace SpinYaff.Tests.EfParity.TestInfrastructure;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Models;

/// <summary>
/// Seed helpers of the parity tests.
/// </summary>
public static class ParitySeed
{
    /// <summary>
    /// Gets the administrator of the installation.
    /// </summary>
    /// <param name="locator">The service locator.</param>
    /// <returns>The user.</returns>
    public static User Admin(IHaveServiceLocator locator)
    {
        return locator.GetRepository<User>().GetSingle(u => u.Name == ForumApplication.AdminName);
    }

    /// <summary>
    /// Adds a user: a copy of the administrator with another name (the user is not in a group).
    /// </summary>
    /// <param name="locator">The service locator.</param>
    /// <param name="name">The name.</param>
    /// <param name="flags">The user flags (approved by default).</param>
    /// <returns>The user ID.</returns>
    public static int AddUser(IHaveServiceLocator locator, string name, int flags = 2)
    {
        var user = Admin(locator);

        user.ID = 0;
        user.Name = name;
        user.DisplayName = name.ToUpperInvariant();
        user.Email = $"{name}@parity.test";
        user.ProviderUserKey = null;
        user.Flags = flags;
        user.Joined = user.Joined.AddMinutes(name.Length);

        return locator.GetRepository<User>().Insert(user);
    }
}
