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

namespace SpinYaff.Tests.Utilities;

using System.Text.Json;

using SpinYaff.Types.Objects;

/// <summary>
/// Tests for the shared System.Text.Json options (<see cref="JsonDefaults"/>), which replace Newtonsoft.Json.
/// </summary>
[TestFixture]
public class JsonDefaultsTests
{
    private static IEnumerable<TestCaseData> AllPresets()
    {
        yield return new TestCaseData(JsonDefaults.Default).SetArgDisplayNames(nameof(JsonDefaults.Default));
        yield return new TestCaseData(JsonDefaults.CamelCase).SetArgDisplayNames(nameof(JsonDefaults.CamelCase));
        yield return new TestCaseData(JsonDefaults.Indented).SetArgDisplayNames(nameof(JsonDefaults.Indented));
    }

    [TestCaseSource(nameof(AllPresets))]
    [Description("Every preset reads JSON as leniently as Newtonsoft.Json: any case, numbers in strings, comments, trailing commas")]
    public void Presets_Read_Json_Leniently(JsonSerializerOptions options)
    {
        const string json = """
                            {
                              // a comment
                              "id": "5",
                              "NAME": "yaf",
                              "Count": 3,
                            }
                            """;

        var item = JsonSerializer.Deserialize<Item>(json, options);

        item.Id.Should().Be(5);
        item.Name.Should().Be("yaf");
        item.Count.Should().Be(3);
    }

    [TestCaseSource(nameof(AllPresets))]
    [Description("The presets are shared, a change of a setting throws")]
    public void Presets_Are_Read_Only(JsonSerializerOptions options)
    {
        options.IsReadOnly.Should().BeTrue();

        var change = () => options.WriteIndented = !options.WriteIndented;

        change.Should().Throw<InvalidOperationException>();
    }

    [TestCaseSource(nameof(AllPresets))]
    [Description("A copy of a preset can be changed and keeps its settings")]
    public void Copy_Of_Preset_Can_Be_Changed(JsonSerializerOptions options)
    {
        var copy = new JsonSerializerOptions(options) { MaxDepth = 10 };

        copy.IsReadOnly.Should().BeFalse();
        copy.PropertyNameCaseInsensitive.Should().BeTrue();
        copy.WriteIndented.Should().Be(options.WriteIndented);
    }

    [Test]
    [Description("Default writes compact PascalCase with nulls, as Newtonsoft.Json and the ToJson() test expect")]
    public void Default_Writes_Compact_PascalCase_With_Nulls()
    {
        var json = JsonSerializer.Serialize(new Item { Id = 1, Name = null, Count = 2 }, JsonDefaults.Default);

        json.Should().Be("""{"Id":1,"Name":null,"Count":2}""");
    }

    [Test]
    [Description("Default escapes the HTML characters, its JSON is safe in a page")]
    public void Default_Escapes_Html_Characters()
    {
        var json = JsonSerializer.Serialize(new Item { Name = "<b>&</b>" }, JsonDefaults.Default);

        // < > & are written as their \u escapes (003C, 003E, 0026)
        json.Should().NotContain("<").And.NotContain(">").And.NotContain("&");
        json.Should().MatchRegex(@"\\u003Cb\\u003E\\u0026\\u003C/b\\u003E");
    }

    [Test]
    [Description("Default writes numbers as numbers, reading them from strings does not change the writing")]
    public void Default_Writes_Numbers_As_Numbers()
    {
        JsonSerializer.Serialize(new Item { Id = 7 }, JsonDefaults.Default).Should().Contain("\"Id\":7");
    }

    [Test]
    [Description("CamelCase writes the property names and dictionary keys in camelCase")]
    public void CamelCase_Writes_CamelCase_Names_And_Keys()
    {
        var json = JsonSerializer.Serialize(
            new { UserId = 1, Values = new Dictionary<string, int> { ["FirstKey"] = 2 } },
            JsonDefaults.CamelCase);

        json.Should().Be("""{"userId":1,"values":{"firstKey":2}}""");
    }

    [Test]
    [Description("Indented writes indented JSON and keeps non-ASCII and HTML characters as they are (language files)")]
    public void Indented_Writes_Readable_Json()
    {
        var json = JsonSerializer.Serialize(new Item { Id = 1, Name = "Größe <b> & 'ä' 日本" }, JsonDefaults.Indented);

        json.Should().Contain(Environment.NewLine).And.Contain("  \"Id\": 1");
        json.Should().Contain("Größe <b> & 'ä' 日本");
    }

    [Test]
    [Description("Indented still escapes what JSON requires: quotes, backslashes and control characters")]
    public void Indented_Escapes_What_Json_Requires()
    {
        var name = "a\"b\\c\nd";

        var json = JsonSerializer.Serialize(new Item { Name = name }, JsonDefaults.Indented);

        // the quote is written as \" or as its \u escape, the backslash as \\ and the newline as \n
        json.Should().MatchRegex(@"a\\(""|u0022)b\\\\c\\nd");
        JsonSerializer.Deserialize<Item>(json, JsonDefaults.Indented).Name.Should().Be(name);
    }

    [Test]
    [Description("Indented writes emoji and non-breaking spaces as they are (the encoders of System.Text.Json escape them)")]
    public void Indented_Keeps_Emoji_And_Non_Breaking_Spaces()
    {
        var emoji = char.ConvertFromUtf32(0x1F4F1);
        var name = $"{emoji} Forum{(char)0xA0}gesloten {(char)0x2028}";

        var json = JsonSerializer.Serialize(new Item { Name = name }, JsonDefaults.Indented);

        json.Should().Contain(name);
        JsonSerializer.Deserialize<Item>(json, JsonDefaults.Indented).Name.Should().Be(name);
    }

    [Test]
    [Description("Indented escapes the control characters: the short escapes of JSON, the others with four lower case digits")]
    public void Indented_Escapes_Control_Characters()
    {
        var name = $"a\tb\rc\bd\fe{(char)0x01}f{(char)0x1F}g";

        var json = JsonSerializer.Serialize(new Item { Name = name }, JsonDefaults.Indented);

        var backslash = "\\";
        json.Should().Contain(
            $"a{backslash}tb{backslash}rc{backslash}bd{backslash}fe{backslash}u0001f{backslash}u001fg");
        JsonSerializer.Deserialize<Item>(json, JsonDefaults.Indented).Name.Should().Be(name);
    }

    [Test]
    [Description("Indented writes a surrogate without its pair as the replacement character (it is not valid UTF-8)")]
    public void Indented_Replaces_A_Lone_Surrogate()
    {
        var json = JsonSerializer.Serialize(new Item { Name = $"a{(char)0xD800}b" }, JsonDefaults.Indented);

        JsonSerializer.Deserialize<Item>(json, JsonDefaults.Indented).Name.Should().Be($"a{(char)0xFFFD}b");
    }

    [Test]
    [Description("Indented writes the same text into a stream (UTF-8) as into a string")]
    public void Indented_Writes_The_Same_Into_A_Stream()
    {
        var item = new Item { Name = $"{char.ConvertFromUtf32(0x1F512)} Größe <b> \"q\"" };

        using var stream = new System.IO.MemoryStream();
        JsonSerializer.Serialize(stream, item, JsonDefaults.Indented);

        System.Text.Encoding.UTF8.GetString(stream.ToArray()).Should().Be(JsonSerializer.Serialize(item, JsonDefaults.Indented));
    }

    [Test]
    [Description("Single-quoted JSON (read by Newtonsoft.Json) can't be read, as the remarks of JsonDefaults say")]
    public void Single_Quoted_Json_Is_Not_Read()
    {
        var read = () => JsonSerializer.Deserialize<Item>("{'Id': 1}", JsonDefaults.Default);

        read.Should().Throw<JsonException>();
    }

    [Test]
    [Description("The assemblies of the forum don't use Newtonsoft.Json any more (System.Text.Json only)")]
    public void Forum_Assemblies_Do_Not_Reference_Newtonsoft()
    {
        System.Reflection.Assembly[] assemblies =
        [
            typeof(JsonDefaults).Assembly, // SpinYaff.Types
            typeof(SpinYaff.Configuration.BoardSettings).Assembly,
            typeof(SpinYaff.Core.Logger.DbLogger).Assembly,
            typeof(SpinYaff.Web.HtmlHelpers.AdminMenuHtmlHelper).Assembly
        ];

        assemblies.SelectMany(a => a.GetReferencedAssemblies().Select(r => $"{a.GetName().Name} -> {r.Name}"))
            .Should().NotContain(r => r.Contains("Newtonsoft"));
    }

    /// <summary>
    /// The item of the tests.
    /// </summary>
    public class Item
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public int Count { get; set; }
    }
}
