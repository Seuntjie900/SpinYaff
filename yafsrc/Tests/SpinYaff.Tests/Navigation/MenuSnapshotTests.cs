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

namespace SpinYaff.Tests.Navigation;

using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Encodings.Web;

using Autofac;

using Microsoft.AspNetCore.Html;

using NSubstitute;

using SpinYaff.Core.BasePages;
using SpinYaff.Core.Handlers;
using SpinYaff.Core.Model;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Pages;
using SpinYaff.Web.HtmlHelpers;

/// <summary>
/// The admin menu and the host menu stay as they were (the snapshots were written with the hand-written menus,
/// before they were built from the navigation items): every admin page as the current page, for a host admin, an
/// admin with the access to some pages (of the admin and of a group) and an admin without access.
/// </summary>
/// <remarks>Set the environment variable <c>YAF_RECORD_SNAPSHOTS</c> to write the snapshots again.</remarks>
[TestFixture]
[NonParallelizable]
public class MenuSnapshotTests
{
    private static readonly ForumPages[] Pages =
        [.. Enum.GetValues<ForumPages>().Where(p => p.ToString().StartsWith("Admin_", StringComparison.Ordinal) || p.ToString().StartsWith("Host_", StringComparison.Ordinal)), ForumPages.Index];

    [TestCase("host")]
    [TestCase("admin")]
    [TestCase("noaccess")]
    [Description("The admin menu for every admin page")]
    public async System.Threading.Tasks.Task Admin_Menu_Test(string user)
    {
        using var board = CreateBoard(user);

        var html = new StringBuilder();

        foreach (var page in Pages)
        {
            _ = new SnapshotPage(page);

            html.Append("== ").Append(page).AppendLine().AppendLine(Render(await AdminMenuHtmlHelper.AdminMenuAsync(null)));
        }

        Compare($"AdminMenu.{user}.html", html.ToString());
    }

    [Test]
    [Description("The host menu for every admin page")]
    public async System.Threading.Tasks.Task Host_Menu_Test()
    {
#if !DEBUG
        Assert.Ignore("the snapshot has the entry of the debug build");
#endif

        using var board = CreateBoard("host");

        var html = new StringBuilder();

        foreach (var page in Pages)
        {
            _ = new SnapshotPage(page);

            html.Append("== ").Append(page).AppendLine().AppendLine(Render(await HostMenuHtmlHelper.HostMenuAsync(null)));
        }

        Compare("HostMenu.host.html", html.ToString());
    }

    private static TestBoardContext CreateBoard(string user)
    {
        var localization = Substitute.For<ILocalization>();

        localization.GetText(Arg.Any<string>(), Arg.Any<string>())
            .Returns(ci => $"{ci.ArgAt<string>(0)}.{ci.ArgAt<string>(1)}");

        var backup = Substitute.For<IDatabaseBackupService>();

        backup.GetSupport().Returns(DbBackupSupport.Supported());

        var board = new TestBoardContext(
            b =>
            {
                b.RegisterType<LocalizationProvider>().AsSelf().SingleInstance();
                b.RegisterInstance(localization).As<ILocalization>();
                b.RegisterInstance(backup).As<IDatabaseBackupService>();
            },
            useDatabase: true);

        board.LinkBuilder.GetLink(Arg.Any<ForumPages>()).Returns(ci => Link(PageKey.From(ci.Arg<ForumPages>())));
        board.LinkBuilder.GetLink(Arg.Any<ForumPages>(), Arg.Any<object>())
            .Returns(ci => Link(PageKey.From(ci.Arg<ForumPages>()), ci.ArgAt<object>(1)));
        board.LinkBuilder.GetLink(Arg.Any<PageKey>(), Arg.Any<object>())
            .Returns(ci => Link(ci.Arg<PageKey>(), ci.ArgAt<object>(1)));

        var userId = board.Database.AddUser(
            "Admin",
            u => u.Flags |= user == "host" ? (int)UserFlags.Flags.IsHostAdmin : 0);

        if (user == "admin")
        {
            foreach (var page in new[] { "Admin_Admin", "Admin_Forums", "Admin_SpamLog", "Admin_Users", "Admin_Prune" })
            {
                board.Current.GetRepository<AdminPageUserAccess>().Save(userId, page);
            }

            var forumId = board.Database.AddForum();
            var groupId = board.Database.AddForumAccess(userId, forumId);

            board.Current.GetRepository<GroupPageAccess>().Save(groupId, "Admin_Tags");
        }

        board.LoginAs(userId);
        board.PageLoad.IsAdmin = true;
        board.Current.PageLinks = [];

        return board;
    }

    private static string Link(PageKey key, object values = null) =>
        values is null
            ? $"/{key.Value}"
            : $"/{key.Value}?{string.Join("&", values.GetType().GetProperties().Select(p => $"{p.Name}={p.GetValue(values)}"))}";

    private static string Render(IHtmlContent content)
    {
        using var writer = new StringWriter();

        content.WriteTo(writer, HtmlEncoder.Default);

        return writer.ToString();
    }

    private static void Compare(string name, string html, [CallerFilePath] string sourceFile = "")
    {
        var path = Path.Combine(Path.GetDirectoryName(sourceFile)!, "Snapshots", name);

        if (Environment.GetEnvironmentVariable("YAF_RECORD_SNAPSHOTS") is not null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, html);
            Assert.Ignore($"recorded {name}");
        }

        html.ReplaceLineEndings().Should().Be(File.ReadAllText(path).ReplaceLineEndings());
    }

    /// <summary>
    /// The current page.
    /// </summary>
    private sealed class SnapshotPage(ForumPages page) : ForumPage("DEFAULT", page);
}
