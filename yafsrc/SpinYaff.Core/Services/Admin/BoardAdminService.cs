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
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;

using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The boards of the host admin (moved from the Boards and EditBoard pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class BoardAdminService : IBoardAdminService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BoardAdminService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public BoardAdminService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public async Task<ServiceResult<BoardList>> ListAsync(IForumActor host)
    {
        ArgumentNullException.ThrowIfNull(host);

        if (!host.IsHostAdmin)
        {
            return ServiceResult<BoardList>.From(ServiceResult.AccessDenied());
        }

        var boards = await this.GetRepository<Board>().GetAllAsync();

        var stats = new Dictionary<int, BoardStat>();

        foreach (var boardId in boards.Select(board => board.ID))
        {
            stats[boardId] = await this.GetRepository<Board>().StatsAsync(boardId);
        }

        var cultures = new Dictionary<int, string>();

        var registry = await this.GetRepository<Registry>().GetAsync(r => r.Name == "culture" && r.BoardID != null);

        foreach (var culture in registry.Where(c => c.Value.IsSet()))
        {
            cultures[culture.BoardID.Value] = GetCultureName(culture.Value);
        }

        return ServiceResult.Ok(new BoardList(boards, stats, cultures));
    }

    /// <inheritdoc />
    public Board Get(IForumActor host, int boardId)
    {
        ArgumentNullException.ThrowIfNull(host);

        return host.IsHostAdmin ? this.GetRepository<Board>().GetById(boardId) : null;
    }

    /// <inheritdoc />
    public string GetCulture(IForumActor host, int boardId)
    {
        ArgumentNullException.ThrowIfNull(host);

        return host.IsHostAdmin
                   ? this.GetRepository<Registry>().GetSingle(r => r.Name == "culture" && r.BoardID == boardId)?.Value
                   : null;
    }

    /// <inheritdoc />
    public async Task<ServiceResult<string>> DeleteAsync(IForumActor host, int boardId, string confirmName)
    {
        ArgumentNullException.ThrowIfNull(host);

        // the forum runs on its board, the board can not be deleted from itself
        if (!host.IsHostAdmin || boardId == host.BoardId)
        {
            return ServiceResult<string>.From(ServiceResult.AccessDenied());
        }

        var board = await this.GetRepository<Board>().GetByIdAsync(boardId);

        if (board is null)
        {
            return ServiceResult<string>.From(ServiceResult.NotFound());
        }

        // the name has to be typed in, the same check as in the dialog
        if (!string.Equals(confirmName?.Trim(), board.Name.Trim(), StringComparison.Ordinal))
        {
            return ServiceResult<string>.From(
                ServiceResult.Fail(new ServiceError("ADMIN_BOARDS", "DELETE_NAME_MISMATCH", []), MessageTypes.danger));
        }

        await this.GetRepository<Board>().DeleteBoardAsync(boardId);

        return ServiceResult.Ok(board.Name);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<int>> SaveAsync(IForumActor host, SaveBoardCommand command)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(command);

        if (!host.IsHostAdmin)
        {
            return ServiceResult<int>.From(ServiceResult.AccessDenied());
        }

        // the browser accepts spaces for a required field
        var missing = GetMissingField(command);

        if (missing is not null)
        {
            return ServiceResult<int>.From(ServiceResult.Fail("ADMIN_EDITBOARD", missing));
        }

        if (!command.Id.HasValue && command.CreateAdminUser && command.Password != command.ConfirmPassword)
        {
            return ServiceResult<int>.From(ServiceResult.Fail("ADMIN_EDITBOARD", "MSG_PASS_MATCH"));
        }

        // the language file of the culture (like a new board), "en-US" is no language file
        var langFile = GetLanguageFile(command.Culture);

        if (command.Id.HasValue)
        {
            // Save current board settings (the description is optional, an empty field is not sent)
            this.GetRepository<Board>().Save(
                command.Id.Value,
                command.Name.Trim(),
                command.Description?.Trim() ?? string.Empty,
                langFile,
                command.Culture);

            return ServiceResult.Ok(command.Id.Value);
        }

        var (boardId, error) = await this.CreateBoardAsync(host, command, langFile);

        return error is null
                   ? ServiceResult.Ok(boardId)
                   : ServiceResult<int>.From(ServiceResult.FailText($"Create User Failed: {error.Description}"));
    }

    /// <summary>
    /// Gets the warning for the first required field without a value.
    /// </summary>
    /// <param name="command">The board to save.</param>
    /// <returns>The tag of the text, <see langword="null"/> if all required fields have a value.</returns>
    private static string GetMissingField(SaveBoardCommand command)
    {
        if (command.Name.IsNotSet())
        {
            return "MSG_NAME_BOARD";
        }

        if (command.Id.HasValue || !command.CreateAdminUser)
        {
            return null;
        }

        if (command.UserName.IsNotSet())
        {
            return "MSG_NAME_ADMIN";
        }

        if (command.UserEmail.IsNotSet())
        {
            return "MSG_EMAIL_ADMIN";
        }

        return command.Password.IsNotSet() ? "MSG_PASS_ADMIN" : null;
    }

    /// <summary>
    /// Gets the native name of a culture.
    /// </summary>
    /// <param name="culture">The culture.</param>
    /// <returns>The name, or the culture when it is unknown.</returns>
    private static string GetCultureName(string culture)
    {
        try
        {
            return CultureInfo.GetCultureInfo(culture).NativeName;
        }
        catch (CultureNotFoundException)
        {
            return culture;
        }
    }

    /// <summary>
    /// Gets the language file of a culture.
    /// </summary>
    /// <param name="culture">The culture.</param>
    /// <returns>The language file (english.json for an unknown culture).</returns>
    private static string GetLanguageFile(string culture)
    {
        var langFile = "english.json";

        StaticDataHelper.Cultures().Where(c => c.CultureTag == culture).ForEach(c => langFile = c.CultureFile);

        return langFile;
    }

    /// <summary>
    /// Creates a board with a new admin user or the actor as the admin.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <param name="command">The command.</param>
    /// <param name="langFile">The language file.</param>
    /// <returns>The new board, or the error of the creation of the admin user.</returns>
    private async Task<(int BoardId, IdentityError Error)> CreateBoardAsync(
        IForumActor host,
        SaveBoardCommand command,
        string langFile)
    {
        var boardName = command.Name.Trim();
        var boardDescription = command.Description?.Trim() ?? string.Empty;

        AspNetUsers admin;

        if (command.CreateAdminUser)
        {
            var adminName = command.UserName.Trim();
            var adminEmail = command.UserEmail.Trim();

            admin = new AspNetUsers {
                Id = Guid.NewGuid().ToString(),
                ApplicationId = this.Get<BoardSettings>().ApplicationId,
                UserName = adminName,
                LoweredUserName = adminName.ToLower(),
                Email = adminEmail,
                LoweredEmail = adminEmail.ToLower(),
                IsApproved = true,

                // the host admin entered the address (sign-ins that require a confirmed account refused the admin)
                EmailConfirmed = true
            };

            // Create new admin users
            var result = await this.Get<IAspNetUsersHelper>().CreateUserAsync(admin, command.Password);

            if (!result.Succeeded)
            {
                return (0, result.Errors.FirstOrDefault() ?? new IdentityError());
            }

            // Create groups required for the new board
            await this.Get<IAspNetRolesHelper>().CreateRoleAsync("Administrators");
            await this.Get<IAspNetRolesHelper>().CreateRoleAsync("Registered Users");

            // Add new admin users to group
            this.Get<IAspNetRolesHelper>().AddUserToRole(admin, "Administrators");
        }
        else
        {
            // the logged-in user is the admin of the new board
            admin = await this.Get<IAspNetUsersHelper>().GetMembershipUserByIdAsync(host.UserId);
        }

        var newBoardId = await this.DbCreateBoardAsync(host, command.Culture, boardName, boardDescription, langFile, admin);

        if (newBoardId <= 0 || !this.Get<BoardConfiguration>().MultiBoardFolders)
        {
            return (newBoardId, null);
        }

        // Successfully created the new board (the root of the static files is not set by default, the board was
        // created without its folders)
        var boardFolder = Path.Combine(
            this.Get<IWebHostEnvironment>().WebRootPath,
            this.Get<BoardConfiguration>().StaticFilesRoot ?? string.Empty,
            $"{newBoardId}/");

        // Create New Folders.
        if (!Directory.Exists(Path.Combine(boardFolder, "Images")))
        {
            // Create the Images Folders
            Directory.CreateDirectory(Path.Combine(boardFolder, "Images"));

            // Create Sub Folders
            Directory.CreateDirectory(Path.Combine(boardFolder, "Images", "Avatars"));
            Directory.CreateDirectory(Path.Combine(boardFolder, "Images", "Categories"));
            Directory.CreateDirectory(Path.Combine(boardFolder, "Images", "Forums"));
            Directory.CreateDirectory(Path.Combine(boardFolder, "Images", "Medals"));
        }

        if (!Directory.Exists(Path.Combine(boardFolder, "Uploads")))
        {
            Directory.CreateDirectory(Path.Combine(boardFolder, "Uploads"));
        }

        return (newBoardId, null);
    }

    /// <summary>
    /// Creates the board in the database with the default bb codes and spam words.
    /// </summary>
    /// <param name="host">The host admin.</param>
    /// <param name="culture">The culture.</param>
    /// <param name="boardName">The name.</param>
    /// <param name="boardDescription">The description.</param>
    /// <param name="langFile">The language file.</param>
    /// <param name="newAdmin">The admin of the board.</param>
    /// <returns>The new board.</returns>
    private async Task<int> DbCreateBoardAsync(
        IForumActor host,
        string culture,
        string boardName,
        string boardDescription,
        string langFile,
        AspNetUsers newAdmin)
    {
        var newBoardId = await this.GetRepository<Board>().CreateAsync(
            boardName,
            boardDescription,
            this.Get<BoardSettings>().ForumEmail,
            culture,
            langFile,
            newAdmin.UserName,
            newAdmin.Email,
            newAdmin.Id,
            host.IsHostAdmin,
            string.Empty);

        var loadWrapper = new Action<string, Action<Stream>>(
            (file, streamAction) =>
            {
                var fullFile = Path.Combine(
                    this.Get<IWebHostEnvironment>().WebRootPath,
                    this.Get<BoardFolders>().Resources,
                    file);

                if (!File.Exists(fullFile))
                {
                    return;
                }

                // import into board...
                using var stream = new StreamReader(fullFile);

                streamAction(stream.BaseStream);
                stream.Close();
            });

        // load default bbcode if available...
        loadWrapper("bbCodeExtensions.xml", s => this.Get<IDataImporter>().BBCodeExtensionImportAsync(newBoardId, s, true));

        // load default spam word if available...
        loadWrapper("SpamWords.xml", s => this.Get<IDataImporter>().SpamWordsImport(newBoardId, s));

        return newBoardId;
    }
}
