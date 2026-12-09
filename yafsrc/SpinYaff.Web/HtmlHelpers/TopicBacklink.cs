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

namespace SpinYaff.Web.HtmlHelpers;

using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;

/// <summary>
/// The link of a topic back to the entity of an extension that the topic discusses.
/// </summary>
public static class TopicBacklinkHtmlHelper
{
    /// <summary>
    /// Renders the backlink of a topic ("This topic discusses: ..."), nothing when the topic is not linked to an
    /// entity of an extension or no extension shows the link (<see cref="IExternalLinkRenderer"/>).
    /// </summary>
    /// <param name="_">The html helper.</param>
    /// <param name="topicId">The topic.</param>
    /// <returns>The backlink.</returns>
    public static async Task<IHtmlContent> TopicBacklinkAsync(this IHtmlHelper _, int topicId)
    {
        var context = BoardContext.Current;
        var backlink = await context.Get<IExternalLinkService>().GetBacklinkAsync(topicId);

        if (backlink is null || backlink.Url.IsNotSet())
        {
            return HtmlString.Empty;
        }

        var link = new TagBuilder(HtmlTag.A);
        link.MergeAttribute(HtmlAttribute.Href, backlink.Url);
        link.InnerHtml.Append(backlink.Text.IsSet() ? backlink.Text : backlink.Url);

        var alert = new TagBuilder(HtmlTag.Div);
        alert.AddCssClass("alert alert-info");
        alert.MergeAttribute("role", "alert");
        alert.InnerHtml.AppendHtml("<i class=\"fa fa-link me-1\"></i>");
        alert.InnerHtml.Append(context.Get<ILocalization>().GetText("POSTS", "EXTERNAL_BACKLINK"));
        alert.InnerHtml.Append(" ");
        alert.InnerHtml.AppendHtml(link);

        return alert;
    }
}
