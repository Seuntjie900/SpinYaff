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

using YAF.Types.Objects;

namespace YAF.Types.Models;

/// <summary>
/// A link of an entity of an extension (e.g. a submission of a content extension) to a topic or an attachment of the
/// forum. The forum's tables stay unchanged: an extension keeps its own tables and links them here.
/// </summary>
[Serializable]
[UniqueConstraint(nameof(ExtensionName), nameof(EntityType), nameof(EntityKey), nameof(TopicID), nameof(AttachmentID), Name = "UC_ExternalLink_Entity")]
public class ExternalLink : IEntity, IHaveID, IHaveBoardID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    [Alias("ExternalLinkID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the board id.
    /// </summary>
    [References(typeof(Board))]
    [Required]
    public int BoardID { get; set; }

    /// <summary>
    /// Gets or sets the name of the extension (<c>Content</c>).
    /// </summary>
    [Required]
    [StringLength(64)]
    public string ExtensionName { get; set; }

    /// <summary>
    /// Gets or sets the type of the entity (<c>Submission</c>).
    /// </summary>
    [Required]
    [StringLength(64)]
    public string EntityType { get; set; }

    /// <summary>
    /// Gets or sets the key of the entity (<c>42</c>, a string so that GUID keys work too).
    /// </summary>
    [Required]
    [StringLength(128)]
    public string EntityKey { get; set; }

    /// <summary>
    /// Gets or sets the linked topic.
    /// </summary>
    [References(typeof(Topic))]
    [Index]
    public int? TopicID { get; set; }

    /// <summary>
    /// Gets or sets the linked attachment.
    /// </summary>
    [References(typeof(Attachment))]
    public int? AttachmentID { get; set; }

    /// <summary>
    /// Gets or sets the date of the link.
    /// </summary>
    [Required]
    public DateTime Created { get; set; }

    /// <summary>
    /// Gets the entity of the link.
    /// </summary>
    [Ignore]
    public ExternalLinkRef Entity => new(this.ExtensionName, this.EntityType, this.EntityKey);
}
