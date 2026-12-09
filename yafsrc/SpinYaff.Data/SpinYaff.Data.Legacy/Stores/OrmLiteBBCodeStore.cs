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

namespace SpinYaff.Data.Legacy.Stores;

using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The OrmLite implementation of <see cref="IBBCodeStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteBBCodeStore : IBBCodeStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<BBCode> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteBBCodeStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteBBCodeStore(IRepository<BBCode> repository)
    {
        this.repository = repository;
    }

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
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<BBCode>();

        expression.Where(x => x.BoardID == boardId).OrderBy(item => item.Name)
            .Page(pageIndex + 1, pageSize);

        return repository.DbAccess.Execute(db => db.Connection.Select(expression));
    }
}
