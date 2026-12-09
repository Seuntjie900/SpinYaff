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

namespace SpinYaff.Tests.Services;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Autofac;

using Microsoft.AspNetCore.Hosting;

using NSubstitute;

using SpinYaff.Core.Services;
using SpinYaff.Core.Services.Localization;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Objects.Language;

/// <summary>
/// The texts of extensions: language files in a folder or embedded in an assembly, added to the pages of the forum
/// (a page of the forum is never replaced), with the English texts of an extension without the language.
/// </summary>
[TestFixture]
[NonParallelizable]
public class LanguageResourceSourceTests
{
    private const string GermanFile = "test-german.json";

    private string webRoot;

    private string contentFolder;

    [SetUp]
    public void SetUp()
    {
        this.webRoot = Path.Combine(Path.GetTempPath(), $"yaf-lang-{Guid.NewGuid():N}");
        var languages = Path.Combine(this.webRoot, "languages");
        this.contentFolder = Path.Combine(languages, "content");
        Directory.CreateDirectory(this.contentFolder);

        File.Copy(
            Path.Combine(TestContext.CurrentContext.TestDirectory, "languages", "english.json"),
            Path.Combine(languages, "english.json"));
        File.WriteAllText(Path.Combine(languages, GermanFile), Json("de", ("COMMON", "OK", "Okay")));

        File.WriteAllText(
            Path.Combine(this.contentFolder, "english.json"),
            Json("en", ("CONTENT_SUBMIT", "TITLE", "Submit"), ("CONTENT_LIST", "TITLE", "Articles"), ("COMMON", "OK", "Hijacked")));
        File.WriteAllText(Path.Combine(this.contentFolder, GermanFile), Json("de", ("CONTENT_SUBMIT", "TITLE", "Einreichen")));
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(this.webRoot))
        {
            Directory.Delete(this.webRoot, true);
        }
    }

    [Test]
    [Description("The pages of a source are added, a page of the forum stays the forum's (a warning)")]
    public void Merge_Test()
    {
        var core = Resource(("COMMON", "OK", "OK"), ("TOPICS", "TITLE", "Topics"));
        var warnings = new List<string>();

        var merged = LanguageResourceMerger.Merge(
            core,
            "english.json",
            [new FileLanguageResourceSource("Content", this.contentFolder)],
            warnings.Add);

        merged.Resources.Page.Select(p => p.Name).Should().Equal("COMMON", "TOPICS", "CONTENT_SUBMIT", "CONTENT_LIST");
        merged.Resources.Page[0].Resource[0].Text.Should().Be("OK", "the forum wins");
        warnings.Should().ContainSingle().Which.Should().Contain("COMMON").And.Contain("Content");
        core.Resources.Page.Should().HaveCount(2, "the language of the forum is not changed");

        LanguageResourceMerger.Merge(core, "english.json", []).Should().BeSameAs(core, "no sources");
    }

    [Test]
    [Description("A later source does not replace a page of an earlier source")]
    public void Merge_Conflict_Between_Sources_Test()
    {
        var other = Path.Combine(this.webRoot, "other");
        Directory.CreateDirectory(other);
        File.WriteAllText(Path.Combine(other, "english.json"), Json("en", ("CONTENT_LIST", "TITLE", "Other"), ("OTHER_PAGE", "TITLE", "Mine")));

        var warnings = new List<string>();

        var merged = LanguageResourceMerger.Merge(
            Resource(("COMMON", "OK", "OK")),
            "english.json",
            [new FileLanguageResourceSource("Content", this.contentFolder), new FileLanguageResourceSource("Other", other)],
            warnings.Add);

        merged.Resources.Page.Single(p => p.Name == "CONTENT_LIST").Resource[0].Text.Should().Be("Articles");
        merged.Resources.Page.Should().Contain(p => p.Name == "OTHER_PAGE");
        warnings.Should().Contain(w => w.Contains("CONTENT_LIST") && w.Contains("'Content'"));
    }

    [Test]
    [Description("A source without the language gives its English pages, a source with it only its own pages")]
    public void Fallback_Test()
    {
        var source = new FileLanguageResourceSource("Content", this.contentFolder);

        var german = LanguageResourceMerger.Merge(Resource(("COMMON", "OK", "Okay")), GermanFile, [source]);
        german.Resources.Page.Single(p => p.Name == "CONTENT_SUBMIT").Resource[0].Text.Should().Be("Einreichen");
        german.Resources.Page.Should().NotContain(p => p.Name == "CONTENT_LIST", "the German file of the source has no such page");

        var french = LanguageResourceMerger.Merge(Resource(("COMMON", "OK", "Ok")), "french.json", [source]);
        french.Resources.Page.Single(p => p.Name == "CONTENT_SUBMIT").Resource[0].Text.Should().Be("Submit");

        var pages = LanguageResourceMerger.GetSourcePages(["COMMON"], "french.json", [source]);

        pages.Should().ContainSingle();
        pages[0].Source.Should().Be("Content");
        pages[0].Fallback.Should().BeTrue("English");
        pages[0].Pages.Should().Equal(["CONTENT_SUBMIT", "CONTENT_LIST"], "the page of the forum is left out");
    }

    [Test]
    [Description("The cache key changes with a new source or a changed file, it is empty without sources")]
    public void Cache_Key_Test()
    {
        var source = new FileLanguageResourceSource("Content", this.contentFolder);

        LanguageResourceMerger.GetCacheKey([], GermanFile).Should().BeEmpty();

        var key = LanguageResourceMerger.GetCacheKey([source], GermanFile);

        key.Should().Contain("Content");

        File.SetLastWriteTimeUtc(Path.Combine(this.contentFolder, GermanFile), DateTime.UtcNow.AddMinutes(5));

        LanguageResourceMerger.GetCacheKey([source], GermanFile).Should().NotBe(key);
    }

    [Test]
    [Description("A file source reads only the files of its folder")]
    public void File_Source_Test()
    {
        var source = new FileLanguageResourceSource("Content", this.contentFolder);

        source.Load("english.json").Resources.Page.Should().HaveCount(3);
        source.Load("french.json").Should().BeNull();
        source.Load("../english.json").Should().BeNull("no path");
        source.GetVersion("french.json").Should().Be("-");
    }

    [Test]
    [Description("An embedded source reads the language files embedded in an assembly (the case of the name is ignored)")]
    public void Embedded_Source_Test()
    {
        var source = new EmbeddedLanguageResourceSource(typeof(LanguageResourceSourceTests).Assembly, "YafTests.languages", "Embedded");

        source.Name.Should().Be("Embedded");
        source.Load("ENGLISH.json").Resources.Page.Select(p => p.Name).Should().Equal("EMBEDDED_PAGE");
        source.Load("german.json").Should().BeNull();
        source.GetVersion("english.json").Should().NotBe("-");
    }

    [Test]
    [Description("The localization of the forum reads the pages of the sources, in the language of the board")]
    public void Localization_Test()
    {
        var environment = Substitute.For<IWebHostEnvironment>();
        environment.WebRootPath.Returns(this.webRoot);

        using var board = new TestBoardContext(
            b =>
            {
                b.RegisterType<BoardInfo>().AsSelf();
                b.RegisterType<BoardFolders>().AsSelf();
                b.RegisterInstance(environment).As<IWebHostEnvironment>();
                b.RegisterType<Localization>().As<ILocalization>();
                b.RegisterInstance(new FileLanguageResourceSource("Content", this.contentFolder)).As<ILanguageResourceSource>();
            });

        board.BoardSettings.Language = GermanFile;
        board.BoardSettings.Culture = "de-DE";

        var localization = new Localization("CONTENT_SUBMIT");

        localization.GetText("CONTENT_SUBMIT", "TITLE").Should().Be("Einreichen");
        localization.GetText("COMMON", "OK").Should().Be("Okay", "the page of the forum");
    }

    private static LanguageResource Resource(params (string Page, string Tag, string Text)[] texts) =>
        new()
            {
                Resources = new Resources
                                {
                                    Language = "Test",
                                    Code = "en",
                                    Page = [.. texts.GroupBy(t => t.Page).Select(
                                        g => new Page
                                                 {
                                                     Name = g.Key,
                                                     Resource = [.. g.Select(t => new Resource { Tag = t.Tag, Text = t.Text })]
                                                 })]
                                }
            };

    private static string Json(string code, params (string Page, string Tag, string Text)[] texts)
    {
        var pages = texts.GroupBy(t => t.Page).Select(
            g => $"{{ \"@name\": \"{g.Key}\", \"Resource\": [ {string.Join(", ", g.Select(t => $"{{ \"@tag\": \"{t.Tag}\", \"#text\": \"{t.Text}\" }}"))} ] }}");

        return $"{{ \"Resources\": {{ \"@language\": \"Test\", \"@code\": \"{code}\", \"page\": [ {string.Join(", ", pages)} ] }} }}";
    }
}
