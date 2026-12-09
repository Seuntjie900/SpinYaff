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

using SpinYaff.Types.Objects;

/// <summary>
/// The description of an event log entry (JSON of the logger), as the logger writes it and the event log and spam log pages read it.
/// </summary>
[TestFixture]
public class EventLogDescriptionTests
{
    [Test]
    [Description("The JSON is compact, without the values that are not set and with the texts as they are")]
    public void ToJson_Is_Compact_Without_Nulls()
    {
        var json = new EventLogDescription { Message = "Größe <b> & 'x' \"q\"", UserIP = "203.0.113.10", Url = string.Empty }.ToJson();

        json.Should().Be("""{"Message":"Größe <b> & 'x' \"q\"","UserIP":"203.0.113.10","Url":""}""");
    }

    [Test]
    [Description("The JSON written by Newtonsoft.Json (entries in the database) is read with all values")]
    public void Entries_Of_Newtonsoft_Are_Read()
    {
        const string saved = """{"Message":"Error","UserIP":"::1","Url":"localhost/Posts/5","UserAgent":"Agent/1.0","ExceptionMessage":"boom","ExceptionStackTrace":"   at X.Y()\r\n   at Z()","ExceptionSource":"SpinYaff.Core"}""";

        EventLogDescription.TryParse(saved, out var description).Should().BeTrue();

        description.Should().Be(
            new EventLogDescription
                {
                    Message = "Error",
                    UserIP = "::1",
                    Url = "localhost/Posts/5",
                    UserAgent = "Agent/1.0",
                    ExceptionMessage = "boom",
                    ExceptionStackTrace = "   at X.Y()\r\n   at Z()",
                    ExceptionSource = "SpinYaff.Core"
                });
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("User deleted the topic 5")]
    [TestCase("[1,2]")]
    [TestCase("{broken")]
    [TestCase("""{"Message": 5}""")]
    [Description("Plain text of older entries, other JSON and broken JSON are no description")]
    public void Other_Texts_Are_No_Description(string text)
    {
        EventLogDescription.TryParse(text, out var description).Should().BeFalse();
        description.Should().BeNull();
    }

    [Test]
    [Description("A description round-trips")]
    public void Description_Round_Trips()
    {
        var description = new EventLogDescription { Message = "line1\nline2", ExceptionStackTrace = "at A()" };

        EventLogDescription.TryParse(description.ToJson(), out var read).Should().BeTrue();

        read.Should().Be(description);
    }
}
