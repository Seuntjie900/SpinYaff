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

namespace SpinYaff.Tests.Data;

using System;
using System.Threading.Tasks;

using Autofac;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The auto-lock of topics (upstream YAF.NET TopicAutoLockTests).
/// </summary>
[TestFixture]
public class TopicAutoLockTests : ServiceTestBase
{
    private readonly DateTime now = DateTime.UtcNow;

    private IRepository<Topic> Topics => this.Resolve<IRepository<Topic>>();

    [Test]
    [Description("Topics without a new post for the days of the forum are locked, sticky topics, newer topics and other forums not")]
    public async Task Lock_Inactive_Topics_Test()
    {
        await this.SetForumAsync(this.Actors.ForumId, 30, null);
        var other = this.Database.AddForum("No auto-lock");

        var old = this.AddTopic(this.Actors.ForumId, 40);
        var oldSticky = this.AddTopic(this.Actors.ForumId, 40, t => t.Priority = 1);
        var recent = this.AddTopic(this.Actors.ForumId, 10);
        var otherForum = this.AddTopic(other, 40);
        var neverPosted = this.AddTopic(this.Actors.ForumId, 40, t => t.LastPosted = null);

        (await this.Topics.AutoLockAsync(this.now)).Should().Be(2);

        this.IsLocked(old).Should().BeTrue();
        this.IsLocked(neverPosted).Should().BeTrue("the date of the topic counts when it has no last post");
        this.IsLocked(oldSticky).Should().BeFalse("sticky topics and announcements stay open");
        this.IsLocked(recent).Should().BeFalse();
        this.IsLocked(otherForum).Should().BeFalse();

        (await this.Topics.AutoLockAsync(this.now)).Should().Be(0, "locked topics are skipped");
    }

    [Test]
    [Description("Solved topics are locked the days of the forum after their last post, deleted and moved topics are skipped; the other flags stay")]
    public async Task Lock_Solved_Topics_Test()
    {
        await this.SetForumAsync(this.Actors.ForumId, null, 7);

        var solved = this.AddTopic(this.Actors.ForumId, 8, t => t.AnswerMessageId = 1);
        var solvedRecent = this.AddTopic(this.Actors.ForumId, 3, t => t.AnswerMessageId = 1);
        var unsolved = this.AddTopic(this.Actors.ForumId, 8);
        var deleted = this.AddTopic(this.Actors.ForumId, 8, t => { t.AnswerMessageId = 1; t.Flags |= 8; });
        var moved = this.AddTopic(this.Actors.ForumId, 8, t => { t.AnswerMessageId = 1; t.TopicMovedID = solved; });
        var persistent = this.AddTopic(this.Actors.ForumId, 8, t => { t.AnswerMessageId = 1; t.Flags |= 512; });

        (await this.Topics.AutoLockAsync(this.now)).Should().Be(2);

        this.IsLocked(solved).Should().BeTrue();
        this.IsLocked(persistent).Should().BeTrue();
        (this.Topics.GetById(persistent).Flags & 512).Should().Be(512, "the other flags stay");
        this.IsLocked(solvedRecent).Should().BeFalse();
        this.IsLocked(unsolved).Should().BeFalse();
        this.IsLocked(deleted).Should().BeFalse();
        this.IsLocked(moved).Should().BeFalse();
    }

    [Test]
    [Description("A topic that matches both settings is locked once")]
    public async Task Both_Settings_Test()
    {
        await this.SetForumAsync(this.Actors.ForumId, 30, 7);

        var both = this.AddTopic(this.Actors.ForumId, 40, t => t.AnswerMessageId = 1);

        (await this.Topics.AutoLockAsync(this.now)).Should().Be(1);
        this.IsLocked(both).Should().BeTrue();
    }

    [Test]
    [Description("Edit Forum saves the settings; 0 or none is never, at most 3650 days")]
    public async Task Save_Forum_Settings_Test()
    {
        var service = this.Resolve<IForumAdminService>();
        var forum = this.Resolve<IRepository<Forum>>().GetById(this.Actors.ForumId);

        var command = new SaveForumCommand(
                          forum.ID,
                          false,
                          forum.CategoryID,
                          forum.ParentID,
                          forum.Name,
                          forum.Description ?? string.Empty,
                          forum.SortOrder,
                          false,
                          false,
                          false,
                          false,
                          null,
                          false,
                          null,
                          null,
                          null,
                          null,
                          []) { AutoLockDays = 99999, AutoLockSolvedDays = 0 };

        (await service.SaveAsync(this.Actors.Admin, command)).Succeeded.Should().BeTrue();

        forum = this.Resolve<IRepository<Forum>>().GetById(this.Actors.ForumId);

        forum.AutoLockDays.Should().Be(3650);
        forum.AutoLockSolvedDays.Should().BeNull();
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // the services are registered by the board context
    }

    private Task SetForumAsync(int forumId, int? days, int? solvedDays)
    {
        return this.Resolve<IRepository<Forum>>().UpdateOnlyAsync(
            () => new Forum { AutoLockDays = days, AutoLockSolvedDays = solvedDays },
            f => f.ID == forumId);
    }

    private int AddTopic(int forumId, int daysAgo, Action<Topic> configure = null)
    {
        var posted = this.now.AddDays(-daysAgo);

        return this.Database.AddTopic(
            forumId,
            this.Actors.MemberId,
            $"Topic {Guid.NewGuid():N}",
            t =>
                {
                    t.Posted = posted;
                    t.LastPosted = posted;
                    configure?.Invoke(t);
                });
    }

    private bool IsLocked(int topicId)
    {
        return (this.Topics.GetById(topicId).Flags & 1) == 1;
    }
}
