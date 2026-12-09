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

namespace SpinYaff.Core.Model;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Data;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The Topic Tag repository extensions.
/// </summary>
public static class TopicTagRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
        extension(IRepository<TopicTag> repository)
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
        public void Add(int tagId, int topicId)
        {
            repository.Stores.Get<ITopicTagStore>().Add(tagId, topicId);
        }

        /// <summary>
        /// Add New or existing tags to a topic
        /// </summary>
        /// <param name="tagsString">
        /// The tags as delimited string.
        /// </param>
        /// <param name="topicId">
        /// The topic id.
        /// </param>
        public Task AddTagsToTopicAsync(string tagsString, int topicId)
        {
            return repository.Stores.Get<ITopicTagStore>().AddTagsToTopicAsync(tagsString, topicId);
        }

        /// <summary>
        /// List all Topic Tags
        /// </summary>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        public List<Tuple<TopicTag, Tag>> List(int topicId)
        {
            return repository.Stores.Get<ITopicTagStore>().List(topicId);
        }

        /// <summary>
        /// Lists all tags By topic.
        /// </summary>
        /// <returns>List with all tags as delimited string.</returns>
        public List<Tag> ListAll()
        {
            return repository.Stores.Get<ITopicTagStore>().ListAll();
        }

        /// <summary>
        /// List all Topic Tags
        /// </summary>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        public string ListAsDelimitedString(int topicId)
        {
            return repository.Stores.Get<ITopicTagStore>().ListAsDelimitedString(topicId);
        }
    }
}