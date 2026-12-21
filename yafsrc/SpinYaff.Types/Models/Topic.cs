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

namespace SpinYaff.Types.Models;

/// <summary>
/// A class which represents the Topic table.
/// </summary>
[Serializable]
public class Topic : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the forum.
    /// </summary>
    /// <value>The forum.</value>
    public Forum Forum { get; set; }

    /// <summary>
    /// Gets or sets the forum id.
    /// </summary>
    public int ForumID { get; set; }

    /// <summary>
    /// Gets or sets the user id.
    /// </summary>
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the user name.
    /// </summary>
    public string UserName { get; set; }

    /// <summary>
    /// Gets or sets the posted.
    /// </summary>
    public DateTime Posted { get; set; }

    /// <summary>
    /// Gets or sets the topic name.
    /// </summary>
    public string TopicName { get; set; }

    /// <summary>
    /// Gets or sets the views.
    /// </summary>
    public int Views { get; set; }

    /// <summary>
    /// Gets or sets the priority.
    /// </summary>
    public short Priority { get; set; }

    /// <summary>
    /// Gets or sets the poll id.
    /// </summary>
    public int? PollID { get; set; }

    /// <summary>
    /// Gets or sets the topic moved id.
    /// </summary>
    public int? TopicMovedID { get; set; }

    /// <summary>
    /// Gets or sets the last posted.
    /// </summary>
    public DateTime? LastPosted { get; set; }

    /// <summary>
    /// Gets or sets the last message id.
    /// </summary>
    public int? LastMessageID { get; set; }

    /// <summary>
    /// Gets or sets the last user id.
    /// </summary>
    public int? LastUserID { get; set; }

    /// <summary>
    /// Gets or sets the last user name.
    /// </summary>
    public string LastUserName { get; set; }

    /// <summary>
    /// Gets or sets the number of posts.
    /// </summary>
    public int NumPosts { get; set; }

    /// <summary>
    /// Gets or sets the topic flags.
    /// </summary>
    public TopicFlags TopicFlags
    {
        get => new(this.Flags);

        set => this.Flags = value.BitValue;
    }

    /// <summary>
    /// Gets or sets the flags.
    /// </summary>
    public int Flags { get; set; }

    /// <summary>
    /// Gets or sets the answer message id.
    /// </summary>
    public int? AnswerMessageId { get; set; }

    /// <summary>
    /// Gets or sets the last message flags.
    /// </summary>
    public int? LastMessageFlags { get; set; }

    /// <summary>
    /// Gets or sets the topic image.
    /// </summary>
    public string TopicImage { get; set; }

    /// <summary>
    /// Gets or sets the description.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the status.
    /// </summary>
    public string Status { get; set; }

    /// <summary>
    /// Gets or sets the styles.
    /// </summary>
    public string Styles { get; set; }

    /// <summary>
    /// Gets or sets the link date.
    /// </summary>
    public DateTime? LinkDate { get; set; }

    /// <summary>
    /// Gets or sets the user display name.
    /// </summary>
    public string UserDisplayName { get; set; }

    /// <summary>
    /// Gets or sets the last user display name.
    /// </summary>
    public string LastUserDisplayName { get; set; }

    /// <summary>
    /// Gets or sets the end of the priority (sticky or announcement): then the topic is a normal topic again
    /// (null: the priority stays).
    /// </summary>
    public DateTime? PriorityEnd { get; set; }

    /// <summary>
    /// Gets or sets the version of the product of the forum the topic applies to (null: any version).
    /// </summary>
    public string Version { get; set; }
}