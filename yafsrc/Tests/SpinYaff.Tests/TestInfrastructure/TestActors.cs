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

using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces.Services;

/// <summary>
/// The users every service test needs, seeded in a <see cref="TestDatabase"/> with access to one forum
/// (<see cref="ForumId"/>): a guest, a member, a moderator of the forum, an admin (admin group) and a host admin.
/// The actors are created by the real <see cref="IForumActorFactory"/>, so their flags come from the database.
/// </summary>
public sealed class TestActors
{
    /// <summary>
    /// The access of the moderator and the admin.
    /// </summary>
    public const AccessFlags.Flags ModeratorAccess = TestDatabase.MemberAccess | AccessFlags.Flags.ModeratorAccess
                                                     | AccessFlags.Flags.EditAccess | AccessFlags.Flags.DeleteAccess;

    /// <summary>
    /// The actor factory.
    /// </summary>
    private readonly IForumActorFactory factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="TestActors"/> class.
    /// </summary>
    /// <param name="database">The test database.</param>
    /// <param name="factory">The actor factory.</param>
    public TestActors(TestDatabase database, IForumActorFactory factory)
    {
        this.factory = factory;

        this.ForumId = database.AddForum("Actors Forum");

        this.GuestId = database.AddUser("Guest", u => u.Flags |= (int)UserFlags.Flags.IsGuest);
        database.AddForumAccess(this.GuestId, this.ForumId, AccessFlags.Flags.ReadAccess, GroupFlags.Flags.IsGuest);

        this.MemberId = database.AddUser("Member");
        database.AddForumAccess(this.MemberId, this.ForumId);

        this.ModeratorId = database.AddUser("Moderator");
        database.AddForumAccess(this.ModeratorId, this.ForumId, ModeratorAccess);

        this.AdminId = database.AddUser("Admin");
        database.AddForumAccess(this.AdminId, this.ForumId, ModeratorAccess, GroupFlags.Flags.IsAdmin);

        this.HostAdminId = database.AddUser("HostAdmin", u => u.Flags |= (int)UserFlags.Flags.IsHostAdmin);
        database.AddForumAccess(this.HostAdminId, this.ForumId);
    }

    /// <summary>
    /// Gets the forum all actors can read.
    /// </summary>
    public int ForumId { get; }

    /// <summary>
    /// Gets the guest user id (read access only).
    /// </summary>
    public int GuestId { get; }

    /// <summary>
    /// Gets the member user id (read, post, reply, poll, vote).
    /// </summary>
    public int MemberId { get; }

    /// <summary>
    /// Gets the moderator user id (member rights plus moderate, edit, delete).
    /// </summary>
    public int ModeratorId { get; }

    /// <summary>
    /// Gets the admin user id (in an admin group, with moderator rights).
    /// </summary>
    public int AdminId { get; }

    /// <summary>
    /// Gets the host admin user id (member rights in the forum).
    /// </summary>
    public int HostAdminId { get; }

    /// <summary>
    /// Gets the guest.
    /// </summary>
    public IForumActor Guest => this.factory.ForUser(this.GuestId);

    /// <summary>
    /// Gets the member.
    /// </summary>
    public IForumActor Member => this.factory.ForUser(this.MemberId);

    /// <summary>
    /// Gets the moderator.
    /// </summary>
    public IForumActor Moderator => this.factory.ForUser(this.ModeratorId);

    /// <summary>
    /// Gets the admin.
    /// </summary>
    public IForumActor Admin => this.factory.ForUser(this.AdminId);

    /// <summary>
    /// Gets the host admin.
    /// </summary>
    public IForumActor HostAdmin => this.factory.ForUser(this.HostAdminId);
}
