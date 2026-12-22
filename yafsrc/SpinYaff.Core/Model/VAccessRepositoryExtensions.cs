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

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Types.Models;

/// <summary>
/// The access rights of a user per forum (the view <see cref="VAccess"/>; upstream YAF.NET c66951daf6).
/// </summary>
public static class VAccessRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<VAccess> repository)
    {
        /// <summary>
        /// Gets the access rights of a user per forum, the rows of the view <see cref="VAccess"/> of the user (ordered
        /// by forum). The view is grouped by user and forum over the rights of all users, the databases (SQLite)
        /// computed it for all users and took the rows of the user afterwards: the rights of the user are read from
        /// <see cref="VAccessFull"/> and the groups of the user, each with the index of the user.
        /// </summary>
        /// <param name="userId">
        /// The user.
        /// </param>
        /// <returns>
        /// The access rights, empty if the user is in no group.
        /// </returns>
        public List<VAccess> GetUserAccess(int userId)
        {
            var groupIds = BoardContext.Current.GetRepository<UserGroup>().Get(u => u.UserID == userId).Select(u => u.GroupID)
                .ToList();

            if (groupIds.Count == 0)
            {
                return [];
            }

            var groupFlags = BoardContext.Current.GetRepository<Group>().Get(g => groupIds.Contains(g.ID)).Select(g => g.Flags)
                .ToList();

            return ToAccess(
                userId,
                groupFlags,
                BoardContext.Current.GetRepository<VAccessFull>().Get(x => x.UserID == userId),
                CountModeratorMasks(groupIds));
        }

        /// <summary>
        /// Gets the access rights of a user per forum, see <see cref="GetUserAccess"/>.
        /// </summary>
        /// <param name="userId">
        /// The user.
        /// </param>
        /// <returns>
        /// The access rights, empty if the user is in no group.
        /// </returns>
        public async Task<List<VAccess>> GetUserAccessAsync(int userId)
        {
            var groupIds = (await BoardContext.Current.GetRepository<UserGroup>().GetAsync(u => u.UserID == userId))
                .Select(u => u.GroupID).ToList();

            if (groupIds.Count == 0)
            {
                return [];
            }

            var groupFlags = (await BoardContext.Current.GetRepository<Group>().GetAsync(g => groupIds.Contains(g.ID)))
                .Select(g => g.Flags).ToList();

            return ToAccess(
                userId,
                groupFlags,
                await BoardContext.Current.GetRepository<VAccessFull>().GetAsync(x => x.UserID == userId),
                CountModeratorMasks(groupIds));
        }
    }

    /// <summary>
    /// Counts the moderator access masks of the forum access of the groups (the column IsModerator of the view).
    /// </summary>
    /// <param name="groupIds">The groups of the user.</param>
    /// <returns>The number of the access rows of the groups with a moderator access mask.</returns>
    private static int CountModeratorMasks(List<int> groupIds)
    {
        var maskIds = BoardContext.Current.GetRepository<ForumAccess>().Get(f => groupIds.Contains(f.GroupID))
            .Select(f => f.AccessMaskID).ToList();

        if (maskIds.Count == 0)
        {
            return 0;
        }

        var distinctMaskIds = maskIds.Distinct().ToList();

        var moderatorMasks = BoardContext.Current.GetRepository<AccessMask>()
            .Get(m => distinctMaskIds.Contains(m.ID) && (m.Flags & 64) != 0).Select(m => m.ID).ToHashSet();

        return maskIds.Count(moderatorMasks.Contains);
    }

    /// <summary>
    /// Groups the rights of the user by forum, like the view.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <param name="groupFlags">The flags of the groups of the user.</param>
    /// <param name="rows">The rights of the user (of the user and of the groups).</param>
    /// <param name="moderator">The number of moderator access masks of the groups.</param>
    /// <returns>The access rights per forum.</returns>
    private static List<VAccess> ToAccess(int userId, List<int> groupFlags, IEnumerable<VAccessFull> rows, int moderator)
    {
        var isAdmin = groupFlags.Max(f => f & 1);
        var isForumModerator = groupFlags.Max(f => f & 8);

        return
        [
            .. rows.GroupBy(r => r.ForumID ?? 0).OrderBy(g => g.Key).Select(
                g => new VAccess
                         {
                             UserID = userId,
                             ForumID = g.Key,
                             IsAdmin = isAdmin,
                             IsForumModerator = isForumModerator,
                             IsModerator = moderator,
                             ReadAccess = g.Max(r => r.ReadAccess),
                             PostAccess = g.Max(r => r.PostAccess),
                             ReplyAccess = g.Max(r => r.ReplyAccess),
                             PriorityAccess = g.Max(r => r.PriorityAccess),
                             PollAccess = g.Max(r => r.PollAccess),
                             VoteAccess = g.Max(r => r.VoteAccess),
                             ModeratorAccess = g.Max(r => r.ModeratorAccess),
                             EditAccess = g.Max(r => r.EditAccess),
                             DeleteAccess = g.Max(r => r.DeleteAccess)
                         })
        ];
    }
}
