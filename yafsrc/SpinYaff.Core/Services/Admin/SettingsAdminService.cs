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

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Core.Services;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The settings of a board (moved from the Settings page).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class SettingsAdminService : ISettingsAdminService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsAdminService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public SettingsAdminService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public Task<Board> GetBoardAsync(IForumActor admin)
    {
        return this.GetRepository<Board>().GetByIdAsync(admin.BoardId);
    }

    /// <inheritdoc />
    public Task<List<AccessMask>> GetAccessMasksAsync(IForumActor admin)
    {
        return this.GetRepository<AccessMask>().GetByBoardIdAsync(admin.BoardId);
    }

    /// <inheritdoc />
    public int GetDefaultForumAccessMaskId(IForumActor admin, int defaultMaskId)
    {
        return this.GetRepository<AccessMask>().GetDefaultForumAccessMaskId(defaultMaskId, admin.BoardId);
    }

    /// <inheritdoc />
    public ServiceResult Save(IForumActor admin, SaveBoardSettingsCommand command)
    {
        // the board needs a name (an empty name stopped the save with an error)
        if (command.Name.IsNotSet())
        {
            return ServiceResult.Fail(new ServiceError("ADMIN_EDITBOARD", "MSG_NAME_BOARD", []), MessageTypes.danger);
        }

        // at least one hour between the digests (else the digest is sent on each run of the task)
        if (command.DigestSendEveryXHours < 1)
        {
            return ServiceResult.Fail(
                new ServiceError("ADMIN_BOARDSETTINGS", "MSG_DIGEST_HOURS", []),
                MessageTypes.danger);
        }

        var languageFile = "english.json";

        var cultures = StaticDataHelper.Cultures().Where(c => c.CultureTag.Equals(command.Culture)).ToList();

        if (cultures.Count != 0)
        {
            languageFile = cultures.FirstOrDefault()!.CultureFile;
        }

        this.GetRepository<Board>().Save(
            admin.BoardId,
            command.Name.Trim(),
            command.Description,
            languageFile,
            command.Culture);

        var boardSettings = this.Get<BoardSettingsService>().LoadBoardSettings(admin.BoardId, null);

        boardSettings.Language = languageFile;
        boardSettings.Culture = command.Culture;
        boardSettings.DigestSendEveryXHours = command.DigestSendEveryXHours;

        command.Apply?.Invoke(boardSettings);

        // save the settings to the database
        this.Get<BoardSettingsService>().SaveRegistry(boardSettings, nameof(ForumPages.Admin_Settings));

        return ServiceResult.Ok();
    }
}
