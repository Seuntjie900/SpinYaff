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

namespace SpinYaff.Core.Services.Actors;

using SpinYaff.Types.Attributes;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The user of the current request: a thin adapter over <see cref="BoardContext.Current"/>,
/// every value is read when it is used.
/// </summary>
[Telemetry.NoServiceActivity]
[ExportService(ServiceLifetimeScope.InstancePerScope, null, typeof(ICurrentForumUser), typeof(IForumActor))]
internal class CurrentForumUser : ICurrentForumUser
{
    /// <summary>
    /// The HTTP context accessor.
    /// </summary>
    private readonly IHttpContextAccessor httpContextAccessor;

    /// <summary>
    /// Initializes a new instance of the <see cref="CurrentForumUser"/> class.
    /// </summary>
    /// <param name="httpContextAccessor">The HTTP context accessor.</param>
    public CurrentForumUser(IHttpContextAccessor httpContextAccessor)
    {
        this.httpContextAccessor = httpContextAccessor;
    }

    /// <inheritdoc />
    public int BoardId => BoardContext.Current.PageBoardID;

    /// <inheritdoc />
    public int UserId => BoardContext.Current.PageUserID;

    /// <inheritdoc />
    public User User => BoardContext.Current.PageUser;

    /// <inheritdoc />
    public bool IsGuest => BoardContext.Current.IsGuest;

    /// <inheritdoc />
    public bool IsAdmin => BoardContext.Current.IsAdmin;

    /// <inheritdoc />
    public bool IsHostAdmin => BoardContext.Current.PageUser.UserFlags.IsHostAdmin;

    /// <inheritdoc />
    public bool IsModeratorInAnyForum => BoardContext.Current.IsModeratorInAnyForum;

    /// <inheritdoc />
    public string IpAddress => this.httpContextAccessor.HttpContext?.GetUserRealIPAddress();

    /// <inheritdoc />
    public string DisplayName => BoardContext.Current.PageUser.DisplayOrUserName();

    /// <inheritdoc />
    public int PageForumId => BoardContext.Current.PageForumID;

    /// <inheritdoc />
    public ForumRights PageForumRights
    {
        get
        {
            var context = BoardContext.Current;

            return context.PageForumID > 0
                       ? new ForumRights(
                           context.PageForumID,
                           context.ForumReadAccess,
                           context.ForumPostAccess,
                           context.ForumReplyAccess,
                           context.ForumPriorityAccess,
                           context.ForumPollAccess,
                           context.ForumVoteAccess,
                           context.ForumModeratorAccess,
                           context.ForumEditAccess,
                           context.ForumDeleteAccess,
                           context.UploadAccess,
                           context.DownloadAccess,
                           context.IsForumModerator)
                       : null;
        }
    }
}
