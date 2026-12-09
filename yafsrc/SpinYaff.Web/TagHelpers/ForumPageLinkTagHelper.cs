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

namespace SpinYaff.Web.TagHelpers;

using Microsoft.AspNetCore.Routing;

using SpinYaff.Types.Pages;

/// <summary>
/// The link to a page by key, also a custom page: <c>&lt;a yaf-page="Content/Submit" yaf-route-id="5"&gt;</c>. The
/// link is built by the <see cref="ILinkBuilder"/>, so the view does not need to know the area of the page.
/// </summary>
[HtmlTargetElement("a", Attributes = PageAttributeName)]
public class ForumPageLinkTagHelper : TagHelper, IHaveServiceLocator
{
    /// <summary>
    /// The attribute with the key of the page.
    /// </summary>
    private const string PageAttributeName = "yaf-page";

    /// <summary>
    /// The prefix of the attributes with the route values.
    /// </summary>
    private const string RouteValuesPrefix = "yaf-route-";

    /// <summary>
    /// Initializes a new instance of the <see cref="ForumPageLinkTagHelper"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public ForumPageLinkTagHelper(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Gets or sets the key of the page.
    /// </summary>
    [HtmlAttributeName(PageAttributeName)]
    public string Page { get; set; }

    /// <summary>
    /// Gets or sets the route values (the attributes <c>yaf-route-*</c>).
    /// </summary>
    [HtmlAttributeName("yaf-all-route-data", DictionaryAttributePrefix = RouteValuesPrefix)]
    public IDictionary<string, string> RouteValues { get; set; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        var values = new RouteValueDictionary();

        foreach (var (key, value) in this.RouteValues)
        {
            values[key] = value;
        }

        output.Attributes.SetAttribute("href", this.Get<ILinkBuilder>().GetLink(new PageKey(this.Page), values));
    }
}
