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

namespace YAF.Tests.Architecture;

using System.IO;
using System.Text.RegularExpressions;

/// <summary>
/// The page code-behinds must not access the database directly (workstream 20 moves that into services).
/// Until part 20-13, the pages that still do are listed in <c>PageDataAccessAllowList.txt</c>; the list may only shrink.
/// </summary>
[TestFixture]
public class PageDataAccessTests
{
    /// <summary>
    /// Direct data access in a page: a repository or the database access object.
    /// </summary>
    private static readonly Regex DataAccess = new(@"GetRepository<|\bIDbAccess\b", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    private string sourceRoot;

    [OneTimeSetUp]
    public void FindSourceRoot()
    {
        // the tests run from yafsrc/Tests/YAFNET.Tests/bin/<configuration>/<framework>
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "YetAnotherForum.NET", "Pages")))
        {
            directory = directory.Parent;
        }

        if (directory is null)
        {
            Assert.Ignore("The source of YetAnotherForum.NET is not available next to the test binaries.");
        }

        this.sourceRoot = directory.FullName;
    }

    [Test]
    public void Only_Allow_Listed_Pages_Access_The_Database()
    {
        var offenders = this.GetPagesWithDataAccess();
        var allowList = this.ReadAllowList();

        offenders.Except(allowList, StringComparer.OrdinalIgnoreCase).Should().BeEmpty(
            "new page code must call a service, not GetRepository<T>() / IDbAccess (see docs/refactor-plan/20-services-overview.md)");
    }

    [Test]
    public void Allow_List_Has_No_Stale_Entries()
    {
        var offenders = this.GetPagesWithDataAccess();
        var allowList = this.ReadAllowList();

        allowList.Except(offenders, StringComparer.OrdinalIgnoreCase).Should().BeEmpty(
            "pages that no longer access the database must be removed from PageDataAccessAllowList.txt");
    }

    private List<string> GetPagesWithDataAccess()
    {
        var pages = Path.Combine(this.sourceRoot, "YetAnotherForum.NET", "Pages");

        return [.. Directory.EnumerateFiles(pages, "*.cshtml.cs", SearchOption.AllDirectories)
            .Where(file => DataAccess.IsMatch(File.ReadAllText(file)))
            .Select(file => Path.GetRelativePath(pages, file).Replace('\\', '/'))
            .Order(StringComparer.OrdinalIgnoreCase)];
    }

    private List<string> ReadAllowList()
    {
        var file = Path.Combine(this.sourceRoot, "Tests", "YAFNET.Tests", "Architecture", "PageDataAccessAllowList.txt");

        return [.. File.ReadAllLines(file)
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'))];
    }
}
