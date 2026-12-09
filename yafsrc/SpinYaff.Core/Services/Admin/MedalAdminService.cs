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

using SpinYaff.Configuration;
using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces.Events;
using SpinYaff.Types.Modals;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The medals of the board (moved from the Medals and EditMedal pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class MedalAdminService : IMedalAdminService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MedalAdminService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public MedalAdminService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public MedalList List(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // the medals of the board (by category, then by name)
        var medals = this.GetRepository<Medal>().Get(m => m.BoardID == admin.BoardId)
            .OrderBy(m => m.Category.IsSet() ? 0 : 1).ThenBy(m => m.Category).ThenBy(m => m.Name).ToList();

        var userCounts = new Dictionary<int, int>();
        var groupCounts = new Dictionary<int, int>();

        foreach (var medalId in medals.Select(medal => medal.ID))
        {
            userCounts[medalId] = (int)this.GetRepository<UserMedal>().Count(m => m.MedalID == medalId);
            groupCounts[medalId] = (int)this.GetRepository<GroupMedal>().Count(m => m.MedalID == medalId);
        }

        return new MedalList(medals, userCounts, groupCounts);
    }

    /// <inheritdoc />
    public bool IsBoardMedal(IForumActor admin, int medalId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<Medal>().Exists(m => m.ID == medalId && m.BoardID == admin.BoardId);
    }

    /// <inheritdoc />
    public Medal Get(IForumActor admin, int medalId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<Medal>().GetSingle(m => m.ID == medalId && m.BoardID == admin.BoardId);
    }

    /// <inheritdoc />
    public List<string> GetCategories(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return
        [
            .. this.GetRepository<Medal>().Get(m => m.BoardID == admin.BoardId)
                .Select(m => m.Category).Where(c => c.IsSet()).Distinct().Order()
        ];
    }

    /// <inheritdoc />
    public List<Group> GetGroups(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return [.. this.GetRepository<Group>().List(boardId: admin.BoardId)];
    }

    /// <inheritdoc />
    public List<Tuple<Medal, UserMedal, User>> GetUserAwards(IForumActor admin, int medalId)
    {
        return this.IsBoardMedal(admin, medalId) ? this.GetRepository<UserMedal>().List(null, medalId) : [];
    }

    /// <inheritdoc />
    public List<Tuple<Medal, GroupMedal, Group>> GetGroupAwards(IForumActor admin, int medalId)
    {
        return this.IsBoardMedal(admin, medalId) ? this.GetRepository<GroupMedal>().List(null, medalId) : [];
    }

    /// <inheritdoc />
    public Tuple<Medal, UserMedal, User> GetUserAward(IForumActor admin, int userId, int medalId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var row = this.GetRepository<UserMedal>().List(userId, medalId).FirstOrDefault();

        // only awards of medals of this board
        return row?.Item1.BoardID == admin.BoardId ? row : null;
    }

    /// <inheritdoc />
    public Tuple<Medal, GroupMedal, Group> GetGroupAward(IForumActor admin, int groupId, int medalId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var row = this.GetRepository<GroupMedal>().List(groupId, medalId).FirstOrDefault();

        // only awards of medals of this board
        return row?.Item1.BoardID == admin.BoardId ? row : null;
    }

    /// <inheritdoc />
    public ServiceResult Save(IForumActor admin, SaveMedalCommand command)
    {
        ArgumentNullException.ThrowIfNull(admin);
        ArgumentNullException.ThrowIfNull(command);

        // the name is saved without the spaces around it, a name of spaces is no name
        var name = command.Name?.Trim();

        if (name.IsNotSet())
        {
            return ServiceResult.Fail("ADMIN_EDITMEDAL", "MSG_NAME");
        }

        // only the images of the medals folder (the value is sent by the client, it is shown in the pages)
        if (command.Image.IsNotSet() || command.Images?.Contains(command.Image) != true)
        {
            return ServiceResult.Fail("ADMIN_EDITMEDAL", "MSG_IMAGE");
        }

        // an existing medal of another board is not changed
        if (command.Id > 0 && !this.IsBoardMedal(admin, command.Id))
        {
            return ServiceResult.AccessDenied();
        }

        var flags = new MedalFlags(0) { ShowMessage = command.ShowMessage, AllowHiding = command.AllowHiding };

        this.GetRepository<Medal>().Save(
            command.Id,
            name,
            command.Description,
            command.Message,
            command.Category,
            command.Image,
            flags.BitValue,
            admin.BoardId);

        // the medals of the users are cached (name, image and message)
        this.Get<IRaiseEvent>().Raise(new ClearMedalsCacheEvent());

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public bool Delete(IForumActor admin, int medalId)
    {
        // only medals of the board
        if (!this.IsBoardMedal(admin, medalId))
        {
            return false;
        }

        this.GetRepository<UserMedal>().Delete(m => m.MedalID == medalId);
        this.GetRepository<GroupMedal>().Delete(m => m.MedalID == medalId);

        this.GetRepository<Medal>().Delete(m => m.ID == medalId);

        // the medals of the users are cached
        this.Get<IRaiseEvent>().Raise(new ClearMedalsCacheEvent());

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> RemoveUserAsync(IForumActor admin, int medalId, int userId)
    {
        // only awards of a medal of this board (the medal id is sent by the client)
        if (!this.IsBoardMedal(admin, medalId))
        {
            return false;
        }

        await this.GetRepository<UserMedal>().DeleteAsync(medal => medal.UserID == userId && medal.MedalID == medalId);

        // clear cache...
        this.Get<IDataCache>().Remove(string.Format(Constants.Cache.UserMedals, userId));

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> RemoveGroupAsync(IForumActor admin, int medalId, int groupId)
    {
        // only awards of a medal of this board (the medal id is sent by the client)
        if (!this.IsBoardMedal(admin, medalId))
        {
            return false;
        }

        await this.GetRepository<GroupMedal>().DeleteAsync(medal => medal.GroupID == groupId && medal.MedalID == medalId);

        // remove all user medals...
        this.Get<IRaiseEvent>().Raise(new ClearMedalsCacheEvent());

        return true;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SaveUserAwardAsync(IForumActor admin, UserMedalEditModal model)
    {
        if (model.UserID == 0)
        {
            // no username, nor userID specified
            return ServiceResult.Fail("ADMIN_EDITMEDAL", "MSG_VALID_USER");
        }

        // the ids are sent by the client, medal and user must belong to the board
        if (!this.IsBoardMedal(admin, model.MedalId)
            || !await this.GetRepository<User>().ExistsAsync(u => u.ID == model.UserID && u.BoardID == admin.BoardId))
        {
            return ServiceResult.NotFound();
        }

        // a medal can only be awarded once to a user, awarding it again updates the award
        var alreadyAwarded = await this.GetRepository<UserMedal>()
            .ExistsAsync(m => m.UserID == model.UserID && m.MedalID == model.MedalId);

        if (model.UserName.IsSet() || alreadyAwarded)
        {
            // Add Medal to user
            this.GetRepository<UserMedal>().Save(
                model.UserID,
                model.MedalId,
                model.UserMessage,
                model.UserHide,
                (byte)Math.Clamp(model.UserSortOrder, 0, 255));
        }
        else
        {
            // update user medal
            this.GetRepository<UserMedal>().SaveNew(
                model.UserID,
                model.MedalId,
                model.UserMessage,
                model.UserHide,
                (byte)Math.Clamp(model.UserSortOrder, 0, 255));

            if (this.Get<BoardSettings>().EmailUserOnMedalAward)
            {
                await this.Get<ISendNotification>().ToUserWithNewMedalAsync(model.UserID, model.MedalName);
            }
        }

        // remove user from cache...
        this.Get<IDataCache>().Remove(string.Format(Constants.Cache.UserMedals, model.UserID));

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public ServiceResult SaveGroupAward(IForumActor admin, GroupMedalEditModal model)
    {
        // the ids are sent by the client, medal and group must belong to the board
        if (!this.IsBoardMedal(admin, model.MedalId)
            || !this.GetRepository<Group>().Exists(g => g.ID == model.GroupId && g.BoardID == admin.BoardId))
        {
            return ServiceResult.NotFound();
        }

        // a medal can only be awarded once to a group, awarding it again updates the award
        var alreadyAwarded = this.GetRepository<GroupMedal>()
            .Exists(m => m.GroupID == model.GroupId && m.MedalID == model.MedalId);

        if (model.GroupName.IsSet() || alreadyAwarded)
        {
            this.GetRepository<GroupMedal>().Save(
                model.GroupId,
                model.MedalId,
                model.GroupMessage,
                model.GroupHide,
                (byte)Math.Clamp(model.GroupSortOrder, 0, 255));
        }
        else
        {
            this.GetRepository<GroupMedal>().SaveNew(
                model.GroupId,
                model.MedalId,
                model.GroupMessage,
                model.GroupHide,
                (byte)Math.Clamp(model.GroupSortOrder, 0, 255));
        }

        // the medals of all members of the group are cached
        this.Get<IRaiseEvent>().Raise(new ClearMedalsCacheEvent());

        return ServiceResult.Ok();
    }
}
