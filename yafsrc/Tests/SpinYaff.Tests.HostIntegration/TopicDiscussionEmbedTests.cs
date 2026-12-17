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

using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;

using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.Extensions.DependencyInjection;

using Sample.HelloExtension;

using SpinYaff.Core.Extensibility;
using SpinYaff.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// A custom page in another area embeds the discussion of a topic (the <c>TopicDiscussion</c> view component of the
/// sample extension's <c>/Embed/HelloDiscussion</c>): the page has no topic or forum of its own, the posts, links,
/// quick reply, moderator items and pager belong to the embedded topic.
/// </summary>
[TestFixture]
[NonParallelizable]
public class TopicDiscussionEmbedTests : ForumHostTests
{
    private const string EmbedPage = "/Embed/HelloDiscussion";

    [OneTimeSetUp]
    public async Task ChangeSettings()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // one post per page: a topic with a reply has two pages; the posts of a test follow each other
        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/HostSettings",
            "Save",
            new Dictionary<string, string>
            {
                ["Input.PostsPerPage"] = "1", ["Input.PostFloodDelay"] = "0", ["Input.ShowQuickAnswer"] = "true"
            });

        response.StatusCode.Should().Be(HttpStatusCode.OK, HtmlForms.PageMessages(body));
    }

    [OneTimeTearDown]
    public void ClearExtensions()
    {
        // the registry of the extensions is static, the other fixtures start the forum without the extension
        ForumExtensionRegistry.Default.Clear();
    }

    [Test]
    public async Task Guest_Sees_The_Posts_With_The_Links_Of_The_Embedded_Topic()
    {
        await this.RegisterAsync("EmbedAuthor");

        var messageId = await this.PostTopicAsync("EmbedAuthor", "Embedded topic", "The embedded first post");
        var topicId = this.TopicOf(messageId);

        using var guest = this.Host.CreateBrowser();

        var embedded = await this.OpenAsync(guest, $"{EmbedPage}?topic={topicId}");
        var topicPage = await this.OpenAsync(guest, $"/Posts/{topicId}/topic");

        embedded.Body.TextContent.Should().Contain("The embedded first post");

        var link = PostLink(embedded, messageId);

        link.Should().Contain($"/{messageId}/", "the post links to its own post page");
        link.Should().Be(PostLink(topicPage, messageId), "the topic page links the post the same way");
    }

    [Test]
    public async Task Member_Replies_With_The_Quick_Reply_And_Returns_To_The_Page()
    {
        await this.RegisterAsync("EmbedStarter");
        await this.RegisterAsync("EmbedReplier");

        var messageId = await this.PostTopicAsync("EmbedStarter", "Topic to reply", "Reply to me");
        var topicId = this.TopicOf(messageId);
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        using var member = await this.SignInAsync("EmbedReplier");

        var page = $"{EmbedPage}?topic={topicId}";
        var embedded = await this.OpenAsync(member, page);

        // the quote and reply links of the post are links to the embedded topic and its forum
        var quote = embedded.QuerySelectorAll("a.post-action").Select(a => a.GetAttribute("href"))
            .First(href => href?.Contains($"q={messageId}") == true);

        quote.Should().Contain($"t={topicId}").And.Contain($"f={forumId}");

        // the quick reply dialog of the post is the dialog of the embedded topic, it returns to the page
        var dialog = embedded.QuerySelectorAll("[data-bs-toggle=ajax-modal]").Select(a => a.GetAttribute("data-url"))
            .First(url => url?.Contains("QuickReply") == true);

        dialog.Should().Contain($"/{topicId}/").And.Contain("returnUrl=");

        using (var dialogResponse = await member.GetAsync(dialog))
        {
            var dialogBody = await dialogResponse.Content.ReadAsStringAsync();

            dialogResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            dialogBody.Should().Contain($"t={topicId}").And.Contain("returnUrl=");
        }

        // the quick reply below the posts answers the embedded topic and shows the page again
        var form = embedded.QuerySelector("#quickReply form") as IHtmlFormElement;

        form.Should().NotBeNull("the member can reply to the topic");
        form!.GetAttribute("action").Should().Contain($"t={topicId}").And.Contain($"f={forumId}");

        using var request = HtmlForms.JsonRequest(
            form,
            page,
            new Dictionary<string, string> { ["QuickReplyEditor"] = "The quick reply of the embedded page" });

        using var reply = await member.SendAsync(request);

        var answer = await reply.Content.ReadAsStringAsync();

        reply.StatusCode.Should().Be(HttpStatusCode.OK, answer);
        answer.Should().Contain($"{EmbedPage}?topic={topicId}#discussion", "the reply returns to the page");

        this.Scalar($"select count(*) from yaf_Message where TopicID = {topicId}")
            .Should().Be(2, $"the reply is a post of the embedded topic: {answer}");
    }

    [Test]
    public async Task Pager_Pages_Within_The_Custom_Page()
    {
        await this.RegisterAsync("EmbedPager");

        var firstId = await this.PostTopicAsync("EmbedPager", "Topic with pages", "The post of page one");
        var topicId = this.TopicOf(firstId);

        await this.ReplyAsync(HostApplication.AdminName, topicId, "The post of page two");

        using var guest = this.Host.CreateBrowser();

        var embedded = await this.OpenAsync(guest, $"{EmbedPage}?topic={topicId}");

        var pageTwo = embedded.QuerySelectorAll(".pagination a").Select(a => a.GetAttribute("href"))
            .FirstOrDefault(href => href?.Contains("p=2") == true);

        pageTwo.Should().NotBeNull("the discussion has two pages (one post per page)");
        pageTwo.Should().StartWith(EmbedPage).And.Contain($"topic={topicId}");

        var second = await this.OpenAsync(guest, pageTwo);

        second.Body.TextContent.Should().Contain("The post of page two").And.NotContain("The post of page one");
        second.QuerySelector(".post-number")!.TextContent.Trim().Should().Be("#2", "the posts are numbered with the page");
    }

    [Test]
    public async Task Moderator_Items_Follow_The_Forum_Of_The_Embedded_Topic()
    {
        await this.RegisterAsync("EmbedPoster");
        await this.RegisterAsync("EmbedReader");

        var messageId = await this.PostTopicAsync("EmbedPoster", "Topic to moderate", "Move me");
        var topicId = this.TopicOf(messageId);
        var move = $"/MoveMessage/{messageId}";

        // the page has no forum: the admin moderates the forum of the topic, the member does not
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var adminTopicPage = await this.OpenAsync(admin, $"/Posts/{topicId}/topic");
        var adminEmbedded = await this.OpenAsync(admin, $"{EmbedPage}?topic={topicId}");

        Links(adminTopicPage).Should().Contain(move, "the admin moderates the forum of the topic");
        Links(adminEmbedded).Should().Contain(move, "the embedded posts have the moderator items of the forum");

        using var member = await this.SignInAsync("EmbedReader");

        Links(await this.OpenAsync(member, $"{EmbedPage}?topic={topicId}")).Should().NotContain(move);
    }

    [Test]
    public async Task Topic_Page_Shows_Its_Discussion_As_Before()
    {
        await this.RegisterAsync("TopicPageAuthor");

        var messageId = await this.PostTopicAsync("TopicPageAuthor", "Topic page topic", "The post of the topic page");
        var topicId = this.TopicOf(messageId);
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var topicPage = await this.OpenAsync(admin, $"/Posts/{topicId}/topic");

        topicPage.Body.TextContent.Should().Contain("The post of the topic page");
        PostLink(topicPage, messageId).Should().Contain($"/{messageId}/");

        var quote = Links(topicPage).First(href => href?.Contains($"q={messageId}") == true);

        quote.Should().Contain($"t={topicId}").And.Contain($"f={forumId}");

        // the quick reply dialog of the topic page has no return url, the reply shows the new post
        var dialog = topicPage.QuerySelectorAll("[data-bs-toggle=ajax-modal]").Select(a => a.GetAttribute("data-url"))
            .First(url => url?.Contains("QuickReply") == true);

        dialog.Should().Contain($"/{topicId}/").And.NotContain("returnUrl");

        var form = (IHtmlFormElement)topicPage.QuerySelector("#quickReply form")!;

        form.GetAttribute("action").Should().Contain($"t={topicId}").And.NotContain("returnUrl");

        topicPage.QuerySelector("#live-posts")!.GetAttribute("data-new-posts-url").Should().Contain($"/{topicId}/").And.Contain("NewPosts");
    }

    /// <inheritdoc />
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddForumExtension<HelloExtension>();

        // like a website with the forum in an area: the pages of other areas find the views of the forum
        services.Configure<RazorViewEngineOptions>(options => options.AreaPageViewLocationFormats.Add("/Pages/{0}.cshtml"));
    }

    private static string PostLink(IDocument document, int messageId)
    {
        var link = document.QuerySelector($"#post{messageId}");

        link.Should().NotBeNull($"the post {messageId} is shown");

        return link!.GetAttribute("href");
    }

    private static List<string> Links(IDocument document)
    {
        return [.. document.QuerySelectorAll("a[href]").Select(a => a.GetAttribute("href"))];
    }

    /// <summary>
    /// Opens a page (it must be shown) and parses it.
    /// </summary>
    private async Task<IDocument> OpenAsync(HttpClient browser, string page)
    {
        var (response, body) = await HtmlForms.GetAsync(browser, page);

        response.StatusCode.Should().Be(
            HttpStatusCode.OK,
            $"{page} is shown: {HtmlForms.PageMessages(body)} {string.Join(Environment.NewLine, this.EventLogErrors())}");

        return await new HtmlParser().ParseDocumentAsync(body);
    }

    /// <summary>
    /// The user posts a topic in the first forum and returns the id of its post.
    /// </summary>
    private async Task<int> PostTopicAsync(string user, string subject, string message)
    {
        using var browser = await this.SignInAsync(user);

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        var (response, body) = await HtmlForms.SubmitAsync(
            browser,
            $"/PostTopic/{forumId}",
            "PostReply",
            new Dictionary<string, string> { ["Input.TopicSubject"] = subject, ["Input.Editor"] = message });

        response.StatusCode.Should().Be(HttpStatusCode.OK, HtmlForms.PageMessages(body));

        var messageId = (int)this.Scalar(
            $"select max(m.MessageID) from yaf_Message m join yaf_Topic t on t.TopicID = m.TopicID where t.Topic = '{subject}'");

        messageId.Should().BeGreaterThan(0, $"the topic is posted: {HtmlForms.PageMessages(body)}");

        return messageId;
    }

    /// <summary>
    /// The user replies to the topic with the reply page.
    /// </summary>
    private async Task ReplyAsync(string user, long topicId, string message)
    {
        using var browser = await this.SignInAsync(user);

        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        var (response, body) = await HtmlForms.SubmitAsync(
            browser,
            $"/PostMessage?t={topicId}&f={forumId}",
            "PostReply",
            new Dictionary<string, string> { ["Input.Editor"] = message });

        response.StatusCode.Should().Be(HttpStatusCode.OK, HtmlForms.PageMessages(body));

        this.Scalar($"select count(*) from yaf_Message where TopicID = {topicId} and Message like '%{message}%'")
            .Should().Be(1, $"the reply is posted: {HtmlForms.PageMessages(body)}");
    }

    private long TopicOf(int messageId)
    {
        return this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");
    }
}
