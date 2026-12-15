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

namespace SpinYaff.Types.Modals;

/// <summary>
/// Class QuickReplyModal.
/// </summary>
public class QuickReplyModal
{
    /// <summary>
    /// Gets or sets the quick reply editor.
    /// </summary>
    /// <value>The quick reply editor.</value>
    /// <remarks>Not [Required]: the reply action answers an empty text with its own (localized) message.</remarks>
    public string QuickReplyEditor { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether [topic watch].
    /// </summary>
    /// <value><c>true</c> if [topic watch]; otherwise, <c>false</c>.</value>
    public bool TopicWatch { get; set; }

    /// <summary>
    /// Gets or sets the topic of the reply (null: the topic of the page). Not a field of the form.
    /// </summary>
    public int? TopicId { get; set; }

    /// <summary>
    /// Gets or sets the forum of the topic (null: the forum of the page). Not a field of the form.
    /// </summary>
    public int? ForumId { get; set; }

    /// <summary>
    /// Gets or sets the local url shown after the reply instead of the new post (e.g. the custom page that
    /// embeds the discussion). Not a field of the form: the reply action gets it from the query.
    /// </summary>
    public string ReturnUrl { get; set; }

    /// <summary>
    /// Gets or sets the date of the draft that is shown in the editor (or null).
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public DateTime? DraftRestored { get; set; }
}