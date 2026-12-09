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

using Autofac;

using SpinYaff.Core.Handlers;
using SpinYaff.Core.Pages;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Pages;

/// <summary>
/// The page registry: the pages of the forum and the custom pages.
/// </summary>
[TestFixture]
[NonParallelizable]
public class PageRegistryTests
{
    [Test]
    [Description("The keys of the forum pages are their paths without the leading slash")]
    public void Page_Key_Test()
    {
        PageKey.From(ForumPages.Admin_Users).Value.Should().Be("Admin/Users");
        PageKey.From(ForumPages.Index).PagePath.Should().Be("/Index");
        new PageKey("admin/users").Should().Be(PageKey.From(ForumPages.Admin_Users), "keys are compared without case");
        new PageKey("admin/users").GetHashCode().Should().Be(PageKey.From(ForumPages.Admin_Users).GetHashCode());
        ((PageKey)"Content/Submit").ToString().Should().Be("Content/Submit");
    }

    [Test]
    [Description("A page model with the attribute registers itself")]
    public void Custom_Page_From_Attribute_Test()
    {
        var registry = TestPageRegistry.Instance;

        var descriptor = registry.Get(TestCustomPage.Key);

        descriptor.BuiltIn.Should().Be(ForumPages.Custom);
        descriptor.IsBuiltIn.Should().BeFalse();
        descriptor.Kind.Should().Be(PageKind.Custom);
        descriptor.TranslationPage.Should().Be("TEST_CUSTOM");
        descriptor.ModuleName.Should().Be("Test");
        descriptor.Security.Audience.Should().Be(PageAudience.Registered);
        descriptor.Security.IsProtected.Should().BeTrue();

        registry.TryGetByPath("/Test/Custom", out var byPath).Should().BeTrue();
        byPath.Should().BeSameAs(descriptor);

        // the module is the assembly when the attribute does not name it
        registry.Get(TestCustomAdminPage.Key).ModuleName.Should().Be(typeof(TestCustomAdminPage).Assembly.GetName().Name);
    }

    [Test]
    [Description("Unknown pages are not found")]
    public void Unknown_Page_Test()
    {
        var registry = TestPageRegistry.Instance;

        registry.TryGet("Nothing/Here", out _).Should().BeFalse();
        registry.TryGet(default, out _).Should().BeFalse();
        registry.TryGetByPath("/topic/1/name", out _).Should().BeFalse();
        registry.TryGetByPath(null, out _).Should().BeFalse();
        FluentActions.Invoking(() => registry.Get("Nothing/Here")).Should().Throw<KeyNotFoundException>();
    }

    [Test]
    [Description("A page provider adds pages in code")]
    public void Provider_Test()
    {
        var registry = PageRegistry.Create([], [new Provider(new PageDescriptor { Key = "Content/Review", ModuleName = "Content" })]);

        registry.Get("Content/Review").ModuleName.Should().Be("Content");
        registry.Get(ForumPages.Index).Key.Value.Should().Be("Index");
    }

    [Test]
    [Description("A key registered twice stops the startup, the message names both modules")]
    public void Duplicate_Key_Test()
    {
        FluentActions.Invoking(
                () => PageRegistry.Create(
                    [],
                    [
                        new Provider(new PageDescriptor { Key = "Content/Review", ModuleName = "Content" }),
                        new Provider(new PageDescriptor { Key = "content/review", ModuleName = "Other" })
                    ])).Should().Throw<InvalidOperationException>().WithMessage("*Content*Other*");

        FluentActions.Invoking(
                () => PageRegistry.Create([], [new Provider(new PageDescriptor { Key = "Admin/Users", ModuleName = "Content" })]))
            .Should().Throw<InvalidOperationException>().WithMessage("*the forum*Content*");

        FluentActions.Invoking(() => PageRegistry.Create([], [new Provider(new PageDescriptor())]))
            .Should().Throw<InvalidOperationException>();
    }

    [Test]
    [Description("A custom page gets its descriptor and translation page from the registry")]
    public void Custom_Page_Model_Test()
    {
        using var board = new TestBoardContext(b => b.RegisterType<LocalizationProvider>().AsSelf().SingleInstance());

        board.Current.PageLinks = [];

        var page = new TestCustomPage();

        page.PageName.Should().Be(ForumPages.Custom);
        page.PageKey.Should().Be(new PageKey(TestCustomPage.Key));
        page.Descriptor.TranslationPage.Should().Be("TEST_CUSTOM");
        page.Descriptor.Security.Audience.Should().Be(PageAudience.Registered);
        page.Descriptor.IsAdminPage.Should().BeFalse();
        board.Current.CurrentForumPage.Should().BeSameAs(page);
        board.Resolve<LocalizationProvider>().TranslationPage.Should().Be("TEST_CUSTOM");

        var admin = new TestCustomAdminPage();

        admin.Descriptor.IsAdminPage.Should().BeTrue();
        admin.Descriptor.Security.Audience.Should().Be(PageAudience.Admin);
    }

    /// <summary>
    /// A page provider.
    /// </summary>
    /// <param name="descriptors">The pages.</param>
    private sealed class Provider(params PageDescriptor[] descriptors) : IPageDescriptorProvider
    {
        public IEnumerable<PageDescriptor> GetDescriptors() => descriptors;
    }
}
