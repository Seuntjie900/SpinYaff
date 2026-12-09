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

using Microsoft.Extensions.DependencyInjection;

using Sample.HelloExtension;

using SpinYaff.Core.Extensibility;
using SpinYaff.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The sample extension (<c>samples/SpinYaff.Sample.Extension</c>) in the hosted forum: its pages with their security,
/// its menu entries, texts, settings, install and static files.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ExtensionTests : ForumHostTests
{
    [OneTimeTearDown]
    public void ClearExtensions()
    {
        // the registry of the extensions is static, the other fixtures start the forum without the extension
        ForumExtensionRegistry.Default.Clear();
    }

    [Test]
    public async Task Extension_Is_Installed_For_The_Board()
    {
        using var browser = this.Host.CreateBrowser();

        using var response = await browser.GetAsync("/");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        this.Value("select Value from yaf_Registry where Name = 'ext.hello.version' and BoardID = 1").Should().Be("1.0");
        this.Value("select Value from yaf_Registry where Name = 'hello.greeting' and BoardID = 1").Should()
            .Be("Hello from the sample extension!", "the install stored the default settings");
    }

    [Test]
    public async Task Guest_Opens_The_Public_Page()
    {
        using var browser = this.Host.CreateBrowser();

        var body = await OkAsync(browser, "/Hello/Public");

        body.Should().Contain("Hello from the sample extension!", "the greeting of the settings");
        body.Should().Contain("The page for members", "the text of the embedded language file");
        body.Should().Contain("href=\"/Hello/Members\"", "the link of the yaf-page tag helper");
        body.Should().Contain("href=\"/Hello/Public\"", "the entry of the main menu");
        body.Should().Contain("_content/Sample.HelloExtension/css/hello.css");
    }

    [Test]
    public async Task Members_Page_Is_For_Members()
    {
        using (var guest = this.Host.CreateBrowser())
        {
            using var response = await guest.GetAsync("/Hello/Members");

            response.StatusCode.Should().Be(HttpStatusCode.Redirect);
            response.Headers.Location!.ToString().Should().Contain("Login", "a guest signs in first");
        }

        await this.RegisterAsync("HelloMember");

        using var member = await this.SignInAsync("HelloMember");

        (await OkAsync(member, "/Hello/Members")).Should().Contain("Only members see this page.");
    }

    [Test]
    public async Task Suspended_Member_Gets_The_Suspension()
    {
        var userId = await this.RegisterAsync("HelloSuspended");

        using var member = await this.SignInAsync("HelloSuspended");

        this.Scalar($"update yaf_User set Suspended = '2099-01-01 00:00:00', SuspendedReason = 'Test' where UserID = {userId}");

        using var response = await member.GetAsync("/Hello/Public");

        response.StatusCode.Should().Be(HttpStatusCode.Redirect, "the rules of the forum run for the custom pages too");
        response.Headers.Location!.ToString().Should().Contain("Info");
    }

    [Test]
    public async Task Host_Admin_Changes_The_Settings()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        (await OkAsync(admin, "/Admin/Admin")).Should().Contain("href=\"/Hello/Admin\"", "the entry of the admin menu");

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Hello/Admin",
            values: new Dictionary<string, string> { ["Greeting"] = "Hi from the admin" });

        response.StatusCode.Should().Be(HttpStatusCode.OK, HtmlForms.PageMessages(body));

        using var guest = this.Host.CreateBrowser();

        (await OkAsync(guest, "/Hello/Public")).Should().Contain("Hi from the admin");

        this.Scalar("delete from yaf_Registry where Name = 'hello.greeting' and BoardID = 1");
    }

    [Test]
    public async Task Admin_Needs_The_Page_Access()
    {
        var helperId = await this.RegisterAsync("HelloAdmin");
        var administrators = this.Scalar("select GroupID from yaf_Group where Name = 'Administrators' and BoardID = 1");

        using (var hostAdmin = await this.SignInAsync(HostApplication.AdminName))
        {
            var (added, addedBody) = await HtmlForms.SubmitAsync(
                hostAdmin,
                "/Admin/Users",
                "BulkAddRole",
                new Dictionary<string, string> { ["SelectedUsers"] = helperId.ToString(), ["BulkRole"] = administrators.ToString() });

            added.StatusCode.Should().Be(HttpStatusCode.OK, HtmlForms.PageMessages(addedBody));
        }

        using var admin = await this.SignInAsync("HelloAdmin");

        (await this.StatusAsync(admin, "/Hello/Admin")).Should().NotBe(HttpStatusCode.OK, "no page access");

        this.Scalar($"insert into yaf_AdminPageUserAccess (UserID, PageName) values ({helperId}, 'Hello/Admin')");

        (await this.StatusAsync(admin, "/Hello/Admin")).Should().Be(HttpStatusCode.OK, "the page is granted to the admin");

        this.Scalar($"delete from yaf_AdminPageUserAccess where UserID = {helperId}");
        this.Scalar($"insert into yaf_GroupPageAccess (GroupID, PageName) values ({administrators}, 'Hello/Admin')");

        (await this.StatusAsync(admin, "/Hello/Admin")).Should().Be(HttpStatusCode.OK, "the page is granted to the group");

        this.Scalar("delete from yaf_GroupPageAccess where PageName = 'Hello/Admin'");
    }

    [Test]
    public async Task Active_Users_Show_The_Custom_Page()
    {
        await this.RegisterAsync("HelloVisitor");

        using (var visitor = await this.SignInAsync("HelloVisitor"))
        {
            await OkAsync(visitor, "/Hello/Public");
        }

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        (await OkAsync(admin, "/active-users/0")).Should().Contain("Greeting the world", "the location text of the page");
    }

    [Test]
    public async Task Member_Waves_At_The_Admins()
    {
        await this.RegisterAsync("HelloWaver");

        var adminId = this.UserId(HostApplication.AdminName);
        var unread = $"select count(*) from yaf_Activity where UserID = {adminId} and TypeKey = 'Hello.Waved' and Notification = 1";

        using (var member = await this.SignInAsync("HelloWaver"))
        {
            var (response, body) = await HtmlForms.SubmitAsync(member, "/Hello/Members", "Wave");

            response.StatusCode.Should().Be(HttpStatusCode.OK, HtmlForms.PageMessages(body));
        }

        this.Scalar(unread).Should().Be(1, "the admin got the notification of the extension");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        (await OkAsync(admin, "/Notification")).Should().Contain("waved at you", "the text of the extension's type");

        await OkAsync(admin, "/Hello/Public");

        this.Scalar(unread).Should().Be(0, "opening the page marks the waves as read");
    }

    /// <inheritdoc />
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddForumExtension<HelloExtension>();
    }

    private async static Task<string> OkAsync(HttpClient browser, string path)
    {
        using var response = await browser.GetAsync(path);

        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK, $"{path}: {HtmlForms.PageMessages(body)}");

        return body;
    }

    private async Task<HttpStatusCode> StatusAsync(HttpClient browser, string path)
    {
        using var response = await browser.GetAsync(path);

        return response.StatusCode;
    }
}
