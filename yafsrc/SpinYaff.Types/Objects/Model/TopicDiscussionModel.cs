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

using System.Collections.Generic;
using System.ComponentModel;

using SpinYaff.Types.Modals;

/// <summary>
/// The model of the topic discussion (the posts of a topic page, the quick reply and the pager).
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public class TopicDiscussionModel
{
    /// <summary>
    /// Gets or sets the topic id.
    /// </summary>
    public int TopicId { get; set; }

    /// <summary>
    /// Gets or sets the forum id of the topic.
    /// </summary>
    public int ForumId { get; set; }

    /// <summary>
    /// Gets or sets the topic name (the links of the live updates).
    /// </summary>
    public string TopicName { get; set; }

    /// <summary>
    /// Gets or sets the shown page (zero based).
    /// </summary>
    public int PageIndex { get; set; }

    /// <summary>
    /// Gets or sets the posts per page.
    /// </summary>
    public int PageSize { get; set; }

    /// <summary>
    /// Gets or sets the posts of the page.
    /// </summary>
    public List<PagedMessage> Messages { get; set; }

    /// <summary>
    /// Gets or sets the quick reply box (null: no quick reply).
    /// </summary>
    public QuickReplyModal QuickReply { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the discussion shows its own pager
    /// (the topic page shows the pager next to the topic actions).
    /// </summary>
    public bool ShowPager { get; set; }

    /// <summary>
    /// Gets or sets the topic, forum and forum rights of the posts when the topic is not the topic of the page
    /// (null: the posts use the topic and forum of the page).
    /// </summary>
    public TopicDiscussionContext Discussion { get; set; }
}
