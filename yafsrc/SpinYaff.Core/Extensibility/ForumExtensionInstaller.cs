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

namespace SpinYaff.Core.Extensibility;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Model;
using SpinYaff.Types.Models;

/// <summary>
/// Installs and upgrades the extensions for each board: the installed version of an extension is stored in the
/// registry of the board (<c>ext.&lt;name&gt;.version</c>). A board without a version gets
/// <see cref="IForumExtension.InstallAsync"/>, a board with a lower version <see cref="IForumExtension.UpgradeAsync"/>.
/// An error is logged and the version is not stored, so the next start tries again.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
internal class ForumExtensionInstaller(IServiceLocator serviceLocator) : IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <summary>
    /// The name of the registry entry of the installed version of an extension.
    /// </summary>
    /// <param name="extension">The extension.</param>
    /// <returns>The name.</returns>
    public static string GetVersionKey(IForumExtension extension) => $"ext.{extension.Name}.version".ToLowerInvariant();

    /// <summary>
    /// Installs or upgrades the extensions for all boards.
    /// </summary>
    /// <param name="extensions">The extensions, the registered extensions when null.</param>
    /// <returns>The number of extensions installed or upgraded (per board).</returns>
    public async Task<int> RunAsync(IReadOnlyList<IForumExtension> extensions = null)
    {
        extensions ??= ForumExtensionRegistry.Default.Extensions;

        if (extensions.Count == 0)
        {
            return 0;
        }

        var count = 0;

        // the tables of the extensions first (50-15): an extension whose tables fail is not installed
        var ready = await this.MigrateAsync(extensions);

        foreach (var board in await this.GetRepository<Board>().GetAllAsync())
        {
            foreach (var extension in ready)
            {
                if (await this.RunAsync(extension, board.ID))
                {
                    count++;
                }
            }
        }

        return count;
    }

    /// <summary>
    /// Runs the migrations of the tables of the extensions (<see cref="IForumExtensionDataMigration"/>). An error is
    /// logged, the extension is left out until the next start.
    /// </summary>
    /// <param name="extensions">The extensions.</param>
    /// <returns>The extensions whose tables are up to date.</returns>
    private async Task<List<IForumExtension>> MigrateAsync(IReadOnlyList<IForumExtension> extensions)
    {
        var migrations = this.Get<IEnumerable<IForumExtensionDataMigration>>().ToList();
        var ready = new List<IForumExtension>();

        foreach (var extension in extensions)
        {
            try
            {
                foreach (var migration in migrations.Where(m => string.Equals(m.ExtensionName, extension.Name, StringComparison.Ordinal)))
                {
                    await migration.MigrateAsync();
                }

                ready.Add(extension);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                this.Get<ILogger<ForumExtensionInstaller>>().LogError(
                    ex,
                    "The tables of the extension {Extension} {Version} could not be created or upgraded.",
                    extension.Name,
                    extension.Version);
            }
        }

        return ready;
    }

    /// <summary>
    /// Installs or upgrades an extension for a board.
    /// </summary>
    private async Task<bool> RunAsync(IForumExtension extension, int boardId)
    {
        var key = GetVersionKey(extension);
        var stored = (await this.GetRepository<Registry>().GetSingleAsync(r => r.BoardID == boardId && r.Name == key))?.Value;
        var installed = Version.TryParse(stored, out var version) ? version : null;

        if (installed is not null && installed >= extension.Version)
        {
            return false;
        }

        var context = new ForumExtensionContext(
            boardId,
            this.Get<IForumActorFactory>().System(boardId),
            this.ServiceLocator);

        try
        {
            if (installed is null)
            {
                await extension.InstallAsync(context);
            }
            else
            {
                await extension.UpgradeAsync(context, installed);
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            this.Get<ILogger<ForumExtensionInstaller>>().LogError(
                ex,
                "The extension {Extension} {Version} could not be installed for the board {BoardId}.",
                extension.Name,
                extension.Version,
                boardId);

            return false;
        }

        this.GetRepository<Registry>().Save(key, extension.Version.ToString(), boardId);

        return true;
    }

    /// <summary>
    /// The context of the install of an extension.
    /// </summary>
    private sealed class ForumExtensionContext(int boardId, IForumActor systemActor, IServiceLocator serviceLocator)
        : IForumExtensionContext
    {
        public int BoardId { get; } = boardId;

        public IForumActor SystemActor { get; } = systemActor;

        public IServiceLocator ServiceLocator { get; } = serviceLocator;
    }
}
