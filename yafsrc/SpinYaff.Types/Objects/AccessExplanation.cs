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

namespace SpinYaff.Types.Objects;

using System;
using System.Collections.Generic;
using System.Linq;

using SpinYaff.Types.Flags;
using SpinYaff.Types.Models;

/// <summary>
/// The nine permissions of the access masks in the order of the access check (upstream YAF.NET fb6eb5659d).
/// </summary>
public static class ForumPermissions
{
    /// <summary>
    /// Gets the permissions.
    /// </summary>
    public static IReadOnlyList<AccessFlags.Flags> All { get; } =
    [
        AccessFlags.Flags.ReadAccess, AccessFlags.Flags.PostAccess, AccessFlags.Flags.ReplyAccess,
        AccessFlags.Flags.PriorityAccess, AccessFlags.Flags.PollAccess, AccessFlags.Flags.VoteAccess,
        AccessFlags.Flags.ModeratorAccess, AccessFlags.Flags.EditAccess, AccessFlags.Flags.DeleteAccess
    ];
}

/// <summary>
/// An access mask that gives a member or a role permissions in a forum: through a role (<paramref name="GroupId"/>) or
/// as the own access mask of the member (no role).
/// </summary>
/// <param name="GroupId">The role, or <see langword="null"/> for the own access mask of the member.</param>
/// <param name="GroupName">The name of the role.</param>
/// <param name="AccessMaskId">The access mask.</param>
/// <param name="AccessMaskName">The name of the access mask.</param>
/// <param name="Flags">The permissions of the access mask.</param>
public record AccessSource(int? GroupId, string GroupName, int AccessMaskId, string AccessMaskName, int Flags)
{
    /// <summary>
    /// Gets whether the access mask gives the permission.
    /// </summary>
    /// <param name="permission">The permission.</param>
    /// <returns>If it gives the permission.</returns>
    public bool Gives(AccessFlags.Flags permission) => (this.Flags & (int)permission) == (int)permission;
}

/// <summary>
/// The permissions of a member or a role in a forum and why.
/// </summary>
public class ForumAccessExplanation
{
    /// <summary>
    /// Gets or sets the forum.
    /// </summary>
    public Forum Forum { get; set; }

    /// <summary>
    /// Gets or sets the category of the forum.
    /// </summary>
    public Category Category { get; set; }

    /// <summary>
    /// Gets or sets the depth of the forum (0 for a forum of the category).
    /// </summary>
    public int Depth { get; set; }

    /// <summary>
    /// Gets or sets the access masks that give permissions.
    /// </summary>
    public List<AccessSource> Sources { get; set; } = [];

    /// <summary>
    /// Gets the permissions of all access masks.
    /// </summary>
    public int Flags => this.Sources.Aggregate(0, (flags, source) => flags | source.Flags);

    /// <summary>
    /// Gets whether a permission is given.
    /// </summary>
    /// <param name="permission">The permission.</param>
    /// <returns>If it is given.</returns>
    public bool Has(AccessFlags.Flags permission) => (this.Flags & (int)permission) == (int)permission;

    /// <summary>
    /// Gets the access masks that give a permission.
    /// </summary>
    /// <param name="permission">The permission.</param>
    /// <returns>The access masks.</returns>
    public List<AccessSource> GrantedBy(AccessFlags.Flags permission) =>
        [.. this.Sources.Where(source => source.Gives(permission))];

    /// <summary>
    /// Gets a value indicating whether the forum is locked for the member (a moderator posts in a locked forum).
    /// </summary>
    public bool LockedForUser => this.Forum.ForumFlags.IsLocked && !this.Has(AccessFlags.Flags.ModeratorAccess);
}

/// <summary>
/// What a member or the members of a role can do in every forum of the board.
/// </summary>
public class AccessExplanation
{
    /// <summary>
    /// Gets or sets the member, or <see langword="null"/> for a role.
    /// </summary>
    public User User { get; set; }

    /// <summary>
    /// Gets or sets the roles.
    /// </summary>
    public List<Group> Groups { get; set; } = [];

    /// <summary>
    /// Gets or sets the forums.
    /// </summary>
    public List<ForumAccessExplanation> Forums { get; set; } = [];

    /// <summary>
    /// Gets a value indicating whether a role is an admin role.
    /// </summary>
    public bool IsAdmin => this.Groups.Exists(g => new GroupFlags(g.Flags).IsAdmin);

    /// <summary>
    /// Gets a value indicating whether a role can upload.
    /// </summary>
    public bool UploadAccess => this.Groups.Exists(g => new GroupFlags(g.Flags).AllowUpload);

    /// <summary>
    /// Gets a value indicating whether a role can download.
    /// </summary>
    public bool DownloadAccess => this.Groups.Exists(g => new GroupFlags(g.Flags).AllowDownload);

    /// <summary>
    /// Gets the number of the forums the member can read.
    /// </summary>
    public int ReadableForums => this.Forums.Count(f => f.Has(AccessFlags.Flags.ReadAccess));
}
