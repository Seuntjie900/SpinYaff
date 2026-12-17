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

namespace SpinYaff.Core.Helpers;

using System;

using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The post data helper wrapper.
/// </summary>
public class PostDataHelperWrapper
{
    /// <summary>
    /// The _forum flags.
    /// </summary>
    private ForumFlags forumFlags;

    /// <summary>
    /// The _message flags.
    /// </summary>
    private MessageFlags messageFlags;

    /// <summary>
    /// The _topic flags.
    /// </summary>
    private TopicFlags topicFlags;

    /// <summary>
    /// The rights of the user in the forum of the post (null: the rights in the forum of the page).
    /// </summary>
    private readonly ForumRights rights;

    /// <summary>
    /// Initializes a new instance of the <see cref="PostDataHelperWrapper"/> class.
    /// </summary>
    public PostDataHelperWrapper()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PostDataHelperWrapper"/> class.
    /// </summary>
    /// <param name="dataRow">
    /// The data row.
    /// </param>
    public PostDataHelperWrapper(PagedMessage dataRow)
        : this()
    {
        this.DataRow = dataRow;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PostDataHelperWrapper"/> class for a post of a topic that is not
    /// the topic of the page (a page that embeds the discussion of a topic).
    /// </summary>
    /// <param name="dataRow">
    /// The data row.
    /// </param>
    /// <param name="rights">
    /// The rights of the user in the forum of the post (null: the rights in the forum of the page).
    /// </param>
    public PostDataHelperWrapper(PagedMessage dataRow, ForumRights rights)
        : this(dataRow)
    {
        this.rights = rights;
    }

    /// <summary>
    /// Gets a value indicating whether the user moderates the forum of the post.
    /// </summary>
    public bool ModeratorAccess => this.rights?.Moderate ?? BoardContext.Current.ForumModeratorAccess;

    /// <summary>
    /// Gets a value indicating whether the user can edit own posts in the forum of the post.
    /// </summary>
    private bool EditAccess => this.rights?.Edit ?? BoardContext.Current.ForumEditAccess;

    /// <summary>
    /// Gets a value indicating whether the user can delete own posts in the forum of the post.
    /// </summary>
    private bool DeleteAccess => this.rights?.Delete ?? BoardContext.Current.ForumDeleteAccess;

    /// <summary>
    /// Gets a value indicating whether the user can reply in the forum of the post.
    /// </summary>
    private bool ReplyAccess => this.rights?.Reply ?? BoardContext.Current.ForumReplyAccess;

    /// <summary>
    /// Gets or sets DataRow.
    /// </summary>
    public PagedMessage DataRow {
        get;

        set {
            field = value;

            // get all flags for forum, topic and message
            if (field != null)
            {
                this.forumFlags = new ForumFlags(field.ForumFlags);
                this.topicFlags = new TopicFlags(field.TopicFlags);
                this.messageFlags = new MessageFlags(field.Flags);
            }
            else
            {
                this.forumFlags = new ForumFlags(0);
                this.topicFlags = new TopicFlags(0);
                this.messageFlags = new MessageFlags(0);
            }
        }
    }

    /// <summary>
    /// Gets UserId.
    /// </summary>
    public int UserId => this.DataRow.UserID;

    /// <summary>
    /// The is guest.
    /// </summary>
    public bool IsGuest => this.DataRow.IsGuest;

    /// <summary>
    /// Gets the message identifier.
    /// </summary>
    /// <value>
    /// The message identifier.
    /// </value>
    public int MessageId => this.DataRow?.MessageID ?? 0;

    /// <summary>
    /// Gets the topic identifier.
    /// </summary>
    /// <value>
    /// The topic identifier.
    /// </value>
    public int TopicId => this.DataRow?.TopicID ?? 0;

    /// <summary>
    /// IsLocked flag should only be used for "ghost" posts such as the
    /// Sponsor post that isn't really there.
    /// </summary>
    public bool IsLocked => this.messageFlags is { IsLocked: true };

    /// <summary>
    /// Gets a value indicating whether CanThankPost.
    /// </summary>
    public bool CanThankPost => this.DataRow.UserID != BoardContext.Current.PageUserID;

    /// <summary>
    /// Gets a value indicating whether CanEditPost.
    /// </summary>
    public bool CanEditPost =>
        (!this.PostLocked && !this.forumFlags.IsLocked && !this.topicFlags.IsLocked &&
         (this.UserId == BoardContext.Current.PageUserID && !this.DataRow.IsGuest || this.DataRow.IsGuest &&
          this.DataRow.IP == BoardContext.Current.Get<IHttpContextAccessor>().HttpContext
              .GetUserRealIPAddress()) || this.ModeratorAccess) &&
        this.EditAccess
        || WikiPostHelper.CanEditAsWiki(BoardContext.Current, this.messageFlags, this.topicFlags, this.forumFlags, this.rights);

    /// <summary>
    /// Gets a value indicating whether the post is a wiki post.
    /// </summary>
    public bool PostIsWiki => this.messageFlags.IsWiki;

    /// <summary>
    /// Gets a value indicating whether the user makes the post a wiki post or a normal post again.
    /// </summary>
    public bool CanChangeWiki => WikiPostHelper.CanChangeWiki(BoardContext.Current, this.UserId, this.messageFlags, this.rights);

    /// <summary>
    /// Gets a value indicating whether PostLocked.
    /// </summary>
    public bool PostLocked
    {
        get
        {
            // post is explicitly locked
            if (this.messageFlags.IsLocked)
            {
                return true;
            }

            // there is auto-lock period defined
            if (BoardContext.Current.IsAdmin || BoardContext.Current.BoardSettings.LockPosts <= 0)
            {
                return false;
            }

            // the lock period starts when the post was written, editing does not extend it
            return this.DataRow.Posted.AddDays(BoardContext.Current.BoardSettings.LockPosts) < DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Gets a value indicating whether Post is Deleted.
    /// </summary>
    public bool PostDeleted => this.messageFlags.IsDeleted;

    /// <summary>
    /// Gets a value indicating whether PostDeleted.
    /// </summary>
    public bool PostIsAnswer => this.messageFlags.IsAnswer;

    /// <summary>
    /// Gets a value indicating whether CanAttach.
    /// </summary>
    public bool CanAttach =>
        (!this.PostLocked && !this.forumFlags.IsLocked && !this.topicFlags.IsLocked &&
         this.UserId == BoardContext.Current.PageUserID || this.ModeratorAccess) &&
        BoardContext.Current.UploadAccess;

    /// <summary>
    /// Gets a value indicating whether CanDeletePost.
    /// </summary>
    public bool CanDeletePost =>
        (!this.PostLocked && !this.forumFlags.IsLocked && !this.topicFlags.IsLocked &&
         (this.UserId == BoardContext.Current.PageUserID && !this.DataRow.IsGuest || this.DataRow.IsGuest &&
          this.DataRow.IP == BoardContext.Current.Get<IHttpContextAccessor>().HttpContext
              .GetUserRealIPAddress()) || this.ModeratorAccess) &&
        this.DeleteAccess;

    /// <summary>
    /// Gets a value indicating whether CanUnDeletePost.
    /// </summary>
    public bool CanUnDeletePost =>
        this.PostDeleted && this.CanDeletePost
                         && (!this.DataRow.IsModeratorChanged || this.ModeratorAccess);

    /// <summary>
    /// Gets a value indicating whether CanReply.
    /// </summary>
    public bool CanReply =>
        (!this.messageFlags.IsLocked && !this.forumFlags.IsLocked && !this.topicFlags.IsLocked ||
         this.ModeratorAccess) && this.ReplyAccess;
}