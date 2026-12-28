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

using Microsoft.Extensions.Logging;

using SpinYaff.Configuration.Pattern;
using SpinYaff.Core.Model;
using SpinYaff.Types.Exceptions;
using SpinYaff.Types.Models;

/// <summary>
/// Class BoardSettingsService.
/// Implements the <see cref="SpinYaff.Types.Interfaces.IHaveServiceLocator" />
/// </summary>
/// <seealso cref="SpinYaff.Types.Interfaces.IHaveServiceLocator" />
public class BoardSettingsService : IHaveServiceLocator
{
    /// <summary>Initializes a new instance of the <see cref="T:SpinYaff.Core.Services.BoardSettingsService" /> class.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="serviceLocator">The service locator.</param>
    public BoardSettingsService(ILogger<BoardSettingsService> logger, IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
        this.Logger = logger;
    }

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Gets or sets Logger.
    /// </summary>
    public ILogger Logger { get; set; }

    /// <summary>Loads the board settings.</summary>
    /// <param name="boardId">The board identifier.</param>
    /// <param name="board">The board.</param>
    /// <returns>BoardSettings.</returns>
    /// <exception cref="SpinYaff.Types.Exceptions.EmptyBoardSettingException">No data for board ID: {boardId}</exception>
    public BoardSettings LoadBoardSettings(int boardId, Board board)
    {
        if (board == null)
        {
            board = this.GetRepository<Board>().GetById(boardId);

            if (board == null)
            {
                throw new EmptyBoardSettingException($"No data for board ID: {boardId}");
            }
        }

        var registry = new RegistryDictionaryOverride();
        var registryBoard = new RegistryDictionary();

        // get all the registry values for the forum
        var registryList = this.GetRepository<Registry>().List();

        // get all the registry settings into our hash table
        registryList.ForEach(
            row =>
                {
                    if (!registry.ContainsKey(row.Name.ToLower()))
                    {
                        registry.Add(row.Name.ToLower(), row.Value.IsNotSet() ? null : row.Value);
                    }
                });

        var registryBoardList = this.GetRepository<Registry>().List(boardId);

        // get all the registry settings into our hash table
        registryBoardList.ForEach(
            row =>
                {
                    if (!registryBoard.ContainsKey(row.Name.ToLower()))
                    {
                        registryBoard.Add(row.Name.ToLower(), row.Value.IsNotSet() ? null : row.Value);
                    }
                });

        return new BoardSettings(boardId, board.Name, board.Description, registry, registryBoard);
    }

    /// <summary>
    ///     Saves the whole setting registry to the database. The version of the database is not saved: settings that
    ///     were loaded before an upgrade would set the old version again.
    /// </summary>
    /// <param name="boardSettings">The settings.</param>
    /// <param name="source">
    ///     The page that saves the settings: the changed values are kept in the settings history (none for the values
    ///     the forum changes itself).
    /// </param>
    public void SaveRegistry(BoardSettings boardSettings, string source = null)
    {
        if (source is not null)
        {
            Admin.SettingsHistoryService.Record(this, boardSettings, source, BoardContext.Current?.PageUser?.ID);
        }

        // loop through all values and commit them to the DB
        boardSettings.Registry.Keys.Where(key => !key.Equals("version", StringComparison.OrdinalIgnoreCase)).ForEach(
            key => this.GetRepository<Registry>().Save(key, boardSettings.Registry[key]));

        boardSettings.RegistryBoard.Keys.ForEach(
            key => this.GetRepository<Registry>().Save(key, boardSettings.RegistryBoard[key], boardSettings.BoardId));

        // Reset Board Settings
        this.Get<CurrentBoardSettings>().Reset();

        if (source is not null)
        {
            this.ClearReplaceRules();
        }
    }

    /// <summary>
    /// Removes the cached rules of the BB codes after a change of the settings: they contain settings (e.g. the height
    /// of the images, or if the links open in a new window).
    /// </summary>
    internal void ClearReplaceRules()
    {
        this.Get<IObjectStore>().RemoveOf<object>(
            k => k.Key.StartsWith(string.Format(Constants.Cache.ReplaceRules, string.Empty)));
    }

    /// <summary>
    ///     Saves only the named values of the board to the database.
    /// </summary>
    /// <remarks>
    ///     For the values a task or a page changes itself: the whole registry of settings loaded before wrote back the
    ///     values an admin had saved meanwhile (the forum email of the board settings was set back by the digest task).
    /// </remarks>
    /// <param name="boardSettings">The board settings with the new values.</param>
    /// <param name="names">The names of the board values to save.</param>
    public void SaveBoardValues(BoardSettings boardSettings, params string[] names)
    {
        names.ForEach(
            name => this.GetRepository<Registry>().Save(name, boardSettings.RegistryBoard[name], boardSettings.BoardId));

        // Reset Board Settings
        this.Get<CurrentBoardSettings>().Reset();
    }
}