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

using System.Linq;
using System.Threading.Tasks;

using Autofac;

using SpinYaff.Core.Extensions;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The canned replies of the moderators (upstream YAF.NET 067b7de12a, on the service).
/// </summary>
[TestFixture]
public class CannedReplyServiceTests : ServiceTestBase
{
    private ICannedReplyService Service => this.Resolve<ICannedReplyService>();

    [Test]
    [Description("Admins and moderators use the canned replies, members and guests do not")]
    public async Task Who_Uses_Them_Test()
    {
        this.Service.CanUse(this.Actors.Admin).Should().BeTrue();
        this.Service.CanUse(this.Actors.Moderator).Should().BeTrue();
        this.Service.CanUse(this.Actors.Member).Should().BeFalse();
        this.Service.CanUse(this.Actors.Guest).Should().BeFalse();

        (await this.Service.SaveAsync(this.Actors.Member, null, "Title", "Text")).Failure.Should().Be(ServiceFailure.AccessDenied);

        await this.Service.SaveAsync(this.Actors.Moderator, null, "Title", "Text");

        (await this.Service.GetRepliesAsync(this.Actors.Member)).Should().BeEmpty();
        (await this.Service.GetRepliesAsync(this.Actors.Admin)).Should().ContainSingle();
    }

    [Test]
    [Description("A reply needs a title and a text, they are trimmed and cut; the list is sorted by title; a reply is changed and deleted")]
    public async Task Save_Change_Delete_Test()
    {
        (await this.Service.SaveAsync(this.Actors.Moderator, null, " ", "Text")).Succeeded.Should().BeFalse();
        (await this.Service.SaveAsync(this.Actors.Moderator, null, "Title", null)).Succeeded.Should().BeFalse();

        (await this.Service.SaveAsync(this.Actors.Moderator, null, "  zebra  ", "[b]Hello[/b]")).Succeeded.Should().BeTrue();
        await this.Service.SaveAsync(this.Actors.Moderator, null, new string('A', 150), new string('t', 5000));

        var replies = await this.Service.GetRepliesAsync(this.Actors.Moderator);

        replies.Select(r => r.Title.Length).Should().Equal(100, 5);
        replies[0].Text.Should().HaveLength(4000);
        replies[1].Title.Should().Be("zebra");

        (await this.Service.SaveAsync(this.Actors.Admin, replies[1].ID, "Answer", "changed")).Succeeded.Should().BeTrue();
        (await this.Service.SaveAsync(this.Actors.Admin, 999999, "Answer", "changed")).Failure.Should().Be(ServiceFailure.NotFound);

        replies = await this.Service.GetRepliesAsync(this.Actors.Moderator);

        replies.Select(r => r.Title).Should().Equal(new string('A', 100), "Answer");

        (await this.Service.DeleteAsync(this.Actors.Member, replies[0].ID)).Succeeded.Should().BeFalse();
        (await this.Service.DeleteAsync(this.Actors.Moderator, replies[0].ID)).Succeeded.Should().BeTrue();
        (await this.Service.DeleteAsync(this.Actors.Moderator, replies[0].ID)).Failure.Should().Be(ServiceFailure.NotFound);

        (await this.Service.GetRepliesAsync(this.Actors.Moderator)).Should().ContainSingle();
    }

    [Test]
    [Description("A board has at most 100 canned replies; changing one still works")]
    public async Task At_Most_100_Test()
    {
        var repository = this.Resolve<IRepository<CannedReply>>();

        for (var i = 0; i < ICannedReplyService.MaxCount; i++)
        {
            await repository.InsertAsync(new CannedReply { BoardID = TestDatabase.BoardId, Title = $"Reply {i}", Text = "Text" });
        }

        var tooMany = await this.Service.SaveAsync(this.Actors.Moderator, null, "One more", "Text");

        tooMany.Succeeded.Should().BeFalse();
        tooMany.Failure.Should().NotBe(ServiceFailure.AccessDenied);

        var first = (await this.Service.GetRepliesAsync(this.Actors.Moderator))[0];

        (await this.Service.SaveAsync(this.Actors.Moderator, first.ID, "Changed", "Text")).Succeeded.Should().BeTrue();
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // the services are registered by the board context
    }
}
