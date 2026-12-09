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

namespace SpinYaff.Data.EF.Stores;

using System.Collections.Generic;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The EF implementation of <see cref="IBBCodeStore"/> (50-07).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfBBCodeStore(IRepository<BBCode> repository, IYafDbContextFactory factory) : IBBCodeStore
{
    /// <inheritdoc />
    public async Task SaveAsync(int? codeId, string name, string description, string onClickJs, string displayJs, string editJs, string displayCss, string searchRegEx, string replaceRegEx, string variables, bool? useModule, bool? useToolbar, string moduleClass, int execOrder, int? boardId = null)
    {
        // an id of another board is not changed
        var saveBoardId = boardId ?? repository.BoardID;

        if (codeId is > 0 && !await repository.ExistsAsync(x => x.ID == codeId && x.BoardID == saveBoardId))
        {
            return;
        }

        await repository.UpsertAsync(
            new BBCode
            {
                BoardID = saveBoardId,
                ID = codeId ?? 0,
                Name = name,
                Description = description,
                OnClickJS = onClickJs,
                DisplayJS = displayJs,
                EditJS = editJs,
                DisplayCSS = displayCss,
                SearchRegex = searchRegEx,
                ReplaceRegex = replaceRegEx,
                Variables = variables,
                UseModule = useModule,
                UseToolbar = useToolbar,
                ModuleClass = moduleClass,
                ExecOrder = execOrder
            });
    }

    /// <inheritdoc />
    public List<BBCode> ListPaged(int boardId, int? pageIndex = 0, int? pageSize = 10000000)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. context.Set<BBCode>().Where(x => x.BoardID == boardId).OrderBy(item => item.Name)
                .OrmLitePage(pageIndex, pageSize)
        ];
    }
}
