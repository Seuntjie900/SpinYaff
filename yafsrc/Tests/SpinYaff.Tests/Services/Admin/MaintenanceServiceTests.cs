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

namespace SpinYaff.Tests.Services.Admin;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Autofac;

using MimeKit;

using NSubstitute;


using SpinYaff.Core.Services.Admin;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// <see cref="IMaintenanceService"/>, <see cref="IEventLogService"/> and <see cref="IMailAdminService"/>.
/// </summary>
[TestFixture]
public class MaintenanceServiceTests : ServiceTestBase
{
    private readonly IMailService mail = Substitute.For<IMailService>();

    [Test]
    public void Only_Host_Admins_Maintain_The_Database()
    {
        var maintenance = this.Resolve<IMaintenanceService>();

        maintenance.Invoking(m => m.GetServerInfo(this.Actors.Admin)).Should().Throw<UnauthorizedAccessException>();
        maintenance.RunSql(this.Actors.Admin, "select 1").Failure.Should().Be(ServiceFailure.AccessDenied);

        maintenance.GetServerInfo(this.Actors.HostAdmin).ServerName.Should().NotBeNullOrEmpty();

        var result = maintenance.RunSql(this.Actors.HostAdmin, " select 1 ");

        result.Succeeded.Should().BeTrue();
        result.Value.Should().NotBeNull();
    }

    [Test]
    public async Task The_Event_Log_Of_The_Board()
    {
        var log = this.Resolve<IEventLogService>();
        var now = DateTime.UtcNow;

        int entry;

        using (var db = this.Database.Open())
        {
            entry = (int)db.Insert(
                new EventLog { BoardID = TestDatabase.BoardId, EventTime = now, Source = "Test", Description = "a", Type = (int)EventLogTypes.Error },
                true);
            db.Insert(new EventLog { BoardID = TestDatabase.BoardId, EventTime = now, Source = "Test", Description = "b", Type = (int)EventLogTypes.SpamBotDetected });
            db.Insert(new EventLog { BoardID = 2, EventTime = now, Source = "Test", Description = "c", Type = (int)EventLogTypes.Error });
        }

        var counts = log.CountByType(this.Actors.Admin, now.AddDays(-1), now.AddDays(1));

        counts[(int)EventLogTypes.Error].Should().Be(1);

        log.ListPaged(this.Actors.Admin, 0, 10, now.AddDays(-1), now.AddDays(1), null).Should().HaveCount(2);
        log.ListPaged(this.Actors.Admin, 0, 10, now.AddDays(-1), now.AddDays(1), null, spamOnly: true).Should().ContainSingle();

        // a spam delete keeps the other entries
        (await log.DeleteAsync(this.Actors.Admin, entry, spamOnly: true)).Should().Be(0);
        (await log.DeleteAsync(this.Actors.Admin, entry)).Should().Be(1);
        (await log.DeleteAsync(this.Actors.Admin, null)).Should().Be(1);

        using var db2 = this.Database.Open();

        db2.Count<EventLog>().Should().Be(1);
    }

    [Test]
    public async Task Mail_To_The_Members_Of_A_Role()
    {
        var mails = this.Resolve<IMailAdminService>();

        int empty, other;

        using (var db = this.Database.Open())
        {
            empty = (int)db.Insert(new Group { BoardID = TestDatabase.BoardId, Name = "Empty", SortOrder = 1 }, true);
            other = (int)db.Insert(new Group { BoardID = 2, Name = "Other", SortOrder = 1 }, true);
        }

        var role = this.Database.AddForumAccess(this.Actors.MemberId, this.Actors.ForumId);

        mails.GetRoles(this.Actors.Admin).Should().Contain(r => r.Id == role && r.Recipients == 1)
            .And.Contain(r => r.Id == empty && r.Recipients == 0)
            .And.NotContain(r => r.Id == other);

        (await mails.SendToRoleAsync(this.Actors.Admin, other, "Hi", "Text")).Failure.Should().Be(ServiceFailure.AccessDenied);
        (await mails.SendToRoleAsync(this.Actors.Admin, empty, "Hi", "Text")).Error
            .Should().BeEquivalentTo(new { Page = "ADMIN_MAIL", Tag = "MSG_NO_RECIPIENTS" });

        (await mails.SendToRoleAsync(this.Actors.Admin, role, "Hi", "Text")).Value.Should().Be(1);
        await this.mail.Received(1).SendAllAsync(Arg.Is<IEnumerable<MimeMessage>>(m => m.Count() == 1));

        this.mail.SendAllAsync(Arg.Any<IEnumerable<MimeMessage>>()).Returns(Task.FromException(new InvalidOperationException("No server")));

        var failed = await mails.SendToRoleAsync(this.Actors.Admin, role, "Hi", "Text");

        failed.Severity.Should().Be(MessageTypes.danger);
        failed.Error.Tag.Should().Be("No server");
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<MaintenanceService>().As<IMaintenanceService>().InstancePerLifetimeScope();
        builder.RegisterType<EventLogService>().As<IEventLogService>().InstancePerLifetimeScope();
        builder.RegisterType<MailAdminService>().As<IMailAdminService>().InstancePerLifetimeScope();
        builder.RegisterInstance(this.mail).As<IMailService>();
    }
}
