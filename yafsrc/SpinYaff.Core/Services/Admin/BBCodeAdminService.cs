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
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;

using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The bb code extensions of the board (moved from the BBCodes and EditBBCode pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class BBCodeAdminService : IBBCodeAdminService, IHaveServiceLocator
{
    /// <summary>
    /// The page of the texts of the list.
    /// </summary>
    private const string ListPage = "ADMIN_BBCODE";

    /// <summary>
    /// Initializes a new instance of the <see cref="BBCodeAdminService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public BBCodeAdminService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public List<BBCode> ListPaged(IForumActor admin, int pageIndex, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<BBCode>().ListPaged(admin.BoardId, pageIndex, pageSize);
    }

    /// <inheritdoc />
    public List<string> GetDefaultNames()
    {
        return this.Get<IDataImporter>().DefaultBBCodeExtensionNames();
    }

    /// <inheritdoc />
    public bool IsBoardBBCode(IForumActor admin, int bbCodeId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<BBCode>().Exists(x => x.ID == bbCodeId && x.BoardID == admin.BoardId);
    }

    /// <inheritdoc />
    public BBCode Get(IForumActor admin, int bbCodeId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var code = this.GetRepository<BBCode>().GetById(bbCodeId);

        return code?.BoardID == admin.BoardId ? code : null;
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SaveAsync(IForumActor admin, SaveBBCodeCommand command)
    {
        ArgumentNullException.ThrowIfNull(admin);
        ArgumentNullException.ThrowIfNull(command);

        // the name is required (an empty name stopped the save with an error)
        if (command.Name.IsNotSet())
        {
            return ServiceResult.Fail("ADMIN_BBCODE_EDIT", "MSG_NAME");
        }

        // an invalid search expression would break the rendering of the posts
        if (command.SearchRegEx.IsSet() && !ValidationHelper.IsValidRegex(command.SearchRegEx))
        {
            return ServiceResult.Fail("ADMIN_REPLACEWORDS_EDIT", "MSG_REGEX_BAD");
        }

        var name = command.Name.Trim();

        // an extension the forum needs keeps its name (a new name would remove it, like a delete)
        if (command.Id.HasValue)
        {
            var code = await this.GetRepository<BBCode>().GetSingleAsync(
                           x => x.ID == command.Id.Value && x.BoardID == admin.BoardId);

            if (code != null && BBCodeHelper.IsRequiredExtension(code.Name))
            {
                name = code.Name;
            }
        }

        // the repository doesn't change a bb code of another board
        await this.GetRepository<BBCode>().SaveAsync(
            command.Id,
            name,
            command.Description,
            command.OnClickJs,
            command.DisplayJs,
            command.EditJs,
            command.DisplayCss,
            command.SearchRegEx,
            command.ReplaceRegEx,
            command.Variables,
            command.UseModule,
            command.UseToolbar,
            command.ModuleClass,
            command.ExecOrder,
            admin.BoardId);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> DeleteAsync(IForumActor admin, int bbCodeId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var code = await this.GetRepository<BBCode>().GetSingleAsync(x => x.ID == bbCodeId && x.BoardID == admin.BoardId);

        // the forum needs the attachments, the member links and the album images (posts would show the bb code)
        if (code != null && BBCodeHelper.IsRequiredExtension(code.Name))
        {
            return ServiceResult.Fail(ListPage, "MSG_REQUIRED", code.Name);
        }

        await this.GetRepository<BBCode>().DeleteAsync(x => x.ID == bbCodeId && x.BoardID == admin.BoardId);

        return ServiceResult.Ok();
    }

    /// <inheritdoc />
    public async Task<ServiceResult<string>> RestoreAsync(IForumActor admin, int bbCodeId)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var code = await this.GetRepository<BBCode>().GetSingleAsync(x => x.ID == bbCodeId && x.BoardID == admin.BoardId);

        var restored = code != null
                       && await this.Get<IDataImporter>().BBCodeExtensionRestoreAsync(admin.BoardId, code.Name);

        return restored
                   ? ServiceResult.Ok(code.Name)
                   : ServiceResult<string>.From(ServiceResult.Fail(ListPage, "MSG_NO_DEFAULT"));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<byte[]>> ExportAsync(IForumActor admin, IReadOnlyCollection<int> bbCodeIds)
    {
        ArgumentNullException.ThrowIfNull(admin);

        if (bbCodeIds is null || bbCodeIds.Count == 0)
        {
            return ServiceResult<byte[]>.From(ServiceResult.Fail(ListPage, "MSG_NOTHING_SELECTED"));
        }

        var list = await this.GetRepository<BBCode>().GetByBoardIdAsync(admin.BoardId);

        // only bb codes of the board (unknown ids are skipped)
        var selectedList = list.Where(e => bbCodeIds.Contains(e.ID)).ToList();

        var element = new XElement(
            "YafBBCodeList",
            from bbCode in selectedList
            select new XElement(
                "YafBBCode",
                new XElement("Name", bbCode.Name),
                new XElement("Description", bbCode.Description),
                new XElement("OnClickJS", bbCode.OnClickJS),
                new XElement("DisplayJS", bbCode.DisplayJS),
                new XElement("EditJS", bbCode.EditJS),
                new XElement("DisplayCSS", bbCode.DisplayCSS),
                new XElement("SearchRegex", bbCode.SearchRegex),
                new XElement("ReplaceRegex", bbCode.ReplaceRegex),
                new XElement("Variables", bbCode.Variables),
                new XElement("UseModule", bbCode.UseModule),
                new XElement("UseToolbar", bbCode.UseToolbar),
                new XElement("ModuleClass", bbCode.ModuleClass),
                new XElement("ExecOrder", bbCode.ExecOrder)));

        var writer = new System.Xml.Serialization.XmlSerializer(element.GetType());

        using var stream = new MemoryStream();

        writer.Serialize(stream, element);

        return ServiceResult.Ok(stream.ToArray());
    }

    /// <inheritdoc />
    public async Task<int> CountAsync(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var boardId = admin.BoardId;

        return (await this.GetRepository<BBCode>().CountAsync(x => x.BoardID == boardId)).ToType<int>();
    }
}
