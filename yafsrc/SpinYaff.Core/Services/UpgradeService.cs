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

namespace SpinYaff.Core.Services;

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Web;

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

using SpinYaff.Core.BBCode;
using SpinYaff.Core.Data;
using SpinYaff.Core.Identity;
using SpinYaff.Core.Model;
using SpinYaff.Core.Services.Import;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
///     The upgrade service.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="UpgradeService"/> class.
/// </remarks>
/// <param name="serviceLocator">
/// The service locator.
/// </param>
/// <param name="raiseEvent">
/// The raise Event.
/// </param>
internal class UpgradeService(IServiceLocator serviceLocator, IRaiseEvent raiseEvent) : IHaveServiceLocator
{
    /// <summary>
    ///     The BBCode extensions import xml file.
    /// </summary>
    private const string BbcodeImport = "BBCodeExtensions.xml";

    /// <summary>
    ///     The Spam Words list import xml file.
    /// </summary>
    private const string SpamWordsImport = "SpamWords.xml";

    /// <summary>
    ///     Gets or sets the raise event.
    /// </summary>
    public IRaiseEvent RaiseEvent { get; set; } = raiseEvent;

    /// <summary>
    ///     Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; } = serviceLocator;

    /// <summary>
    /// Gets the schema store of the selected data engine (50-04).
    /// </summary>
    private IDatabaseSchemaStore SchemaStore => this.Get<IDatabaseSchemaStore>();

    /// <summary>
    /// Initialize Or Upgrade the Database
    /// </summary>
    /// <returns>
    /// The <see cref="bool"/>.
    /// </returns>
    public async Task<bool> UpgradeAsync()
    {
        // the errors of the upgrade steps, logged when the database is upgraded (the event log and the board
        // settings of an old database can not be read or written before)
        var errors = new List<Exception>();

        // the legacy steps run on OrmLite, whatever the engine (50-04): until they are done the schema is the one of
        // the old version (missing tables, columns of other types), which only OrmLite reads and writes. They bring
        // the database to the schema of the EF baseline.
        using (DataEngineScope.Use(DataEngines.OrmLite))
        {
            await this.Get<ILegacyUpgrade>().UpgradeAsync(errors);
        }

        // EF: the baseline of a database without the EF history, then the EF migrations after it (50-04); nothing on
        // OrmLite
        this.SchemaStore.CompleteUpgrade();

        // a setting of each board: the boards without a search index get a new one (the search index task creates it)
        await this.ForceMissingSearchIndexesAsync();

        // before the default BBCodes are compared with BBCodeExtensions.xml, which has the new names
        await this.RenameLegacyBBCodeModulesAsync();

        await this.AddOrUpdateExtensionsAsync();

        this.Get<IDataCache>().Remove(Constants.Cache.Version);

        this.GetRepository<Registry>().Save("version", this.Get<BoardInfo>().AppVersion.ToString());

        // the migrations read the board settings, the cached settings are the ones from before the upgrade
        this.Get<CurrentBoardSettings>().Reset();

        this.Get<ILogger<UpgradeService>>().Info($"SpinYaff Upgraded to Version {this.Get<BoardInfo>().AppVersionName}");

        errors.ForEach(error => this.Get<ILogger<UpgradeService>>().Log(null, this, error));

        return true;
    }

    /// <summary>
    /// Forces a new search index for the boards that have none yet (the search index task creates it). It is a
    /// setting of the board: older versions saved it without a board, where it was never read.
    /// </summary>
    /// <returns>A Task representing the asynchronous operation.</returns>
    private async Task ForceMissingSearchIndexesAsync()
    {
        var registry = this.GetRepository<Registry>();

        await registry.DeleteAsync(r => r.Name.ToLower() == "forceupdatesearchindex" && r.BoardID == null);

        var boardIds = await this.GetRepository<Board>().GetAllBoardIdsAsync();

        boardIds.Where(
            boardId => !registry.List(boardId).Exists(
                r => r.Name.Equals("lastsearchindexupdated", StringComparison.OrdinalIgnoreCase)
                     && r.Value.IsSet())).ForEach(
            boardId => registry.Save("forceupdatesearchindex", "1", boardId));
    }

    /// <summary>
    /// Renames the module classes of the custom BBCodes from the names before the SpinYaff rename
    /// (<c>YAF.Web.BBCodes.*, YAF.Web</c>) to the new names (<c>SpinYaff.Web.BBCodes.*, SpinYaff.Web</c>). A BBCode
    /// that is still the installed default keeps that state: the hash of the installed version is saved again, so
    /// that later upgrades still update it.
    /// </summary>
    private async Task RenameLegacyBBCodeModulesAsync()
    {
        var bbCodes = this.GetRepository<BBCode>();
        var registry = this.GetRepository<Registry>();

        foreach (var boardId in await this.GetRepository<Board>().GetAllBoardIdsAsync())
        {
            foreach (var code in await bbCodes.GetByBoardIdAsync(boardId))
            {
                var moduleClass = LegacyBBCodeModuleNames.Map(code.ModuleClass);

                if (moduleClass == code.ModuleClass)
                {
                    continue;
                }

                var hashName = DataImporter.DefaultHashName(code.Name);
                var installedHash = (await registry.GetSingleAsync(r => r.Name == hashName && r.BoardID == boardId))?.Value;
                var isInstalledDefault = installedHash == DataImporter.DefinitionHash(code);

                code.ModuleClass = moduleClass;

                await bbCodes.UpdateAsync(code);

                if (isInstalledDefault)
                {
                    registry.Save(hashName, DataImporter.DefinitionHash(code), boardId);
                }
            }
        }

        this.Get<IDataCache>().Remove(Constants.Cache.CustomBBCode);
        this.Get<IObjectStore>().Remove(Constants.Cache.CustomBBCodeRegExDictionary);
    }

    /// <summary>
    ///    Add or Update BBCode Extensions and Spam Words
    /// </summary>
    private async Task AddOrUpdateExtensionsAsync()
    {
        // get all boards...
        var boardIds = await this.GetRepository<Board>().GetAllBoardIdsAsync();

        // Upgrade all Boards
        foreach (var boardId in boardIds)
        {
            this.Get<IRaiseEvent>().Raise(new ImportStaticDataEvent(boardId));

            // load default bbcode if available...
            await using (var stream = this.OpenResource(BbcodeImport))
            {
                if (stream != null)
                {
                    await this.Get<IDataImporter>().BBCodeExtensionImportAsync(boardId, stream, true);
                }
            }

            // load default spam word if available...
            await using (var stream = this.OpenResource(SpamWordsImport))
            {
                if (stream != null)
                {
                    this.Get<IDataImporter>().SpamWordsImport(boardId, stream);
                }
            }
        }
    }

    /// <summary>
    /// Opens a file of the resources folder.
    /// </summary>
    /// <param name="file">The file name.</param>
    /// <returns>The stream, or null if the file does not exist.</returns>
    private FileStream OpenResource(string file)
    {
        var fullFile = Path.Combine(this.Get<BoardInfo>().WebRootPath, this.Get<BoardFolders>().Resources, file);

        return File.Exists(fullFile) ? File.OpenRead(fullFile) : null;
    }
}
