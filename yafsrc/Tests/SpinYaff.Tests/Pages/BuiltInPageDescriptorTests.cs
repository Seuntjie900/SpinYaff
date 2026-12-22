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

namespace SpinYaff.Tests.Pages;

using System.IO;

using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using SpinYaff.Configuration;
using SpinYaff.Core.Pages;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Pages;

/// <summary>
/// The descriptors of the forum pages say what the page classes say: for every page model in
/// <c>YetAnotherForum.NET/Pages</c> its base class (<c>ForumPage</c>, <c>ForumPageRegistered</c>, <c>ProfilePage</c>,
/// <c>AccountPage</c>, <c>ModerateForumPage</c>, <c>AdminPage</c>) and its translation page are read from the source.
/// </summary>
[TestFixture]
public class BuiltInPageDescriptorTests
{
    /// <summary>
    /// The page classes of the forum.
    /// </summary>
    private List<PageClass> pages;

    [OneTimeSetUp]
    public void ReadPages()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "SpinYaff", "Pages")))
        {
            directory = directory.Parent;
        }

        if (directory is null)
        {
            Assert.Ignore("The source of the pages was not found.");
        }

        this.pages =
        [
            .. Directory.EnumerateFiles(
                    Path.Combine(directory.FullName, "SpinYaff", "Pages"),
                    "*.cshtml.cs",
                    SearchOption.AllDirectories).SelectMany(ReadPageClasses)
        ];
    }

    [Test]
    [Description("The page classes were found")]
    public void Pages_Found_Test()
    {
        this.pages.Should().HaveCountGreaterThan(100);
        this.pages.Select(p => p.Page).Should().Contain(ForumPages.Admin_Users);
    }

    [Test]
    [Description("Every page of the forum has a descriptor with its key, and only Custom has none")]
    public void Every_Page_Has_A_Descriptor_Test()
    {
        var registry = PageRegistry.Create([]);

        foreach (var page in Enum.GetValues<ForumPages>().Where(p => p != ForumPages.Custom))
        {
            var descriptor = registry.Get(page);

            descriptor.BuiltIn.Should().Be(page);
            descriptor.Key.Value.Should().Be(page.ToString().Replace('_', '/'));
            descriptor.Key.PagePath.Should().Be(page.GetPageName());
            registry.TryGetByPath(page.GetPageName(), out var byPath).Should().BeTrue();
            byPath.Should().BeSameAs(descriptor);
        }

        registry.All.Should().HaveCount(Enum.GetValues<ForumPages>().Length - 1);
        FluentActions.Invoking(() => registry.Get(ForumPages.Custom)).Should().Throw<KeyNotFoundException>();
    }

    [Test]
    [Description("The descriptor of each page matches the base class and translation page of its page class")]
    public void Descriptor_Matches_Page_Class_Test()
    {
        var errors = new List<string>();

        foreach (var page in this.pages)
        {
            var descriptor = BuiltInPageDescriptorProvider.Create(page.Page);
            var security = descriptor.Security;

            var hostAdmin = page.Page.IsHostAdminPage();

            var (kind, audience) = page.BaseClass switch
            {
                "AccountPage" => (PageKind.Account, PageAudience.Everyone),
                "AdminPage" => hostAdmin
                                   ? (PageKind.HostAdmin, PageAudience.HostAdmin)
                                   : (PageKind.Admin, PageAudience.Admin),
                "ForumPageRegistered" => (PageKind.Forum, PageAudience.Registered),
                "ProfilePage" => (PageKind.Profile, PageAudience.Registered),
                "ModerateForumPage" => (PageKind.Moderate, PageAudience.Moderator),
                _ => (PageKind.Forum, PageAudience.Everyone)
            };

            var isAccountPage = page.BaseClass == "AccountPage";
            // the cookies and privacy pages overrode IsProtected before the security came from the descriptors (30-03)
            var isProtected = !isAccountPage && page.Page is not (ForumPages.Cookies or ForumPages.Privacy);
            var grantable = page.BaseClass == "AdminPage" && !hostAdmin && page.Page != ForumPages.Admin_Admin;

            Check(descriptor.Kind, kind, nameof(descriptor.Kind));
            Check(security.Audience, audience, nameof(security.Audience));
            Check(security.IsAccountPage, isAccountPage, nameof(security.IsAccountPage));
            Check(security.IsProtected, isProtected, nameof(security.IsProtected));
            Check(security.AdminPageAccessGrantable, grantable, nameof(security.AdminPageAccessGrantable));
            Check(descriptor.TranslationPage, page.TranslationPage, nameof(descriptor.TranslationPage));

            continue;

            void Check<T>(T actual, T expected, string what)
            {
                if (!Equals(actual, expected))
                {
                    errors.Add($"{page.File} ({page.Page}): {what} is {actual}, the page class says {expected}");
                }
            }
        }

        errors.Should().BeEmpty();
    }

    [Test]
    [Description("The board settings of the view permissions exist (int properties of the board settings)")]
    public void View_Permission_Settings_Exist_Test()
    {
        var settings = PageRegistry.Create([]).All.Select(d => d.Security.ViewPermissionSetting).Where(s => s is not null)
            .Distinct().ToList();

        // ShowCalendarTo: the Calendar page (upstream YAF.NET 84ebda62ac), PrintTopicViewPermissions: the print view
        // of a topic (upstream YAF.NET e230dcbec2)
        settings.Should().HaveCount(6);

        foreach (var setting in settings)
        {
            typeof(BoardSettings).GetProperty(setting)?.PropertyType.Should().Be<int>(setting);
        }
    }

    /// <summary>
    /// Reads the page classes of a file.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <returns>The page classes.</returns>
    private static IEnumerable<PageClass> ReadPageClasses(string file)
    {
        var root = CSharpSyntaxTree.ParseText(File.ReadAllText(file)).GetCompilationUnitRoot();

        foreach (var type in root.DescendantNodes().OfType<ClassDeclarationSyntax>())
        {
            var baseClass = type.BaseList?.Types.Select(t => t.Type.ToString()).FirstOrDefault();

            if (baseClass is not ("ForumPage" or "ForumPageRegistered" or "ProfilePage" or "AccountPage"
                or "ModerateForumPage" or "AdminPage"))
            {
                continue;
            }

            var arguments = type.Members.OfType<ConstructorDeclarationSyntax>().Select(c => c.Initializer)
                .FirstOrDefault(i => i is not null)?.ArgumentList.Arguments;

            var page = arguments?.Select(a => a.Expression).OfType<MemberAccessExpressionSyntax>()
                .FirstOrDefault(m => m.Expression.ToString() == nameof(ForumPages))?.Name.Identifier.Text;

            if (page is null)
            {
                continue;
            }

            var translationPage = arguments.Value.Select(a => a.Expression).OfType<LiteralExpressionSyntax>()
                .Select(l => l.Token.ValueText).FirstOrDefault();

            yield return new PageClass(
                Path.GetFileName(file),
                Enum.Parse<ForumPages>(page),
                baseClass,
                translationPage);
        }
    }

    /// <summary>
    /// A page class.
    /// </summary>
    private sealed record PageClass(string File, ForumPages Page, string BaseClass, string TranslationPage);
}
