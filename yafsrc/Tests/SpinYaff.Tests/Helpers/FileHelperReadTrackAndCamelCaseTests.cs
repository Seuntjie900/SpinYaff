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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace SpinYaff.Tests.Helpers;

using System.IO;
using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Routing;

using NSubstitute;

using SpinYaff.Core.Helpers;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;

/// <summary>
/// Small helpers: file names and the image lists of the admin pages, the read tracking of forums and topics and the
/// camel case json output of the api controllers.
/// </summary>
[TestFixture]
[NonParallelizable]
public class FileHelperReadTrackAndCamelCaseTests
{
    private TestBoardContext board;

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [TestCase("photo.png", true)]
    [TestCase("my photo (1).jpg", true)]
    [TestCase("a/b.png", false)]
    [TestCase("a\0b.png", false)]
    [TestCase("", false)]
    [Description("File names without invalid characters are valid")]
    public void Validate_File_Name_Test(string fileName, bool expected)
    {
        FileHelper.ValidateFileName(fileName).Should().Be(expected);
    }

    [Test]
    [Description("Invalid characters are removed from file names")]
    public void Clean_File_Name_Test()
    {
        FileHelper.CleanFileName("a/b\0c|.png").Should().NotContainAny("/", "\0").And.EndWith("c.png").And.StartWith("a");
        FileHelper.CleanFileName("photo.png").Should().Be("photo.png");
    }

    [Test]
    [Description("Only images are added to the image lists, with the address of the file")]
    public void Add_Image_Files_Test()
    {
        var urlHelper = Substitute.For<IUrlHelper>();
        urlHelper.Content(Arg.Any<string>()).Returns(c => c.Arg<string>().Replace("~", "/forum"));

        this.board = new TestBoardContext(b => b.RegisterInstance(urlHelper).As<IUrlHelper>());

        var folder = Path.Combine(Path.GetTempPath(), $"yaf-images-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);

        try
        {
            var files = new[] { "logo.png", "photo.JPG", "notes.txt", "script.js" }
                .Select(name => new FileInfo(Path.Combine(folder, name))).ToList();

            var list = new List<SelectListItem> { new("None", string.Empty) };

            list.AddImageFiles(files, "images/logos");

            list.Select(i => (i.Text, i.Value)).Should().Equal(
                ("None", string.Empty),
                ("logo.png", "/forum/images/logos/logo.png"),
                ("photo.JPG", "/forum/images/logos/photo.JPG"));

            FluentActions.Invoking(() => list.AddImageFiles(null, "x")).Should().Throw<ArgumentNullException>();
            FluentActions.Invoking(() => list.AddImageFiles(files, null)).Should().Throw<ArgumentNullException>();
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Test]
    [Description("A topic counts as read at the later time of the topic and its forum")]
    public void Forum_Topic_Read_Test()
    {
        var readTrack = Substitute.For<IReadTrackCurrentUser>();
        var forumRead = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Unspecified);
        var topicRead = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

        readTrack.GetForumRead(5, null).Returns(forumRead);
        readTrack.GetTopicRead(7, null).Returns(topicRead);

        readTrack.GetForumTopicRead(5, 7, null, null).Should().Be(forumRead, "the whole forum was read later");

        readTrack.GetTopicRead(7, null).Returns(forumRead.AddDays(1));

        readTrack.GetForumTopicRead(5, 7, null, null).Should().Be(forumRead.AddDays(1));
    }

    [Test]
    [Description("Several forums and topics are marked as read at once")]
    public void Set_Read_Lists_Test()
    {
        var readTrack = Substitute.For<IReadTrackCurrentUser>();

        readTrack.SetForumRead([1, 2]);
        readTrack.SetTopicRead([3, 4]);

        readTrack.Received(1).SetForumRead(1);
        readTrack.Received(1).SetForumRead(2);
        readTrack.Received(1).SetTopicRead(3);
        readTrack.Received(1).SetTopicRead(4);
    }

    [Test]
    [Description("Object results of the api controllers are written as camel case json, other results are not changed")]
    public void Camel_Case_Output_Test()
    {
        var attribute = new CamelCaseOutputAttribute();

        var objectResult = new OkObjectResult(new { Name = "x" });
        attribute.OnResultExecuting(CreateContext(objectResult));

        objectResult.Formatters.Should().ContainSingle().Which.Should().BeOfType<SystemTextJsonOutputFormatter>();

        FluentActions.Invoking(() => attribute.OnResultExecuting(CreateContext(new NotFoundResult()))).Should().NotThrow();
    }

    [Test]
    [Description("The camel case json: property names and dictionary keys in camel case, nulls written, nested objects and lists, no reference ids")]
    public async Task Camel_Case_Output_Json_Test()
    {
        var objectResult = new OkObjectResult(
            new
            {
                UserId = 5,
                DisplayName = (string)null,
                Items = new List<object> { new { TopicName = "<b>x</b>", Posted = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc) } },
                Values = new Dictionary<string, int> { ["FirstKey"] = 1 }
            });

        new CamelCaseOutputAttribute().OnResultExecuting(CreateContext(objectResult));

        var formatter = (TextOutputFormatter)objectResult.Formatters.Single();

        var httpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        using var body = new MemoryStream();
        httpContext.Response.Body = body;

        await formatter.WriteResponseBodyAsync(
            new OutputFormatterWriteContext(httpContext, (s, e) => new StreamWriter(s, e), objectResult.Value!.GetType(), objectResult.Value),
            System.Text.Encoding.UTF8);

        var json = System.Text.Json.Nodes.JsonNode.Parse(body.ToArray())!;

        json["userId"]!.GetValue<int>().Should().Be(5);
        json.AsObject().Should().ContainKey("displayName");
        json["displayName"].Should().BeNull();
        json["items"]![0]!["topicName"]!.GetValue<string>().Should().Be("<b>x</b>");
        json["items"]![0]!["posted"]!.GetValue<string>().Should().Be("2026-01-02T03:04:05Z");
        json["values"]!["firstKey"]!.GetValue<int>().Should().Be(1);
        json.AsObject().Should().NotContainKey("$id");
    }

    private static ResultExecutingContext CreateContext(IActionResult result)
    {
        return new ResultExecutingContext(
            new ActionContext(new Microsoft.AspNetCore.Http.DefaultHttpContext(), new RouteData(), new ActionDescriptor()),
            [],
            result,
            null);
    }
}
