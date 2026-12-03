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

namespace YAF.Core.Services.Admin;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using ServiceStack.OrmLite;

using YAF.Core.Extensions;
using YAF.Types.Attributes;
using YAF.Types.Constants;
using YAF.Types.Modals;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The custom profile fields of the board (moved from the ProfileDefinitions page).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
public class ProfileDefinitionAdminService : IProfileDefinitionAdminService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ProfileDefinitionAdminService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public ProfileDefinitionAdminService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<(List<ProfileDefinition> Definitions, Dictionary<int, int> UsageCounts)> ListAsync(
        IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var boardId = admin.BoardId;

        var list = await this.GetRepository<ProfileDefinition>().GetByBoardIdAsync(boardId);

        // the number of the users with a value of each definition of the board (one query)
        var usageCounts = await this.GetRepository<ProfileCustom>().DbAccess.ExecuteAsync(
                              db =>
                              {
                                  var expression = OrmLiteConfig.DialectProvider.SqlExpression<ProfileCustom>()
                                      .Join<ProfileDefinition>((c, d) => d.ID == c.ProfileDefinitionID)
                                      .Where<ProfileDefinition>(d => d.BoardID == boardId)
                                      .GroupBy(c => c.ProfileDefinitionID)
                                      .Select(c => new { c.ProfileDefinitionID, Count = Sql.CountDistinct(c.UserID) });

                                  return db.DictionaryAsync<int, int>(expression);
                              });

        return (list, usageCounts);
    }

    /// <inheritdoc />
    public ProfileDefinition Get(IForumActor admin, int id)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<ProfileDefinition>().GetSingle(x => x.ID == id && x.BoardID == admin.BoardId);
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(IForumActor admin, int id)
    {
        ArgumentNullException.ThrowIfNull(admin);

        // only profile definitions of the board
        if (!await this.GetRepository<ProfileDefinition>().ExistsAsync(x => x.ID == id && x.BoardID == admin.BoardId))
        {
            return false;
        }

        await this.GetRepository<ProfileCustom>().DeleteAsync(x => x.ProfileDefinitionID == id);
        await this.GetRepository<ProfileDefinition>().DeleteByIdAsync(id);

        return true;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SaveAsync(IForumActor admin, EditProfileDefinitionModal model)
    {
        var id = model.Id is 0 ? null : model.Id;

        // only definitions of the current board can be changed
        if (id.HasValue && !await this.GetRepository<ProfileDefinition>().ExistsAsync(
                p => p.ID == id.Value && p.BoardID == admin.BoardId))
        {
            return ServiceResult.NotFound();
        }

        if (model.Name.IsNotSet())
        {
            return ServiceResult.Fail("ADMIN_EDIT_PROFILEDEFINITION", "NEED_NAME");
        }

        await this.GetRepository<ProfileDefinition>().UpsertAsync(
            new ProfileDefinition
                {
                    BoardID = admin.BoardId,
                    ID = id ?? 0,
                    Name = model.Name.Trim(),
                    DataType = Enum.TryParse<DataType>(model.DataType, out var type) ? type.ToString() : nameof(DataType.Text),

                    // the form leaves out empty fields, the column is not nullable
                    DefaultValue = model.DefaultValue ?? string.Empty,
                    Length = Math.Max(model.Length, 0),
                    Required = model.Required,
                    ShowInUserInfo = model.ShowInUserInfo,
                    ShowOnRegisterPage = model.ShowOnRegisterPage
                });

        return ServiceResult.Ok();
    }
}
