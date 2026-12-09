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

namespace SpinYaff.Tests.HostIntegration;

using System.Text;
using System.Text.RegularExpressions;

using Microsoft.Extensions.DependencyInjection;

using SpinYaff.Tests.HostIntegration.TestInfrastructure;
using SpinYaff.Types.Objects;

/// <summary>
/// The push subscription of a browser (subscriptions.ts) through the MVC pipeline, with the model validation of
/// the API controller.
/// </summary>
[TestFixture]
[NonParallelizable]
public class PushSubscriptionTests : ForumHostTests
{
    private const string Chrome =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36";

    [Test]
    public async Task The_Browser_Script_Subscribes_A_Device()
    {
        await this.RegisterAsync("Pusher");
        using var browser = await this.SignInAsync("Pusher");

        // like subscriptions.ts: an empty device and no user agent, the controller takes both from the request
        using var response = await SubscribeAsync(
            browser,
            """{"device":"","userID":0,"boardID":0,"endPoint":"https://fcm.googleapis.com/fcm/send/abc","p256dh":"key","auth":"secret"}""");

        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());

        this.Scalar($"select count(*) from yaf_DeviceSubscription where UserID = {this.UserId("Pusher")}").Should()
            .Be(1);
    }

    [Test]
    public async Task A_Subscription_Without_An_Endpoint_Is_A_Bad_Request()
    {
        await this.RegisterAsync("NoEndpoint");
        using var browser = await this.SignInAsync("NoEndpoint");

        using var response = await SubscribeAsync(
            browser,
            """{"device":"","userID":0,"boardID":0,"p256dh":"key","auth":"secret"}""");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain(
            "EndPoint",
            "the model validation of the API controller names the missing field");

        this.Scalar($"select count(*) from yaf_DeviceSubscription where UserID = {this.UserId("NoEndpoint")}").Should()
            .Be(0);
    }

    /// <inheritdoc />
    protected override void ConfigureServices(IServiceCollection services)
    {
        // push needs the keys of the forum (VapidConfiguration in appsettings.json)
        services.Configure<VapidConfiguration>(
            vapid =>
            {
                vapid.PublicKey = "public";
                vapid.PrivateKey = "private";
            });
    }

    private async static Task<HttpResponseMessage> SubscribeAsync(HttpClient browser, string json)
    {
        // the script reads the antiforgery token of the page
        using var page = await browser.GetAsync("/Profile/Subscriptions");

        page.StatusCode.Should().Be(HttpStatusCode.OK);

        var token = Regex.Match(
            await page.Content.ReadAsStringAsync(),
            "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");

        token.Success.Should().BeTrue("the page has a form with an antiforgery token");

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/Subscription/SubscribeDevice")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        request.Headers.Add("RequestVerificationToken", WebUtility.HtmlDecode(token.Groups[1].Value));
        request.Headers.Add("Accept", "application/json");
        request.Headers.UserAgent.ParseAdd(Chrome);

        return await browser.SendAsync(request);
    }
}
