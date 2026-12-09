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

using System.Text.Json;
using System.Text.Json.Nodes;

using SpinYaff.Types.Objects;

/// <summary>
/// The payload of a web push notification (System.Text.Json): the service worker (wwwroot/lib/serviceWorker.ts)
/// reads title, body, icon, badge, image, unreadCount and data.url / data.action / data.close.
/// </summary>
[TestFixture]
public class PushNotificationJsonTests
{
    [Test]
    [Description("The payload has the names the service worker reads")]
    public void Payload_Has_The_Names_Of_The_Service_Worker()
    {
        var notification = new PushNotification
                               {
                                   Title = "New reply in \"Größe\"",
                                   Body = "Text 🔒 <b>",
                                   Icon = "/icon.png",
                                   Badge = "/badge.png",
                                   Image = "/image.png",
                                   UnreadCount = 3,
                                   Actions = new PushNotificationAction { Url = "/topic/1", Action = "Open", Close = "Close" }
                               };

        var payload = JsonNode.Parse(JsonSerializer.Serialize(notification, JsonDefaults.Indented))!;

        payload["title"]!.GetValue<string>().Should().Be(notification.Title);
        payload["body"]!.GetValue<string>().Should().Be(notification.Body);
        payload["icon"]!.GetValue<string>().Should().Be("/icon.png");
        payload["badge"]!.GetValue<string>().Should().Be("/badge.png");
        payload["image"]!.GetValue<string>().Should().Be("/image.png");
        payload["unreadCount"]!.GetValue<int>().Should().Be(3);
        payload["data"]!["url"]!.GetValue<string>().Should().Be("/topic/1");
        payload["data"]!["action"]!.GetValue<string>().Should().Be("Open");
        payload["data"]!["close"]!.GetValue<string>().Should().Be("Close");
    }

    [Test]
    [Description("Missing values are written as null, as Newtonsoft.Json wrote them")]
    public void Missing_Values_Are_Null()
    {
        var payload = JsonNode.Parse(JsonSerializer.Serialize(new PushNotification { Title = "T" }, JsonDefaults.Indented))!.AsObject();

        payload.Should().ContainKey("image");
        payload["image"].Should().BeNull();
        payload["data"].Should().BeNull();
    }
}
