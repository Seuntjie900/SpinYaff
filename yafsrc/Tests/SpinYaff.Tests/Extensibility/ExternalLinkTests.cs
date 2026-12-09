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

namespace SpinYaff.Tests.Extensibility;

using System.Threading.Tasks;

using Autofac;

using NSubstitute;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Core.Services;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Posting;

/// <summary>
/// The links of the entities of extensions to topics and attachments: posting, the backlink, deleting.
/// </summary>
[TestFixture]
public class ExternalLinkTests : ServiceTestBase
{
    private static readonly ExternalLinkRef Submission = new("Content", "Submission", "42");

    private IExternalLinkRenderer renderer;

    private IExternalLinkService Links => this.Resolve<IExternalLinkService>();

    [Test]
    [Description("A topic created with an external link is linked to the entity, a reply ignores it")]
    public async Task Posting_Links_The_New_Topic()
    {
        this.Board.BoardSettings.PostFloodDelay = 0;
        this.Board.BoardSettings.MaxPostSize = 1000;

        var result = await this.Resolve<IPostingService>().CreateTopicAsync(
                         this.Actors.Member,
                         new NewTopicCommand(this.Actors.ForumId, "Review: 42", null, null, "Discuss it", 0, false, false, null, null),
                         new PostingOptions { ExternalLink = Submission });

        result.Succeeded.Should().BeTrue();

        (await this.Links.GetTopicIdAsync(Submission)).Should().Be(result.Value.Topic.ID);

        var link = await this.Links.GetByTopicAsync(result.Value.Topic.ID);
        link.Entity.Should().Be(Submission);
        link.BoardID.Should().Be(TestDatabase.BoardId);

        (await this.Links.GetTopicIdAsync(Submission with { EntityKey = "43" })).Should().BeNull();
    }

    [Test]
    [Description("The backlink of a topic comes from the first renderer that accepts the link")]
    public async Task Backlink_Test()
    {
        var topicId = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId);

        (await this.Links.GetBacklinkAsync(topicId)).Should().BeNull("no link");

        await this.Links.LinkTopicAsync(Submission, topicId);
        await this.Links.LinkTopicAsync(Submission, topicId);

        this.Board.Current.GetRepository<ExternalLink>().Count(l => l.TopicID == topicId).Should().Be(1, "linked once");

        (await this.Links.GetBacklinkAsync(topicId)).Should().BeNull("no renderer accepts the link");

        this.renderer.CanRender(Arg.Is<ExternalLink>(l => l.ExtensionName == "Content")).Returns(true);
        this.renderer.GetBacklinkAsync(Arg.Any<ExternalLink>()).Returns(new ExternalBacklink("Submission 42", "/content/42"));

        (await this.Links.GetBacklinkAsync(topicId)).Should().Be(new ExternalBacklink("Submission 42", "/content/42"));
    }

    [Test]
    [Description("Deleting a topic raises the event with the links; erasing it removes the links")]
    public async Task Delete_Topic_Test()
    {
        var topicId = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId);
        this.Database.AddMessage(topicId, this.Actors.MemberId, "First post");

        await this.Links.LinkTopicAsync(Submission, topicId);

        await this.Board.Current.GetRepository<Topic>().DeleteAsync(this.Actors.ForumId, topicId, false);

        var deleted = this.Board.Events.OfType<TopicDeletedEvent>().Should().ContainSingle().Subject;
        deleted.Erased.Should().BeFalse();
        deleted.Links.Should().ContainSingle().Which.Entity.Should().Be(Submission);
        (await this.Links.GetTopicIdAsync(Submission)).Should().Be(topicId, "a topic marked as deleted keeps its link");

        await this.Board.Current.GetRepository<Topic>().DeleteAsync(this.Actors.ForumId, topicId, true);

        // erasing the last post of a topic erases the topic too, so the event can come more than once
        this.Board.Events.OfType<TopicDeletedEvent>().Where(e => e.Erased).Should()
            .Contain(e => e.Links.Count == 1 && e.Links[0].Entity == Submission);
        (await this.Links.GetTopicIdAsync(Submission)).Should().BeNull("the link of an erased topic is removed");
        (await this.Board.Current.GetRepository<Topic>().GetByIdAsync(topicId)).Should().BeNull();
    }

    [Test]
    [Description("An attachment of an entity keeps MessageID 0, deleting it removes its link")]
    public async Task Attachment_Test()
    {
        var attachmentId = this.Board.Current.GetRepository<Attachment>()
            .Save(this.Actors.MemberId, "design.pdf", 10, "application/pdf", [1, 2, 3]);

        await this.Links.LinkAttachmentAsync(Submission, attachmentId);

        (await this.Links.GetAttachmentIdsAsync(Submission)).Should().Equal(attachmentId);
        (await this.Board.Current.GetRepository<Attachment>().GetByIdAsync(attachmentId)).MessageID.Should().Be(0);

        this.Board.Current.GetRepository<Attachment>().Delete(attachmentId);

        (await this.Links.GetAttachmentIdsAsync(Submission)).Should().BeEmpty();
    }

    [Test]
    [Description("Unlink removes the links of an entity, or only the link to one topic")]
    public async Task Unlink_Test()
    {
        var first = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId, "First");
        var second = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId, "Second");

        await this.Links.LinkTopicAsync(Submission, first);
        await this.Links.LinkTopicAsync(Submission, second);

        (await this.Links.UnlinkAsync(Submission, first)).Should().Be(1);
        (await this.Links.GetTopicIdAsync(Submission)).Should().Be(second);
        (await this.Links.UnlinkAsync(Submission)).Should().Be(1);
        (await this.Links.GetTopicIdAsync(Submission)).Should().BeNull();
        (await this.Links.UnlinkAsync(Submission)).Should().Be(0);
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        this.renderer = Substitute.For<IExternalLinkRenderer>();

        builder.RegisterType<ExternalLinkService>().As<IExternalLinkService>().InstancePerLifetimeScope();
        builder.RegisterInstance(this.renderer).As<IExternalLinkRenderer>();
        builder.RegisterInstance(Substitute.For<ISpamCheck>()).As<ISpamCheck>();
        builder.RegisterInstance(Substitute.For<IAspNetUsersHelper>()).As<IAspNetUsersHelper>();
        builder.RegisterInstance(Substitute.For<IActivityStream>()).As<IActivityStream>();
        builder.RegisterInstance(Substitute.For<IUserDisplayName>()).As<IUserDisplayName>();
    }
}
