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

namespace SpinYaff.Tests.EfParity;

using System.Security.Claims;
using System.Threading;

using Microsoft.AspNetCore.Identity;

using SpinYaff.Core.Identity;
using SpinYaff.Tests.EfParity.TestInfrastructure;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Models.Identity;

/// <summary>
/// 50-10: the identity stores of the forum (<see cref="UserStore"/>, <see cref="RoleStore"/>) only use the generic
/// operations of the repositories, so they run on the engine of the generic store. Every store operation gives the
/// same result, rows and events on both engines.
/// </summary>
[TestFixture]
[NonParallelizable]
public class IdentityStoreParityTests
{
    private static readonly string[] Tables = ["AspNetUsers", "AspNetRoles", "AspNetUserRoles", "AspNetUserClaims", "AspNetUserLogins"];

    /// <summary>
    /// The times the user store sets to the current time.
    /// </summary>
    private static readonly string[] Now = ["LastActivityDate", "LastLoginDate", "LastPasswordChangedDate"];

    private ParityForum parity;

    [OneTimeSetUp]
    public async Task CreateAsync()
    {
        this.parity = await ParityForum.CreateAsync("yaf_identity", _ => Task.CompletedTask);
    }

    [OneTimeTearDown]
    public async Task DisposeAsync()
    {
        if (this.parity != null)
        {
            await this.parity.DisposeAsync();
        }
    }

    [Test]
    public async Task User_Lifecycle()
    {
        (await this.parity.RunAsync(
             async l =>
             {
                 var users = new UserStore(l.Get<IServiceLocator>());
                 var roles = new RoleStore(l.Get<IServiceLocator>());
                 var token = CancellationToken.None;

                 var user = new AspNetUsers
                 {
                     Id = "parity-user",
                     UserName = "Parity.User",
                     Email = "Parity.User@parity.test",
                     NormalizedUserName = "PARITY.USER",
                     NormalizedEmail = "PARITY.USER@PARITY.TEST",
                     SecurityStamp = "stamp",
                     ApplicationId = Guid.Empty,
                     IsApproved = true,
                     CreateDate = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc)
                 };

                 var results = new List<object>
                 {
                     (await users.CreateAsync(user, token)).Succeeded,
                     (await roles.CreateAsync(new AspNetRoles { Id = "parity-role", Name = "Parity Role", NormalizedName = "PARITY ROLE" }, token)).Succeeded
                 };

                 // the lookups (the names compare in lower case)
                 results.Add((await users.FindByIdAsync("parity-user", token))?.UserName);
                 results.Add((await users.FindByNameAsync("parity.user", token))?.Id);
                 results.Add((await users.FindByEmailAsync("PARITY.USER@parity.test", token))?.Id);
                 results.Add((await users.FindByNameAsync("nobody", token))?.Id);
                 results.Add((await roles.FindByNameAsync("PARITY ROLE", token))?.Id);
                 results.Add((await roles.FindByIdAsync("parity-role", token))?.Name);

                 // roles
                 await users.AddToRoleAsync(user, "parity role", token);
                 results.Add(await users.IsInRoleAsync(user, "Parity Role", token));
                 results.Add(await users.GetRolesAsync(user, token));
                 results.Add((await users.GetUsersInRoleAsync("parity role", token)).Select(u => u.Id).ToList());

                 // claims: the user id is the key of the claims table (one claim per user, in both)
                 await users.AddClaimAsync(user, new Claim("parity", "one"));
                 await users.RemoveClaimAsync(user, new Claim("parity", "one"));
                 await users.AddClaimAsync(user, new Claim("parity", "two"));
                 results.Add((await users.GetClaimsAsync(user)).Select(c => $"{c.Type}={c.Value}").ToList());

                 // logins
                 await users.AddLoginAsync(user, new UserLoginInfo("Parity", "key-1", "Parity"), token);
                 await users.AddLoginAsync(user, new UserLoginInfo("Other", "key-2", "Other"), token);
                 await users.RemoveLoginAsync(user, "Other", "key-2", token);
                 results.Add((await users.GetLoginsAsync(user, token)).Select(x => $"{x.LoginProvider}:{x.ProviderKey}").ToList());
                 results.Add((await users.FindByLoginAsync("Parity", "key-1", token))?.Id);

                 // update and the queryable stores
                 user.PhoneNumber = "123";
                 user.AccessFailedCount = 2;
                 results.Add((await users.UpdateAsync(user, token)).Succeeded);
                 results.Add(users.Users.Count(u => u.Id == "parity-user"));
                 results.Add(roles.Roles.Count(r => r.Id == "parity-role"));

                 await users.RemoveFromRoleAsync(user, "Parity Role", token);
                 results.Add(await users.IsInRoleAsync(user, "Parity Role", token));

                 return results;
             },
             Tables)).ShouldBeTheSame(Now);
    }

    [Test]
    public async Task Delete()
    {
        (await this.parity.RunAsync(
             async l =>
             {
                 var users = new UserStore(l.Get<IServiceLocator>());
                 var roles = new RoleStore(l.Get<IServiceLocator>());
                 var token = CancellationToken.None;

                 var user = new AspNetUsers { Id = "gone", UserName = "Gone", Email = "gone@parity.test", ApplicationId = Guid.Empty };
                 var role = new AspNetRoles { Id = "gone-role", Name = "Gone Role" };

                 await users.CreateAsync(user, token);
                 await roles.CreateAsync(role, token);

                 role.Name = "Renamed Role";

                 return new List<bool>
                 {
                     (await roles.UpdateAsync(role, token)).Succeeded,
                     (await users.DeleteAsync(user, token)).Succeeded,
                     (await roles.DeleteAsync(role, token)).Succeeded,
                     await users.FindByIdAsync("gone", token) == null
                 };
             },
             Tables)).ShouldBeTheSame(Now);
    }
}
