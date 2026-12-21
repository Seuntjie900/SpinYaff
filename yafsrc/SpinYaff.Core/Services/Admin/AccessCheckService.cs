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

namespace SpinYaff.Core.Services.Admin;

using System;
using System.Collections.Generic;
using System.Linq;

using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The access check (upstream YAF.NET fb6eb5659d, its AccessExplainer): the access masks of the roles of a member
/// and the own access masks of the member in every forum of the board.
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class AccessCheckService(IServiceLocator serviceLocator) : IAccessCheckService, IHaveServiceLocator
{
    /// <summary>
    /// The deepest sub forum level that is shown.
    /// </summary>
    private const int MaxDepth = 5;

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <inheritdoc />
    public AccessExplanation ForUser(IForumActor admin, int userId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var user = this.GetRepository<User>().GetById(userId);

        if (user is null || user.BoardID != admin.BoardId)
        {
            return null;
        }

        var groupIds = this.GetRepository<UserGroup>().Get(ug => ug.UserID == user.ID).Select(ug => ug.GroupID).ToList();

        var groups = this.GetGroups(admin).Where(g => groupIds.Contains(g.ID)).ToList();

        var userMasks = this.GetRepository<UserForum>().Get(uf => uf.UserID == user.ID);

        return this.Build(admin.BoardId, groups, userMasks, user);
    }

    /// <inheritdoc />
    public AccessExplanation ForGroup(IForumActor admin, int groupId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var group = this.GetRepository<Group>().GetById(groupId);

        return group is null || group.BoardID != admin.BoardId ? null : this.Build(admin.BoardId, [group], [], null);
    }

    /// <inheritdoc />
    public int? FindUser(IForumActor admin, string name)
    {
        ArgumentNullException.ThrowIfNull(admin);

        name = name?.Trim();

        if (name.IsNotSet())
        {
            return null;
        }

        var boardId = admin.BoardId;

        var user = this.GetRepository<User>().GetSingle(x => x.BoardID == boardId && x.Name == name)
                   ?? this.GetRepository<User>().GetSingle(x => x.BoardID == boardId && x.DisplayName == name);

        return user?.ID;
    }

    /// <inheritdoc />
    public List<Group> GetGroups(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var boardId = admin.BoardId;

        return [.. this.GetRepository<Group>().Get(g => g.BoardID == boardId).OrderBy(g => g.SortOrder).ThenBy(g => g.Name)];
    }

    /// <summary>
    /// Builds the explanation of the forums of the board.
    /// </summary>
    /// <param name="boardId">The board.</param>
    /// <param name="groups">The roles.</param>
    /// <param name="userMasks">The own access masks of the member.</param>
    /// <param name="user">The member, or <see langword="null"/> for a role.</param>
    /// <returns>The explanation.</returns>
    private AccessExplanation Build(int boardId, List<Group> groups, List<UserForum> userMasks, User user)
    {
        var masks = this.GetRepository<AccessMask>().Get(m => m.BoardID == boardId).ToDictionary(m => m.ID);

        var groupIds = groups.Select(g => g.ID).ToList();

        var forumAccess = groupIds.Count == 0 ? [] : this.GetRepository<ForumAccess>().Get(fa => groupIds.Contains(fa.GroupID));

        var categories = this.GetRepository<Category>().Get(c => c.BoardID == boardId)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ToList();

        var categoryIds = categories.Select(c => c.ID).ToList();

        var forums = categoryIds.Count == 0 ? [] : this.GetRepository<Forum>().Get(f => categoryIds.Contains(f.CategoryID));

        var result = new AccessExplanation { User = user, Groups = groups };

        foreach (var category in categories)
        {
            AddForums(category, null, 0);
        }

        return result;

        void AddForums(Category category, int? parentId, int depth)
        {
            foreach (var forum in forums.Where(f => f.CategoryID == category.ID && f.ParentID == parentId)
                         .OrderBy(f => f.SortOrder).ThenBy(f => f.Name))
            {
                var explanation = new ForumAccessExplanation { Forum = forum, Category = category, Depth = depth };

                foreach (var access in forumAccess.Where(fa => fa.ForumID == forum.ID))
                {
                    if (masks.TryGetValue(access.AccessMaskID, out var mask))
                    {
                        var group = groups.Find(g => g.ID == access.GroupID);

                        explanation.Sources.Add(new AccessSource(group.ID, group.Name, mask.ID, mask.Name, mask.Flags));
                    }
                }

                foreach (var access in userMasks.Where(uf => uf.ForumID == forum.ID))
                {
                    if (masks.TryGetValue(access.AccessMaskID, out var mask))
                    {
                        explanation.Sources.Add(new AccessSource(null, null, mask.ID, mask.Name, mask.Flags));
                    }
                }

                result.Forums.Add(explanation);

                // the sub forums (the depth is limited)
                if (depth < MaxDepth)
                {
                    AddForums(category, forum.ID, depth + 1);
                }
            }
        }
    }
}
