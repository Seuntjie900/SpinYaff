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

namespace SpinYaff.Tests.Helpers;

using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

using SpinYaff.Types.Objects;

/// <summary>
/// The JSON resources of the forum (wwwroot/resources) are read into their types (System.Text.Json), as the help
/// menu (StaticDataHelper.LoadHelpMenuJson) and the mime types (MimeTypes) read them.
/// </summary>
[TestFixture]
public class ResourceFileJsonTests
{
    private static string Resource(string fileName) =>
        File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "resources", fileName));

    [Test]
    [Description("The help menu of the forum is read with all its categories and pages")]
    public void Help_Menu_File_Is_Read()
    {
        var json = Resource("helpMenu.json");

        var menu = JsonSerializer.Deserialize<List<HelpNavigation>>(json, JsonDefaults.Default);

        var expected = JsonNode.Parse(json)!.AsArray();

        menu.Should().HaveCount(expected.Count).And.HaveCountGreaterThan(3);
        menu.Select(m => m.HelpCategory).Should().Equal(expected.Select(e => e!["HelpCategory"]!.GetValue<string>()));
        menu.SelectMany(m => m.HelpPages).Should().Equal(
            expected.SelectMany(e => e!["HelpPages"]!.AsArray().Select(p => p!.GetValue<string>())));
    }

    [Test]
    [Description("The mime types of the forum are read with their extension and type")]
    public void Mime_Types_File_Is_Read()
    {
        var json = Resource("mimeTypes.json");

        var mimeTypes = JsonSerializer.Deserialize<List<MimeType>>(json, JsonDefaults.Default);

        mimeTypes.Should().HaveCount(JsonNode.Parse(json)!.AsArray().Count).And.HaveCountGreaterThan(100);
        mimeTypes.Should().OnlyContain(m => !string.IsNullOrEmpty(m.Extension) && !string.IsNullOrEmpty(m.Type));
        mimeTypes.Should().Contain(m => m.Extension == "png" && m.Type == "image/png");
    }
}
