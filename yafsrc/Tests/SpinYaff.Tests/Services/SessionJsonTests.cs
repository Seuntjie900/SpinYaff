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

using System.Collections;

using Microsoft.AspNetCore.Http;

using NSubstitute;

using SpinYaff.Core.Services;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The values of the session are stored as JSON (System.Text.Json): every type the forum keeps in the session
/// is read back as it was stored.
/// </summary>
[TestFixture]
public class SessionJsonTests
{
    private FakeSession session;

    [SetUp]
    public void SetUp()
    {
        this.session = new FakeSession();
    }

    [Test]
    [Description("Simple values: numbers, flags, texts, dates (UTC and not set), lists of ids, enums")]
    public void Simple_Values_Round_Trip()
    {
        var utc = new DateTime(2026, 12, 2, 10, 30, 15, 123, DateTimeKind.Utc);

        this.session.SetData("int", 42);
        this.session.SetData("bool", true);
        this.session.SetData("string", "Größe <b>");
        this.session.SetData("date", utc);
        this.session.SetData("nullDate", (DateTime?)null);
        this.session.SetData("ids", new List<int> { 3, 1, 2 });
        this.session.SetData("panel", CollapsiblePanelState.Collapsed);

        this.session.GetData<int>("int").Should().Be(42);
        this.session.GetData<bool>("bool").Should().BeTrue();
        this.session.GetData<string>("string").Should().Be("Größe <b>");
        this.session.GetData<DateTime>("date").Should().Be(utc).And.BeIn(DateTimeKind.Utc);
        this.session.GetData<DateTime?>("nullDate").Should().BeNull();
        this.session.GetData<List<int>>("ids").Should().Equal(3, 1, 2);
        this.session.GetData<CollapsiblePanelState>("panel").Should().Be(CollapsiblePanelState.Collapsed);
    }

    [Test]
    [Description("A missing value is the default of its type")]
    public void Missing_Value_Is_Default()
    {
        this.session.GetData<int>("missing").Should().Be(0);
        this.session.GetData<List<int>>("missing").Should().BeNull();
    }

    [Test]
    [Description("The messages of the session (notifications shown on the next page) keep their text and type")]
    public void Message_Notifications_Round_Trip()
    {
        var messages = new List<MessageNotification> { new("Saved & done", MessageTypes.success), new("Wait", MessageTypes.warning) };

        this.session.SetData("messages", messages);

        this.session.GetData<List<MessageNotification>>("messages").Should().BeEquivalentTo(messages);
    }

    [Test]
    [Description("The multi quotes keep their message and topic")]
    public void Multi_Quotes_Round_Trip()
    {
        var quotes = new List<MultiQuote> { new() { MessageID = 5, TopicID = 2 } };

        this.session.SetData("quotes", quotes);

        this.session.GetData<List<MultiQuote>>("quotes").Should().BeEquivalentTo(quotes);
    }

    [Test]
    [Description("The forums of the board index keep their values and flags (the flags object is set from the bits)")]
    public void Forums_Round_Trip()
    {
        var forum = new ForumRead { ForumID = 3, Forum = "News", Flags = new ForumFlags { IsLocked = true, IsTest = true }.BitValue, Viewing = 2 };

        this.session.SetData("forums", new List<ForumRead> { forum });

        var read = this.session.GetData<List<ForumRead>>("forums").Should().ContainSingle().Subject;

        read.Should().BeEquivalentTo(forum);
        read.ForumFlags.IsLocked.Should().BeTrue();
        read.ForumFlags.IsTest.Should().BeTrue();
        read.ForumFlags.IsHidden.Should().BeFalse();
    }

    [Test]
    [Description("The messages of a topic page (page data of the controllers) keep their values")]
    public void Paged_Messages_Round_Trip()
    {
        var message = new PagedMessage
                          {
                              MessageID = 9,
                              TopicID = 4,
                              Topic = "Hello \"world\"",
                              Message = "[b]text[/b] <script>",
                              Posted = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
                              Flags = 22,
                              UserID = 7
                          };

        this.session.SetData("page", new List<PagedMessage> { message });

        this.session.GetData<List<PagedMessage>>("page").Should().ContainSingle().Which.Should().BeEquivalentTo(message);
    }

    [Test]
    [Description("The user of the two factor sign-in (page data of the account pages) keeps its values")]
    public void Identity_User_Round_Trip()
    {
        var user = new AspNetUsers { Id = "abc", UserName = "Admin", Email = "admin@example.com", TwoFactorEnabled = true, AccessFailedCount = 2 };

        this.session.SetData("user", user);

        this.session.GetData<AspNetUsers>("user").Should().BeEquivalentTo(user);
    }

    [Test]
    [Description("The read times of forums and topics are read back with int keys and DateTime values")]
    public void Read_Times_Round_Trip()
    {
        var service = Service(this.session);
        var forumRead = new DateTime(2026, 5, 1, 8, 0, 0, DateTimeKind.Utc);
        var topicRead = new DateTime(2026, 5, 2, 9, 0, 0, DateTimeKind.Utc);

        service.SetForumRead(3, forumRead);
        service.SetTopicRead(11, topicRead);

        var again = Service(this.session);

        again.GetForumRead(3).Should().Be(forumRead);
        again.GetTopicRead(11).Should().Be(topicRead);
        again.ForumRead.Keys.Cast<object>().Should().ContainSingle().Which.Should().Be(3);
        again.TopicRead[11].Should().BeOfType<DateTime>();
    }

    [Test]
    [Description("Read times stored before (an object with the ids as names, written by Newtonsoft.Json) are read")]
    public void Read_Times_Of_The_Old_Format_Are_Read()
    {
        this.session.SetString("topicread", """{"11":"2026-05-02T09:00:00Z","12":"2026-05-03T10:00:00"}""");

        var service = Service(this.session);

        service.GetTopicRead(11).Should().Be(new DateTime(2026, 5, 2, 9, 0, 0, DateTimeKind.Utc));
        service.GetTopicRead(12).Should().Be(new DateTime(2026, 5, 3, 10, 0, 0));
    }

    [Test]
    [Description("A hashtable of read times set by a caller is stored and read back")]
    public void Read_Times_Hashtable_Is_Stored()
    {
        var service = Service(this.session);
        var date = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

        service.ForumRead = new Hashtable { [5] = date };

        Service(this.session).ForumRead[5].Should().Be(date);
    }

    private static SessionService Service(ISession session)
    {
        var context = Substitute.For<HttpContext>();
        context.Session.Returns(session);

        var accessor = Substitute.For<IHttpContextAccessor>();
        accessor.HttpContext.Returns(context);

        return new SessionService(accessor);
    }
}
