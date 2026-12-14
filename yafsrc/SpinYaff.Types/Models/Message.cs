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

using SpinYaff.Types.Objects.Model;

/// <summary>
/// A class which represents the Message table.
/// </summary>
[Serializable]
public class Message : IEntity, IHaveID
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Message"/> class.
    /// </summary>
    public Message()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Message"/> class.
    /// </summary>
    /// <param name="row">
    /// The row.
    /// </param>
    public Message(PagedMessage row)
    {
        this.ID = row.MessageID;
        this.UserID = row.UserID;
        this.UserName = row.UserName;
        this.MessageText = row.Message;
        this.TopicID = row.TopicID;

        this.Posted = row.Posted;

        this.TopicName = row.Topic;

        this.Flags = row.Flags;

        this.Edited = row.Edited;
        this.EditReason = row.EditReason;
        this.EditedBy = row.EditedBy;

        try
        {
            this.Position = row.Position;
        }
        catch (Exception)
        {
            this.Position = 0;
        }

        try
        {
            this.IsModeratorChanged = row.IsModeratorChanged;
        }
        catch (Exception)
        {
            this.IsModeratorChanged = false;
        }

        try
        {
            this.DeleteReason = row.DeleteReason;
        }
        catch (Exception)
        {
            this.DeleteReason = string.Empty;
        }

        try
        {
            this.IP = row.IP;
        }
        catch (Exception)
        {
            this.IP = string.Empty;
        }

        try
        {
            this.ExternalMessageId = row.ExternalMessageId;
        }
        catch (Exception)
        {
            this.ExternalMessageId = string.Empty;
        }

        try
        {
            this.AnswerMessageId = row.AnswerMessageId;
        }
        catch (Exception)
        {
            this.AnswerMessageId = null;
        }

        try
        {
            this.Signature = row.Signature;
        }
        catch (Exception)
        {
            this.Signature = string.Empty;
        }
    }

    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the topic.
    /// </summary>
    public string TopicName { get; set; }

    /// <summary>
    /// Gets or sets the topic.
    /// </summary>
    /// <value>The topic.</value>
    public Topic Topic { get; set; }

    /// <summary>
    /// Gets or sets the topic id.
    /// </summary>

    public int TopicID { get; set; }

    /// <summary>
    /// Gets or sets the reply to.
    /// </summary>
    public int? ReplyTo { get; set; }

    /// <summary>
    /// Gets or sets the position.
    /// </summary>
    public int Position { get; set; }

    /// <summary>
    /// Gets or sets the indent.
    /// </summary>
    public int Indent { get; set; }

    /// <summary>
    /// Gets or sets the user.
    /// </summary>
    /// <value>The user.</value>
    public User User { get; set; }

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
    /// Gets or sets the message text.
    /// </summary>
    public string MessageText { get; set; }

    /// <summary>
    /// Gets or sets the IP.
    /// </summary>
    public string IP { get; set; }

    /// <summary>
    /// Gets or sets the edited.
    /// </summary>
    public DateTime? Edited { get; set; }

    /// <summary>
    /// Gets or sets the flags.
    /// </summary>
    public int Flags { get; set; }

    /// <summary>
    /// Gets or sets the message flags.
    /// </summary>
    public MessageFlags MessageFlags
    {
        get => new(this.Flags);

        set => this.Flags = value.BitValue;
    }

    /// <summary>
    /// Gets or sets the edit reason.
    /// </summary>
    public string EditReason { get; set; }

    /// <summary>
    /// Gets or sets the signature.
    /// </summary>
    public string Signature { get; set; }

    /// <summary>
    /// Gets or sets the is moderator changed.
    /// </summary>
    public bool? IsModeratorChanged { get; set; }

    /// <summary>
    /// Gets or sets the delete reason.
    /// </summary>
    public string DeleteReason { get; set; }

    /// <summary>
    /// Gets or sets the edited by.
    /// </summary>
    public int? EditedBy { get; set; }

    /// <summary>
    /// Gets or sets the external message id.
    /// </summary>
    public string ExternalMessageId { get; set; }

    /// <summary>
    /// Gets or sets the user display name.
    /// </summary>
    public string UserDisplayName { get; set; }

    /// <summary>
    /// Gets or sets the answer message id.
    /// </summary>
    public int? AnswerMessageId { get; set; }
}