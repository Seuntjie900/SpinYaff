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


namespace SpinYaff.Types.Interfaces.Services;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The conversations of a topic (upstream YAF.NET 97e227c697): a post replies to a post (the reply button of a post),
/// quotes posts of the topic or mentions members (then it answers their last post before); the posts connected that way
/// are a conversation. The first post is not part of a conversation (every reply answers it).
/// </summary>
public interface IConversationService
{
    /// <summary>
    /// The posts of a topic with the posts they reply to or quote (the shown posts: approved, not deleted unless
    /// <paramref name="showDeleted"/>), cached until the topic gets a new post.
    /// </summary>
    /// <param name="topic">The topic.</param>
    /// <param name="showDeleted">Whether the deleted posts are shown.</param>
    /// <returns>The graph and the sizes of the conversations.</returns>
    ConversationIndex GetIndex(Topic topic, bool showDeleted);
}
