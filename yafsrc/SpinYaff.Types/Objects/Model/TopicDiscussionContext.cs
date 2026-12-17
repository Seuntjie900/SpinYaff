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

namespace SpinYaff.Types.Objects.Model;

using System.ComponentModel;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The topic, forum, page and forum rights of a discussion that a page embeds (not the topic of the page): the
/// posts use them instead of the topic and forum of the page.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public class TopicDiscussionContext
{
    /// <summary>
    /// The key of the context in the view data of the posts.
    /// </summary>
    public const string ViewDataKey = "TopicDiscussionContext";

    /// <summary>
    /// Gets or sets the topic of the discussion.
    /// </summary>
    public Topic Topic { get; set; }

    /// <summary>
    /// Gets or sets the forum id of the topic.
    /// </summary>
    public int ForumId { get; set; }

    /// <summary>
    /// Gets or sets the shown page (zero based).
    /// </summary>
    public int PageIndex { get; set; }

    /// <summary>
    /// Gets or sets the rights of the user in the forum of the topic.
    /// </summary>
    public ForumRights Rights { get; set; }

    /// <summary>
    /// Gets or sets the local url shown after a quick reply (null: the new post).
    /// </summary>
    public string ReturnUrl { get; set; }
}
