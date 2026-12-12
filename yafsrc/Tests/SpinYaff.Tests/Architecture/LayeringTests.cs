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

namespace SpinYaff.Tests.Architecture;

using System.IO;
using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

/// <summary>
/// The pages, their views, the controllers and the view components must not access the database directly: they call
/// the services (workstream 20). The check parses the source files with Roslyn, so comments and strings don't count,
/// and it finds the repository extension methods through the repository they are called on. The Razor views
/// (<c>.cshtml</c>) are not C#: their tokens are checked instead (without the Razor comments).
/// </summary>
[TestFixture]
public class LayeringTests
{
    /// <summary>
    /// The folders that must use the services, with the pattern of their source files.
    /// </summary>
    private static readonly (string Folder, string Pattern)[] Layers =
    [
        ("SpinYaff/Pages", "*.cs"),
        ("SpinYaff/ViewComponents", "*.cs"),
        ("SpinYaff.Core/Controllers", "*.cs"),
        ("SpinYaff.UI/SpinYaff.RazorPages/Areas/Forums/Pages", "*.cs"),
        ("SpinYaff.UI/SpinYaff.RazorPages/ViewComponents", "*.cs")
    ];

    /// <summary>
    /// The folders of the Razor views (the pages, the partials and the views of the view components).
    /// </summary>
    private static readonly string[] ViewFolders =
    [
        "SpinYaff/Pages",
        "SpinYaff.UI/SpinYaff.RazorPages/Areas/Forums/Pages"
    ];

    /// <summary>
    /// A Razor comment (<c>@* ... *@</c>).
    /// </summary>
    private static readonly Regex RazorComment = new(@"@\*.*?\*@", RegexOptions.Singleline | RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    /// <summary>
    /// The generic names of the direct data access: a repository (its extension methods need one).
    /// </summary>
    private static readonly HashSet<string> GenericNames = ["GetRepository", "IRepository"];

    /// <summary>
    /// The names of the database access object (the type and the property of the repositories and base classes).
    /// </summary>
    private static readonly HashSet<string> Identifiers = ["IDbAccess", "DbAccess"];

    private string sourceRoot;

    [OneTimeSetUp]
    public void FindSourceRoot()
    {
        // the tests run from yafsrc/Tests/SpinYaff.Tests/bin/<configuration>/<framework>
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "SpinYaff", "Pages")))
        {
            directory = directory.Parent;
        }

        if (directory is null)
        {
            Assert.Ignore("The source of the SpinYaff web project is not available next to the test binaries.");
        }

        this.sourceRoot = directory.FullName;
    }

    [Test]
    public void Pages_Controllers_And_View_Components_Do_Not_Access_The_Database()
    {
        var files = this.GetSourceFiles();

        files.Should().HaveCountGreaterThan(100, "the source files of the layers are found");

        var offenders = files.SelectMany(
            file => FindDataAccess(File.ReadAllText(file))
                .Select(hit => $"{Path.GetRelativePath(this.sourceRoot, file).Replace('\\', '/')}:{hit}")).ToList();

        offenders.Should().BeEmpty(
            "pages, controllers and view components call a service, not GetRepository<T>() / IRepository<T> / IDbAccess (see docs/refactor-plan/services-catalogue.md)");
    }

    [Test]
    public void Views_Do_Not_Access_The_Database()
    {
        var files = this.GetViewFiles();

        files.Should().HaveCountGreaterThan(100, "the views are found");

        var offenders = files.SelectMany(
            file => FindDataAccessInView(File.ReadAllText(file))
                .Select(hit => $"{Path.GetRelativePath(this.sourceRoot, file).Replace('\\', '/')}:{hit}")).ToList();

        offenders.Should().BeEmpty(
            "views call a service, not GetRepository<T>() / IRepository<T> / IDbAccess (see docs/refactor-plan/services-catalogue.md)");
    }

    [Test]
    public void The_View_Check_Finds_The_Data_Access_But_Not_Razor_Comments()
    {
        string[] lines =
        [
            "@inject BoardContext Current",
            "@* Current.GetRepository<User>() in a comment *@",
            "@{",
            "    var users = Current.GetRepository<User>().Get(u => u.ID == 1);",
            "}",
            "<p>@Model.GetRepository<Topic>().Count()</p>",
            "@inject IDbAccess Db",
            "<span>@(Current.DbAccess.Name)</span>"
        ];

        FindDataAccessInView(string.Join("\n", lines))
            .Should().Equal("4: GetRepository<", "6: GetRepository<", "7: IDbAccess", "8: DbAccess");
    }

    [Test]
    public void The_Check_Finds_The_Data_Access_But_Not_Comments_Or_Strings()
    {
        string[] lines =
        [
            "class Sample",
            "{",
            "    // this.GetRepository<User>() in a comment",
            "    string text = \"IDbAccess in a string\";",
            "",
            "    void Load()",
            "    {",
            "        var users = this.GetRepository<User>().Get(u => u.ID == 1);",
            "    }",
            "",
            "    IRepository<Topic> Topics { get; }",
            "",
            "    void Run() => this.Get<IDbAccess>().Execute(db => db);",
            "",
            "    void Count() => BoardContext.Current.DbAccess.Execute(db => db);",
            "}"
        ];

        FindDataAccess(string.Join("\n", lines)).Should().Equal("8: GetRepository<User>", "11: IRepository<Topic>", "13: IDbAccess", "15: DbAccess");
    }

    /// <summary>
    /// Finds the direct data access in a source file.
    /// </summary>
    /// <param name="source">The source.</param>
    /// <returns>The line (1 based) and the name of each data access.</returns>
    private static List<string> FindDataAccess(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(source);

        return [.. tree.GetRoot().DescendantNodes()
            .Where(
                node => node switch
                    {
                        GenericNameSyntax generic => GenericNames.Contains(generic.Identifier.ValueText),
                        IdentifierNameSyntax identifier => Identifiers.Contains(identifier.Identifier.ValueText),
                        _ => false
                    })
            .Select(node => $"{node.GetLocation().GetLineSpan().StartLinePosition.Line + 1}: {node}")];
    }

    /// <summary>
    /// Finds the direct data access in a Razor view: the C# tokens of the view (the markup becomes tokens too, but
    /// the names don't occur there), without the Razor comments.
    /// </summary>
    /// <param name="view">The view.</param>
    /// <returns>The line (1 based) and the name of each data access.</returns>
    private static List<string> FindDataAccessInView(string view)
    {
        // the comments are blanked, the lines stay where they are
        var text = RazorComment.Replace(view, comment => Regex.Replace(comment.Value, @"[^\n]", " ", RegexOptions.None, TimeSpan.FromSeconds(1)));

        var source = SourceText.From(text);
        var tokens = SyntaxFactory.ParseTokens(text).ToList();
        var hits = new List<string>();

        for (var index = 0; index < tokens.Count; index++)
        {
            var token = tokens[index];

            if (!token.IsKind(SyntaxKind.IdentifierToken))
            {
                continue;
            }

            var line = source.Lines.GetLineFromPosition(token.SpanStart).LineNumber + 1;

            if (GenericNames.Contains(token.ValueText) && index + 1 < tokens.Count
                                                       && tokens[index + 1].IsKind(SyntaxKind.LessThanToken))
            {
                hits.Add($"{line}: {token.ValueText}<");
            }
            else if (Identifiers.Contains(token.ValueText))
            {
                hits.Add($"{line}: {token.ValueText}");
            }
        }

        return hits;
    }

    private List<string> GetViewFiles()
    {
        return [.. ViewFolders.SelectMany(
            folder => Directory.EnumerateFiles(
                Path.Combine(this.sourceRoot, folder),
                "*.cshtml",
                SearchOption.AllDirectories))];
    }

    private List<string> GetSourceFiles()
    {
        return [.. Layers.SelectMany(
            layer => Directory.EnumerateFiles(
                Path.Combine(this.sourceRoot, layer.Folder),
                layer.Pattern,
                SearchOption.AllDirectories))];
    }
}
