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

namespace SpinYaff.Tests.TestInfrastructure;

using SpinYaff.Core.BasePages;
using SpinYaff.Core.Pages;
using SpinYaff.Types.Pages;

/// <summary>
/// The page registry of the tests: the pages of the forum and the custom test pages of this assembly.
/// </summary>
public static class TestPageRegistry
{
    /// <summary>
    /// The registry.
    /// </summary>
    private readonly static Lazy<PageRegistry> Registry = new(() => PageRegistry.Create([typeof(TestPageRegistry).Assembly]));

    /// <summary>
    /// Gets the registry.
    /// </summary>
    public static IPageRegistry Instance => Registry.Value;
}

/// <summary>
/// A custom page for registered users.
/// </summary>
[ForumPageDescriptor(Key, TranslationPage = "TEST_CUSTOM", Audience = PageAudience.Registered, ModuleName = "Test")]
public class TestCustomPage() : CustomForumPage(Key)
{
    /// <summary>
    /// The key of the page.
    /// </summary>
    public const string Key = "Test/Custom";
}

/// <summary>
/// A custom admin page.
/// </summary>
[ForumPageDescriptor(Key, Kind = PageKind.Admin, Audience = PageAudience.Admin, AdminPageAccessGrantable = true)]
public class TestCustomAdminPage() : CustomForumPage(Key)
{
    /// <summary>
    /// The key of the page.
    /// </summary>
    public const string Key = "Test/Admin";
}

/// <summary>
/// A custom page at the root of the application (outside the area of the forum), with a short route and a location
/// text.
/// </summary>
[ForumPageDescriptor(Key, TranslationPage = "TEST_ROOT", Area = "", ShortRouteSegment = "root", LocationTextTag = "VIEWING")]
public class TestCustomRootPage() : CustomForumPage(Key)
{
    /// <summary>
    /// The key of the page.
    /// </summary>
    public const string Key = "Test/Root";
}
