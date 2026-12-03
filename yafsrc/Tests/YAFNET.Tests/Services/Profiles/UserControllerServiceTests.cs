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

namespace YAF.Tests.Services.Profiles;

using System.Linq;
using System.Threading.Tasks;

using Autofac;

using ServiceStack.OrmLite;

using YAF.Core.Services.Profiles;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;

/// <summary>
/// The service methods of the attachment, avatar and user controllers: the own attachments of the editor, the
/// download and the user search of the mentions.
/// </summary>
[TestFixture]
public class UserControllerServiceTests : ServiceTestBase
{
    [Test]
    public async Task The_Own_Attachments()
    {
        var attachments = this.Resolve<IAttachmentService>();

        var own = attachments.Save(this.Actors.Member, "a.txt", 3, "text/plain", [1, 2, 3]);
        var other = attachments.Save(this.Actors.Admin, "b.txt", 3, "text/plain", [1, 2, 3]);

        attachments.GetOwnPaged(this.Actors.Member, 0, 10).Select(a => a.ID).Should().Equal(own);
        attachments.CountOwn(this.Actors.Member).Should().Be(1);
        attachments.GetOwn(this.Actors.Member, [own, other]).Select(a => a.ID).Should().Equal(own);

        await attachments.IncrementDownloadAsync(own);

        (await attachments.GetAsync(own)).Downloads.Should().Be(1);
        (await attachments.GetAsync(9999)).Should().BeNull();
    }

    [Test]
    public async Task Find_The_Users_Of_The_Board()
    {
        var members = this.Resolve<IMemberQueryService>();

        var tom = this.Database.AddUser("Tommy", u => u.DisplayName = "Display Tommy");
        this.Database.AddUser("Tomas", u => u.BoardID = 2);

        this.Board.BoardSettings.EnableDisplayName = false;
        (await members.FindUsersAsync(this.Actors.Member, "Tom")).Select(u => u.ID).Should().Equal(tom);

        this.Board.BoardSettings.EnableDisplayName = true;
        (await members.FindUsersAsync(this.Actors.Member, "Tom")).Should().BeEmpty();
        (await members.FindUsersAsync(this.Actors.Member, "Display")).Select(u => u.ID).Should().Equal(tom);
    }

    protected override void RegisterServices(ContainerBuilder builder)
    {
        builder.RegisterType<AttachmentService>().As<IAttachmentService>().InstancePerLifetimeScope();
        builder.RegisterType<MemberQueryService>().As<IMemberQueryService>().InstancePerLifetimeScope();
    }
}
