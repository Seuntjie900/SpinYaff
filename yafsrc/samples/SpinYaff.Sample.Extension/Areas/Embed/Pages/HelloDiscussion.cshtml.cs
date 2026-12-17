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

namespace Sample.HelloExtension.Areas.Embed.Pages;

using SpinYaff.Core.BasePages;
using SpinYaff.Types.Pages;

/// <summary>
/// A page in an area of its own that embeds the discussion of a topic (the <c>TopicDiscussion</c> view component):
/// the posts, the quick reply and the pager. The topic is in the query value <c>topic</c>, not <c>t</c>, so the page
/// has no topic or forum of its own.
/// </summary>
/// <remarks>
/// The views of the component are in the pages of the forum, the website finds them from another area with a view
/// location, e.g. <c>options.AreaPageViewLocationFormats.Add("/Areas/Forums/Pages/{0}.cshtml")</c>
/// (<c>/Pages/{0}.cshtml</c> for the root forum application).
/// </remarks>
[ForumPageDescriptor(Key, TranslationPage = "HELLO", Audience = PageAudience.Everyone, Area = "Embed", LocationTextTag = "VIEWING")]
public class HelloDiscussionModel() : CustomForumPage(Key)
{
    /// <summary>
    /// The key of the page (its path in the area).
    /// </summary>
    public const string Key = "HelloDiscussion";

    /// <summary>
    /// Gets the topic of the discussion.
    /// </summary>
    public int TopicId { get; private set; }

    /// <summary>
    /// Gets the shown page of the discussion (zero based).
    /// </summary>
    public int PageIndex { get; private set; }

    /// <summary>
    /// Gets the url the quick reply returns to: this page.
    /// </summary>
    public string ReturnUrl { get; private set; }

    /// <summary>
    /// Shows the page.
    /// </summary>
    /// <param name="topic">The topic.</param>
    /// <param name="p">The page of the discussion (one based).</param>
    public void OnGet(int topic, int p = 1)
    {
        this.TopicId = topic;
        this.PageIndex = Math.Max(p, 1) - 1;
        this.ReturnUrl = $"{this.Request.Path}?topic={topic}#discussion";
    }
}
