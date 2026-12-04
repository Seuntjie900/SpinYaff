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

using ServiceStack.DataAnnotations;

namespace YAF.Types.Models;

/// <summary>
/// A class which represents the Activity table.
/// </summary>
[Serializable]
[CompositeIndex(nameof(UserID), nameof(Notification), nameof(Created))]
public class Activity : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the user id.
    /// </summary>
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the created.
    /// </summary>
    public DateTime Created { get; set; }

    /// <summary>
    /// Gets or sets the flags.
    /// </summary>
    public int Flags { get; set; }

    /// <summary>
    /// Gets or sets the message flags.
    /// </summary>
    [Ignore]
    public ActivityFlags ActivityFlags
    {
        get => new(this.Flags);

        set => this.Flags = value.BitValue;
    }

    /// <summary>
    /// Gets or sets the topic id.
    /// </summary>
    public int? TopicID { get; set; }

    /// <summary>
    /// Gets or sets the message id.
    /// </summary>
    public int? MessageID { get; set; }

    /// <summary>
    /// Gets or sets the user id.
    /// </summary>
    public int? FromUserID { get; set; }

    /// <summary>
    /// Gets or sets the achievement the user has unlocked (activity <see cref="ActivityFlags.UnlockedAchievement"/>).
    /// </summary>
    public int? AchievementID { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether notification.
    /// </summary>
    [Default(typeof(bool), "0")]
    public bool Notification { get; set; }

    /// <summary>
    /// Gets or sets the key of the notification type (e.g. <c>Forum.Mention</c>); null for the rows written before the
    /// notification types, their type comes from the <see cref="Flags"/>.
    /// </summary>
    [StringLength(128)]
    public string TypeKey { get; set; }

    /// <summary>
    /// Gets or sets the type of the entity the notification is about (e.g. <c>Content.Submission</c>).
    /// </summary>
    [StringLength(64)]
    public string EntityType { get; set; }

    /// <summary>
    /// Gets or sets the key of the entity the notification is about (e.g. <c>42</c>).
    /// </summary>
    [StringLength(128)]
    public string EntityKey { get; set; }

    /// <summary>
    /// Gets or sets the link of the notification.
    /// </summary>
    [StringLength(1024)]
    public string Url { get; set; }

    /// <summary>
    /// Gets or sets the payload of the notification (JSON).
    /// </summary>
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string Data { get; set; }
}