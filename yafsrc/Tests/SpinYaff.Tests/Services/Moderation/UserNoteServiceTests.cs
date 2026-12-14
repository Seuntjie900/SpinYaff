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

namespace SpinYaff.Tests.Services.Moderation;

using System;
using System.Linq;
using System.Threading.Tasks;

using Autofac;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;

/// <summary>
/// The notes of admins and moderators about members (upstream YAF.NET 95f716ea0b, on the service).
/// </summary>
[TestFixture]
public class UserNoteServiceTests : ServiceTestBase
{
    private IUserNoteService Service => this.Resolve<IUserNoteService>();

    [Test]
    [Description("Admins and moderators use the notes, members and guests do not")]
    public async Task Who_Uses_The_Notes_Test()
    {
        this.Service.CanUse(this.Actors.Admin).Should().BeTrue();
        this.Service.CanUse(this.Actors.Moderator).Should().BeTrue();
        this.Service.CanUse(this.Actors.Member).Should().BeFalse();
        this.Service.CanUse(this.Actors.Guest).Should().BeFalse();

        (await this.Service.GetNotesAsync(this.Actors.Member, this.Actors.ModeratorId)).Should().BeNull();
        (await this.Service.AddAsync(this.Actors.Member, this.Actors.ModeratorId, "no")).Succeeded.Should().BeFalse();
        (await this.Service.GetNoteCountsAsync(this.Actors.Member, [this.Actors.ModeratorId])).Should().BeEmpty();
    }

    [Test]
    [Description("A note is trimmed and cut to 1000 characters; the list has the newest note first with its author")]
    public async Task Add_And_List_Test()
    {
        (await this.Service.AddAsync(this.Actors.Moderator, this.Actors.MemberId, "  first  ")).Succeeded.Should().BeTrue();
        await this.Service.AddAsync(this.Actors.Admin, this.Actors.MemberId, new string('n', 1200));
        await this.Service.AddAsync(this.Actors.Admin, this.Actors.MemberId, "   ");

        await this.Resolve<IRepository<UserNote>>().UpdateOnlyAsync(
            () => new UserNote { Created = DateTime.UtcNow.AddHours(-1) },
            n => n.Note == "first");

        var notes = await this.Service.GetNotesAsync(this.Actors.Moderator, this.Actors.MemberId);

        notes.Should().HaveCount(2, "an empty note is not added");
        notes[0].Note.Note.Should().HaveLength(1000);
        notes[0].Author.ID.Should().Be(this.Actors.AdminId);
        notes[1].Note.Note.Should().Be("first");
        notes[1].Author.ID.Should().Be(this.Actors.ModeratorId);

        (await this.Service.GetNoteCountsAsync(this.Actors.Moderator, [this.Actors.MemberId, this.Actors.GuestId]))
            .Should().BeEquivalentTo(new System.Collections.Generic.Dictionary<int, int> { [this.Actors.MemberId] = 2 });

        (await this.Service.AddAsync(this.Actors.Moderator, 999999, "nobody")).Succeeded.Should().BeFalse();
    }

    [Test]
    [Description("A note is deleted by its author or an admin, and only for its member")]
    public async Task Delete_Test()
    {
        await this.Service.AddAsync(this.Actors.Admin, this.Actors.MemberId, "admin note");
        await this.Service.AddAsync(this.Actors.Moderator, this.Actors.MemberId, "moderator note");

        var notes = await this.Service.GetNotesAsync(this.Actors.Admin, this.Actors.MemberId);
        var adminNote = notes.Single(n => n.Note.Note == "admin note").Note.ID;
        var moderatorNote = notes.Single(n => n.Note.Note == "moderator note").Note.ID;

        (await this.Service.DeleteAsync(this.Actors.Moderator, this.Actors.MemberId, adminNote)).Succeeded.Should().BeFalse("not the own note");
        (await this.Service.DeleteAsync(this.Actors.Moderator, this.Actors.GuestId, moderatorNote)).Succeeded.Should().BeFalse("another member");
        (await this.Service.DeleteAsync(this.Actors.Moderator, this.Actors.MemberId, moderatorNote)).Succeeded.Should().BeTrue();
        (await this.Service.DeleteAsync(this.Actors.Admin, this.Actors.MemberId, adminNote)).Succeeded.Should().BeTrue();

        (await this.Service.GetNotesAsync(this.Actors.Admin, this.Actors.MemberId)).Should().BeEmpty();
    }

    [Test]
    [Description("Deleting a member deletes the notes about the member; the notes the member wrote stay without the author")]
    public async Task Delete_User_Test()
    {
        await this.Service.AddAsync(this.Actors.Moderator, this.Actors.MemberId, "about the member");
        await this.Service.AddAsync(this.Actors.Moderator, this.Actors.GuestId, "by the moderator");

        var users = this.Resolve<IRepository<User>>();

        await users.DeleteAsync(await users.GetByIdAsync(this.Actors.MemberId));
        await users.DeleteAsync(await users.GetByIdAsync(this.Actors.ModeratorId));

        var notes = this.Resolve<IRepository<UserNote>>();

        (await notes.GetAsync(n => n.UserID == this.Actors.MemberId)).Should().BeEmpty();

        var left = await this.Service.GetNotesAsync(this.Actors.Admin, this.Actors.GuestId);

        left.Should().ContainSingle();
        left[0].Author.Should().BeNull();
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // the services are registered by the board context
    }
}
