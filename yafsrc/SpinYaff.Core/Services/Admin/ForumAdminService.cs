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
using System.Threading.Tasks;

using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Core.Tasks;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The forums of the board (moved from the Forums, EditForum and DeleteForum pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class ForumAdminService : IForumAdminService, IHaveServiceLocator
{
    /// <summary>
    /// The texts of the forum editor.
    /// </summary>
    private const string EditForumPage = "ADMIN_EDITFORUM";

    /// <summary>
    /// Initializes a new instance of the <see cref="ForumAdminService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public ForumAdminService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public List<Tuple<Category, Forum>> ListAll(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<Forum>().ListAll(admin.BoardId);
    }

    /// <inheritdoc />
    public bool IsBoardForum(IForumActor admin, int forumId)
    {
        return this.Get(admin, forumId) != null;
    }

    /// <inheritdoc />
    public Forum Get(IForumActor admin, int forumId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var forum = this.GetRepository<Forum>().GetById(forumId);

        return forum != null && this.GetRepository<Category>().Exists(
                   c => c.ID == forum.CategoryID && c.BoardID == admin.BoardId)
                   ? forum
                   : null;
    }

    /// <inheritdoc />
    public int GetSubForumCount(IForumActor admin, int forumId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return (int)this.GetRepository<Forum>().Count(f => f.ParentID == forumId);
    }

    /// <inheritdoc />
    public int GetNextSortOrder(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // the highest sort order of the board + 1, as before: 1 when the list fails (e.g. a category without forums)
        try
        {
            return this.ListAll(admin).MaxBy(a => a.Item2.SortOrder).Item2.SortOrder + 1;
        }
        catch
        {
            return 1;
        }
    }

    /// <inheritdoc />
    public List<ForumSorted> GetParentForums(IForumActor admin, int categoryId, int? forumId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // all forums of the category except the forum and its sub forums (a forum of the third level keeps its parent)
        return this.GetRepository<Forum>().ListParentForums(categoryId, forumId);
    }

    /// <inheritdoc />
    public List<GroupAccessMask> GetAccess(IForumActor admin, int? forumId, List<GroupAccessMask> posted)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var groups = this.GetRepository<Group>().GetByBoardId(admin.BoardId);

        if (!posted.NullOrEmpty())
        {
            // the posted access masks, the group names are not posted
            posted.ForEach(a => a.GroupName = groups.FirstOrDefault(g => g.ID == a.GroupID)?.Name);

            return posted;
        }

        if (forumId.HasValue)
        {
            return [.. this.GetRepository<ForumAccess>().GetForumAccessList(forumId.Value).Select(
                i => new GroupAccessMask { GroupID = i.Item2.ID, GroupName = i.Item2.Name, AccessMaskID = i.Item1.AccessMaskID })];
        }

        // a mask of this board (the default of the setting belongs to the first board)
        var defaultMask = this.GetRepository<AccessMask>()
            .GetDefaultForumAccessMaskId(this.Get<BoardSettings>().ForumDefaultAccessMask);

        return [.. groups.Select(i => new GroupAccessMask { GroupID = i.ID, GroupName = i.Name, AccessMaskID = defaultMask })];
    }

    /// <inheritdoc />
    public async Task<ServiceResult<int>> SaveAsync(IForumActor admin, SaveForumCommand command)
    {
        ArgumentNullException.ThrowIfNull(admin);
        ArgumentNullException.ThrowIfNull(command);

        if (command.CategoryId == 0)
        {
            return Invalid("MSG_CATEGORY");
        }

        // the browser accepts spaces for a required field
        if (command.Name.IsNotSet())
        {
            return Invalid("MSG_NAME_FORUM");
        }

        var forumId = command.Id;
        var parentId = command.ParentId is > 0 ? command.ParentId : null;

        // The picked forum cannot be a child forum as it's a parent
        // If we update a forum ForumID > 0
        if (forumId.HasValue && parentId.HasValue && !command.Copy)
        {
            // check if parent and forum is the same
            if (parentId.Value == forumId.Value)
            {
                return Invalid("MSG_PARENT_SELF");
            }

            // the parent can't be one of the sub forums (a forum with sub forums can still have a parent)
            if (this.GetRepository<Forum>().IsOwnSubForum(forumId.Value, parentId.Value))
            {
                return Invalid("MSG_CHILD_PARENT");
            }
        }

        var forumName = command.Name.Trim();

        // the name must be unique in the category (also when a forum is renamed or copied)
        var nameExists = await this.GetRepository<Forum>().ExistsAsync(
            f => f.CategoryID == command.CategoryId && f.Name == forumName && f.ID != (forumId ?? 0));

        // other forums of the board with the same name (if not allowed)
        if (!nameExists && !forumId.HasValue && !command.Copy && !this.Get<BoardSettings>().AllowForumsWithSameName)
        {
            nameExists = this.ListAll(admin).Exists(f => f.Item2 != null && f.Item2.Name == forumName);
        }

        if (nameExists)
        {
            return Invalid("MSG_FORUMNAME_EXISTS");
        }

        var newForumId = this.GetRepository<Forum>().Save(
            forumId,
            command.CategoryId,
            parentId,
            forumName,
            command.Description.Trim(),
            command.SortOrder,
            command.Locked,
            command.Hidden,
            command.IsTest,
            command.Moderated,
            command.ModeratedPostCount,
            command.ModerateNewTopicOnly,
            command.RemoteUrl,
            command.ThemeUrl.IsSet() ? command.ThemeUrl : string.Empty,
            command.ImageUrl,
            command.Styles);

        // the auto-lock of the topics (0 or none: never, at most 10 years)
        int? autoLockDays = command.AutoLockDays > 0 ? Math.Min(command.AutoLockDays.Value, 3650) : null;
        int? autoLockSolvedDays = command.AutoLockSolvedDays > 0 ? Math.Min(command.AutoLockSolvedDays.Value, 3650) : null;

        // the versions of the product of the forum (upstream YAF.NET bd7208e134)
        var versions = ProductVersions.Normalize(command.Versions);

        await this.GetRepository<Forum>().UpdateOnlyAsync(
            () => new Forum { AutoLockDays = autoLockDays, AutoLockSolvedDays = autoLockSolvedDays, Versions = versions },
            f => f.ID == newForumId);

        // Access
        foreach (var item in command.Access ?? [])
        {
            if (forumId.HasValue)
            {
                await this.GetRepository<ForumAccess>().SaveAsync(newForumId, item.GroupID, item.AccessMaskID);
            }
            else
            {
                this.GetRepository<ForumAccess>().Create(newForumId, item.GroupID, item.AccessMaskID);
            }
        }

        return ServiceResult.Ok(newForumId);
    }

    /// <inheritdoc />
    public async Task<bool> SaveOrderAsync(IForumActor admin, IReadOnlyList<int> forumIds)
    {
        ArgumentNullException.ThrowIfNull(admin);

        if (forumIds is null || forumIds.Count == 0 || forumIds.Count != forumIds.Distinct().Count())
        {
            return false;
        }

        var forums = this.ListAll(admin).Select(x => x.Item2).Where(IsForum).ToList();
        var sorted = forumIds.Select(id => forums.Find(f => f.ID == id)).ToList();

        // only forums of the board and of one level (the same category and the same parent),
        // a forum is moved to another category or parent on its edit page
        if (sorted.Exists(f => f is null)
            || sorted.Exists(f => f.CategoryID != sorted[0].CategoryID || f.ParentID != sorted[0].ParentID))
        {
            return false;
        }

        for (var i = 0; i < sorted.Count; i++)
        {
            var forumId = sorted[i].ID;
            var sortOrder = i;

            await this.GetRepository<Forum>().UpdateOnlyAsync(() => new Forum { SortOrder = sortOrder }, f => f.ID == forumId);
        }

        return true;
    }

    /// <inheritdoc />
    public void SortAll(IForumActor admin, bool ascending)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var categories = this.ListAll(admin).Select(x => x.Item2).Where(IsForum).GroupBy(f => f.CategoryID)
            .Select(g => g.ToList()).ToList();

        foreach (var forums in categories)
        {
            if (ascending)
            {
                this.GetRepository<Forum>().ReOrderAllAscending(forums);
            }
            else
            {
                this.GetRepository<Forum>().ReOrderAllDescending(forums);
            }
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<string>> DeleteAsync(
        IForumActor admin,
        int forumId,
        bool moveTopics,
        int newForumId,
        string confirmName)
    {
        var forum = this.Get(admin, forumId);

        if (forum is null)
        {
            return ServiceResult<string>.From(ServiceResult.NotFound());
        }

        moveTopics = moveTopics && newForumId != forumId;

        // the topics are only moved to a forum of the board (without a selected forum they were moved to the
        // forum 0 and lost)
        if (moveTopics && !this.IsBoardForum(admin, newForumId))
        {
            return ServiceResult<string>.From(ServiceResult.Fail("ADMIN_DELETEFORUM", "NEW_FORUM_HELP"));
        }

        // the topics are deleted only when the name of the forum is typed in (the same check as on the page)
        if (!moveTopics && !string.Equals(confirmName?.Trim(), forum.Name.Trim(), StringComparison.Ordinal))
        {
            return ServiceResult<string>.From(
                ServiceResult.Fail(new ServiceError("ADMIN_DELETEFORUM", "NAME_MISMATCH", []), MessageTypes.danger));
        }

        string errorMessage;

        // schedule...
        if (moveTopics)
        {
            ForumDeleteTask.Start(admin.BoardId, forumId, newForumId, out errorMessage);
        }
        else
        {
            ForumDeleteTask.Start(admin.BoardId, forumId, out errorMessage);
        }

        if (errorMessage.IsSet())
        {
            return ServiceResult<string>.From(ServiceResult.FailText(errorMessage, MessageTypes.danger));
        }

        while (this.Get<ITaskModuleManager>().IsTaskRunning(nameof(ForumDeleteTask)))
        {
            await Task.Delay(4000);
        }

        return ServiceResult.Ok(forum.Name);
    }

    /// <summary>
    /// A row of the list that is a forum (a category without forums has none).
    /// </summary>
    /// <param name="forum">The forum.</param>
    /// <returns>True for a forum.</returns>
    private static bool IsForum(Forum forum) => forum is not null && forum.ID > 0;

    /// <summary>
    /// A failed save with a text of the forum editor.
    /// </summary>
    /// <param name="tag">The text.</param>
    /// <returns>The failure.</returns>
    private static ServiceResult<int> Invalid(string tag)
    {
        return ServiceResult<int>.From(ServiceResult.Fail(EditForumPage, tag));
    }
}
