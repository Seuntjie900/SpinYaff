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

namespace SpinYaff.Types.Interfaces.Data.Stores;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;

/// <summary>
/// The data operations of <see cref="TopicTag"/> (50-01: the engine behind the repository extensions).
/// </summary>
internal interface ITopicTagStore
{
    /// <summary>
    /// Adds Topic Tag
    /// </summary>
    /// <param name="tagId">
    /// The tag Id.
    /// </param>
    /// <param name="topicId">
    /// The topic ID.
    /// </param>
    void Add(int tagId, int topicId);

    /// <summary>
    /// Add New or existing tags to a topic
    /// </summary>
    /// <param name="tagsString">
    /// The tags as delimited string.
    /// </param>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    Task AddTagsToTopicAsync(string tagsString, int topicId);

    /// <summary>
    /// List all Topic Tags
    /// </summary>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    List<Tuple<TopicTag, Tag>> List(int topicId);

    /// <summary>
    /// Lists all tags By topic.
    /// </summary>
    /// <returns>List with all tags as delimited string.</returns>
    List<Tag> ListAll();

    /// <summary>
    /// List all Topic Tags
    /// </summary>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    string ListAsDelimitedString(int topicId);
}
