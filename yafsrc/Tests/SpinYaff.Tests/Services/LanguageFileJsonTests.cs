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

using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

using SpinYaff.Core.Services.Localization;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Language;

/// <summary>
/// The language files (System.Text.Json): every file of the forum loads with all its texts, and a saved file
/// (Admin/EditLanguage) has the same JSON as the file.
/// </summary>
[TestFixture]
public class LanguageFileJsonTests
{
    private static string LanguagesFolder => Path.Combine(TestContext.CurrentContext.TestDirectory, "languages");

    private static IEnumerable<TestCaseData> LanguageFiles()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "languages");

        return Directory.GetFiles(folder, "*.json").Order().Select(
            file => new TestCaseData(Path.GetFileName(file)).SetArgDisplayNames(Path.GetFileName(file)));
    }

    [Test]
    [Description("The tests see all language files of the forum (english and at least 20 others)")]
    public void All_Language_Files_Are_Tested()
    {
        LanguageFiles().Should().HaveCountGreaterThan(20);
    }

    [TestCaseSource(nameof(LanguageFiles))]
    [Description("A language file loads with every page and text of its JSON")]
    public void Language_File_Loads_All_Texts(string fileName)
    {
        var path = Path.Combine(LanguagesFolder, fileName);

        var resource = new Localization().LoadLanguageFile(path);

        var json = JsonNode.Parse(File.ReadAllBytes(path).AsSpan(Bom(path)).ToArray())!["Resources"]!;

        resource.Resources.Language.Should().Be(json["@language"]!.GetValue<string>());
        resource.Resources.Code.Should().Be(json["@code"]!.GetValue<string>());

        var pages = json["page"]!.AsArray();

        resource.Resources.Page.Should().HaveCount(pages.Count);

        for (var i = 0; i < pages.Count; i++)
        {
            var page = resource.Resources.Page[i];
            var texts = pages[i]!["Resource"] is JsonArray array ? array : [pages[i]!["Resource"]!.DeepClone()];

            page.Name.Should().Be(pages[i]!["@name"]!.GetValue<string>());
            page.Resource.Select(r => (r.Tag, r.Text)).Should().Equal(
                texts.Select(t => (t!["@tag"]!.GetValue<string>(), t["#text"]?.GetValue<string>())),
                $"the texts of the page {page.Name}");
        }
    }

    [TestCaseSource(nameof(LanguageFiles))]
    [Description("A saved language file (Admin/EditLanguage) has the same JSON as the file it was loaded from")]
    public void Saved_Language_File_Has_The_Same_Json(string fileName)
    {
        var path = Path.Combine(LanguagesFolder, fileName);

        var resource = new Localization().LoadLanguageFile(path);

        var saved = JsonSerializer.Serialize(resource, JsonDefaults.Indented);

        var original = JsonNode.Parse(File.ReadAllBytes(path).AsSpan(Bom(path)).ToArray());

        JsonNode.DeepEquals(JsonNode.Parse(saved), original).Should().BeTrue();
    }

    [Test]
    [Description("The saved texts keep their characters (umlauts, HTML, quotes), the file stays readable")]
    public void Saved_Language_File_Keeps_The_Characters()
    {
        var resource = new LanguageResource
                           {
                               Resources = new Resources
                                               {
                                                   Language = "Deutsch",
                                                   Code = "de",
                                                   Page =
                                                   [
                                                       new Page
                                                           {
                                                               Name = "TEST",
                                                               Resource = [new Resource { Tag = "T", Text = "Größe <b>{0}</b> & \"x\"" }]
                                                           }
                                                   ]
                                               }
                           };

        var saved = JsonSerializer.Serialize(resource, JsonDefaults.Indented);

        saved.Should().Contain("Größe <b>{0}</b> &");
        saved.Should().Contain("\"Resources\": {").And.Contain("\"@tag\": \"T\"").And.Contain("\"Resource\": [");
    }

    [Test]
    [Description("A page with a single text written as an object (converted XML files) is read as a list")]
    public void Page_With_A_Single_Text_Object_Is_Read()
    {
        const string json = """
                            {
                              "Resources": {
                                "@language": "English",
                                "@code": "en",
                                "page": [ { "@name": "ONE", "Resource": { "@tag": "A", "#text": "Text" } } ]
                              }
                            }
                            """;

        var resource = JsonSerializer.Deserialize<LanguageResource>(json, JsonDefaults.Default);

        resource.Resources.Page[0].Resource.Should().ContainSingle().Which.Text.Should().Be("Text");

        // written back as a list
        JsonSerializer.Serialize(resource, JsonDefaults.Indented).Should().Contain("\"Resource\": [");
    }

    [Test]
    [Description("A page without texts (null) stays null")]
    public void Page_Without_Texts_Is_Null()
    {
        var resource = JsonSerializer.Deserialize<LanguageResource>(
            """{ "Resources": { "page": [ { "@name": "EMPTY", "Resource": null } ] } }""",
            JsonDefaults.Default);

        resource.Resources.Page[0].Resource.Should().BeNull();
    }

    [Test]
    [Description("Texts that are neither a list nor an object are an error")]
    public void Texts_As_A_String_Throw()
    {
        var read = () => JsonSerializer.Deserialize<LanguageResource>(
                       """{ "Resources": { "page": [ { "@name": "BAD", "Resource": "text" } ] } }""",
                       JsonDefaults.Default);

        read.Should().Throw<JsonException>();
    }

    /// <summary>
    /// The length of the byte order mark of a file (JsonNode.Parse of bytes does not skip it).
    /// </summary>
    private static int Bom(string path)
    {
        var bytes = File.ReadAllBytes(path);

        return bytes is [0xEF, 0xBB, 0xBF, ..] ? 3 : 0;
    }
}
