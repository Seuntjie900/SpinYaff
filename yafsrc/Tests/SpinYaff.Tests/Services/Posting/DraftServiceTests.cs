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

namespace SpinYaff.Tests.Services.Posting;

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
using SpinYaff.Types.Objects;

/// <summary>
/// The drafts of new topics and replies (upstream YAF.NET 368e55a89b, DraftRepositoryTests).
/// </summary>
[TestFixture]
public class DraftServiceTests : ServiceTestBase
{
    private IDraftService Drafts => this.Resolve<IDraftService>();

    [Test]
    [Description("A member has one draft of a new topic per forum: saving again replaces it, other members have their own")]
    public async Task Topic_Draft_Is_Replaced_Test()
    {
        await this.Drafts.SaveAsync(this.Actors.Member, this.Actors.ForumId, null, Data("Subject", "Description", "first"));
        await this.Drafts.SaveAsync(this.Actors.Member, this.Actors.ForumId, null, Data("Subject 2", null, "second"));
        await this.Drafts.SaveAsync(this.Actors.Moderator, this.Actors.ForumId, null, Data("Moderator", null, "moderator"));

        var draft = this.Drafts.GetTopicDraft(this.Actors.Member, this.Actors.ForumId);

        draft.Subject.Should().Be("Subject 2");
        draft.Description.Should().BeNull();
        draft.MessageText.Should().Be("second");
        draft.TopicID.Should().BeNull();
        draft.Updated.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));

        (await this.Drafts.GetOwnDraftsAsync(this.Actors.Member)).Should().ContainSingle();
        this.Drafts.GetTopicDraft(this.Actors.Moderator, this.Actors.ForumId).MessageText.Should().Be("moderator");
    }

    [Test]
    [Description("The draft of a reply belongs to the topic, not to the forum; the subject of a reply is not saved")]
    public async Task Reply_Draft_Is_Separate_From_Topic_Draft_Test()
    {
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId);

        await this.Drafts.SaveAsync(this.Actors.Member, this.Actors.ForumId, null, Data("New topic", null, "topic text"));
        await this.Drafts.SaveAsync(this.Actors.Member, null, topic, Data("ignored", "ignored", "reply text"));

        var reply = this.Drafts.GetReplyDraft(this.Actors.Member, topic);

        reply.MessageText.Should().Be("reply text");
        reply.ForumID.Should().BeNull();
        reply.Subject.Should().BeNull();
        this.Drafts.GetTopicDraft(this.Actors.Member, this.Actors.ForumId).MessageText.Should().Be("topic text");
        (await this.Drafts.GetOwnDraftsAsync(this.Actors.Member)).Should().HaveCount(2);

        await this.Drafts.DeleteReplyDraftAsync(this.Actors.Member, topic);

        this.Drafts.GetReplyDraft(this.Actors.Member, topic).Should().BeNull();
        this.Drafts.GetTopicDraft(this.Actors.Member, this.Actors.ForumId).Should().NotBeNull();

        await this.Drafts.DeleteTopicDraftAsync(this.Actors.Member, this.Actors.ForumId);

        (await this.Drafts.GetOwnDraftsAsync(this.Actors.Member)).Should().BeEmpty();
    }

    [Test]
    [Description("The list of a member has the last saved draft first, with its topic and forum")]
    public async Task List_Newest_First_Test()
    {
        var older = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId);
        var newer = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId);

        await this.Drafts.SaveAsync(this.Actors.Member, null, older, Data(null, null, "older"));
        await this.Drafts.SaveAsync(this.Actors.Member, null, newer, Data(null, null, "newer"));

        await this.Resolve<IRepository<Draft>>().UpdateOnlyAsync(
            () => new Draft { Updated = DateTime.UtcNow.AddHours(-1) },
            d => d.TopicID == older);

        var list = await this.Drafts.GetOwnDraftsAsync(this.Actors.Member);

        list.Select(d => d.Draft.MessageText).Should().Equal("newer", "older");
        list.Should().OnlyContain(d => d.Topic != null && d.Forum.ID == this.Actors.ForumId);
        (await this.Drafts.GetOwnDraftsAsync(this.Actors.Moderator)).Should().BeEmpty();
    }

    [Test]
    [Description("Guests have no drafts")]
    public async Task Guest_Has_No_Drafts_Test()
    {
        (await this.Drafts.SaveAsync(this.Actors.Guest, this.Actors.ForumId, null, Data("Subject", null, "text"))).Should().BeNull();

        this.Drafts.GetTopicDraft(this.Actors.Guest, this.Actors.ForumId).Should().BeNull();
        (await this.Resolve<IRepository<Draft>>().GetAsync(d => d.UserID == this.Actors.GuestId)).Should().BeEmpty();
    }

    [Test]
    [Description("The subject, the description and the text are cut to their maximum length")]
    public async Task Long_Texts_Are_Cut_Test()
    {
        var draft = await this.Drafts.SaveAsync(
                        this.Actors.Member,
                        this.Actors.ForumId,
                        null,
                        Data(new string('s', 150), new string('d', 300), new string('m', this.Board.BoardSettings.MaxPostSize + 10)));

        draft.Subject.Should().HaveLength(100);
        draft.Description.Should().HaveLength(255);
        draft.MessageText.Should().HaveLength(this.Board.BoardSettings.MaxPostSize);
    }

    [Test]
    [Description("A member deletes only an own draft")]
    public async Task Delete_Own_Draft_Only_Test()
    {
        var draft = await this.Drafts.SaveAsync(this.Actors.Member, this.Actors.ForumId, null, Data("Subject", null, "text"));

        (await this.Drafts.DeleteOwnAsync(this.Actors.Moderator, draft.ID)).Should().BeFalse();
        this.Drafts.GetTopicDraft(this.Actors.Member, this.Actors.ForumId).Should().NotBeNull();

        (await this.Drafts.DeleteOwnAsync(this.Actors.Member, draft.ID)).Should().BeTrue();
        this.Drafts.GetTopicDraft(this.Actors.Member, this.Actors.ForumId).Should().BeNull();
    }

    [Test]
    [Description("Erasing a topic removes the reply drafts of the topic, not the drafts of new topics")]
    public async Task Erase_Topic_Deletes_Reply_Drafts_Test()
    {
        var topic = this.Database.AddTopic(this.Actors.ForumId, this.Actors.ModeratorId);

        await this.Drafts.SaveAsync(this.Actors.Member, null, topic, Data(null, null, "reply"));
        await this.Drafts.SaveAsync(this.Actors.Member, this.Actors.ForumId, null, Data("New", null, "topic"));

        await this.Resolve<IRepository<Topic>>().DeleteAsync(this.Actors.ForumId, topic, true);

        this.Drafts.GetReplyDraft(this.Actors.Member, topic).Should().BeNull();
        this.Drafts.GetTopicDraft(this.Actors.Member, this.Actors.ForumId).Should().NotBeNull();
    }

    [Test]
    [Description("Moving the content of a forum to another forum moves the drafts of new topics too")]
    public async Task Move_Forum_Moves_Topic_Drafts_Test()
    {
        var target = this.Database.AddForum();

        await this.Drafts.SaveAsync(this.Actors.Member, this.Actors.ForumId, null, Data("New", null, "topic"));

        await this.Resolve<IRepository<Forum>>().MoveAsync(this.Actors.ForumId, target);

        this.Drafts.GetTopicDraft(this.Actors.Member, target).MessageText.Should().Be("topic");
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // the services are registered by the board context
    }

    private static DraftData Data(string subject, string description, string message)
    {
        return new DraftData { Subject = subject, Description = description, Message = message };
    }
}
