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
using System.Linq;

using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The history of the settings (upstream YAF.NET b865506df9). <see cref="Record"/> is called by
/// <see cref="BoardSettingsService.SaveRegistry"/> before the settings are saved.
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class SettingsHistoryService(IServiceLocator serviceLocator) : ISettingsHistoryService, IHaveServiceLocator
{
    /// <summary>
    /// The settings the forum changes itself (statistics, the times of the tasks): no versions.
    /// </summary>
    private readonly static HashSet<string> InternalSettings = new(StringComparer.OrdinalIgnoreCase)
    {
        "deniedregistrations", "bannedusers", "reportedspammers", "maxusers", "maxuserswhen", "lastdigestsend",
        "forcedigestsend", "lastsearchindexupdated", "forceupdatesearchindex", "version", "versionname"
    };

    /// <summary>
    /// The default values of the settings (the value of a setting that was never saved).
    /// </summary>
    private readonly static Lazy<Dictionary<string, string>> Defaults = new(LoadDefaults);

    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <summary>
    /// Records the values of the settings that differ from the saved ones, before they are saved.
    /// </summary>
    /// <param name="owner">The service that saves the settings.</param>
    /// <param name="boardSettings">The settings that are saved.</param>
    /// <param name="source">The page that saves them (e.g. <c>Admin_HostSettings</c>).</param>
    /// <param name="userId">The user who saves them.</param>
    /// <param name="revertOf">The version a revert restores.</param>
    /// <returns>The version, or <see langword="null"/> if nothing changed.</returns>
    public static SettingsVersion Record(
        IHaveServiceLocator owner,
        BoardSettings boardSettings,
        string source,
        int? userId,
        int? revertOf = null)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(boardSettings);

        var repository = owner.GetRepository<Registry>();

        var changes = Compare(boardSettings.Registry, Saved(repository.List()), false)
            .Concat(Compare(boardSettings.RegistryBoard, Saved(repository.List(boardSettings.BoardId)), true))
            .ToList();

        if (changes.Count == 0)
        {
            return null;
        }

        var version = new SettingsVersion
                          {
                              BoardID = boardSettings.BoardId,
                              UserID = userId,
                              Created = DateTime.UtcNow,
                              Source = source?.Length > 50 ? source[..50] : source,
                              RevertOf = revertOf
                          };

        version.ID = owner.GetRepository<SettingsVersion>().Insert(version);

        var changeRepository = owner.GetRepository<SettingsChange>();

        foreach (var change in changes)
        {
            change.SettingsVersionID = version.ID;
            changeRepository.Insert(change);
        }

        return version;
    }

    /// <inheritdoc />
    public SettingsHistoryPage GetVersions(IForumActor admin, string search, int pageIndex, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var boardOnly = !admin.IsHostAdmin;
        int? boardId = boardOnly ? admin.BoardId : null;

        search = search?.Trim().Replace(" ", string.Empty);

        var versions = this.GetRepository<SettingsVersion>()
            .Get(v => boardId == null || v.BoardID == boardId)
            .OrderByDescending(v => v.Created).ThenByDescending(v => v.ID)
            .ToList();

        var ids = versions.Select(v => v.ID).ToList();

        var changes = (ids.Count == 0 ? [] : this.GetRepository<SettingsChange>().Get(c => ids.Contains(c.SettingsVersionID)))
            .Where(c => (!boardOnly || c.IsBoard) && (search.IsNotSet() || c.Name.Contains(search, StringComparison.OrdinalIgnoreCase)))
            .ToLookup(c => c.SettingsVersionID);

        var list = versions.Where(v => changes[v.ID].Any())
            .Select(v => (v, changes[v.ID].OrderBy(c => c.Name).ToList()))
            .ToList();

        var page = new SettingsHistoryPage
                       {
                           Versions = [.. list.Skip(pageIndex * pageSize).Take(pageSize)],
                           Total = list.Count,
                           BoardOnly = boardOnly
                       };

        var userIds = page.Versions.Where(v => v.Version.UserID.HasValue).Select(v => v.Version.UserID.Value).Distinct().ToList();

        if (userIds.Count > 0)
        {
            page.Users = this.GetRepository<User>().Get(u => userIds.Contains(u.ID)).ToDictionary(u => u.ID);
        }

        var revertedIds = page.Versions.Where(v => v.Version.RevertOf.HasValue).Select(v => v.Version.RevertOf.Value).Distinct().ToList();

        if (revertedIds.Count > 0)
        {
            page.Reverted = this.GetRepository<SettingsVersion>().Get(v => revertedIds.Contains(v.ID)).ToDictionary(v => v.ID);
        }

        if (!boardOnly)
        {
            var boards = this.GetRepository<Board>().GetAll();

            if (boards.Count > 1)
            {
                page.Boards = boards.ToDictionary(b => b.ID, b => b.Name);
            }
        }

        return page;
    }

    /// <inheritdoc />
    public (List<string> Restored, List<string> Skipped) Revert(IForumActor admin, int versionId, string name)
    {
        ArgumentNullException.ThrowIfNull(admin);

        var boardOnly = !admin.IsHostAdmin;

        var version = this.GetRepository<SettingsVersion>().GetById(versionId);

        // a board admin only the versions of the board
        if (version is null || boardOnly && version.BoardID != admin.BoardId)
        {
            return ([], []);
        }

        var changes = this.GetRepository<SettingsChange>().Get(c => c.SettingsVersionID == versionId)
            .Where(c => (name.IsNotSet() || c.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) && (!boardOnly || c.IsBoard))
            .ToList();

        var boardSettings = this.Get<BoardSettingsService>().LoadBoardSettings(version.BoardID, null);

        var restored = new List<string>();
        var skipped = new List<string>();

        foreach (var change in changes)
        {
            var dictionary = change.IsBoard ? boardSettings.RegistryBoard : boardSettings.Registry;

            var current = dictionary.TryGetValue(change.Name, out var value)
                              ? Normalize(value)
                              : Defaults.Value.GetValueOrDefault(change.Name, string.Empty);

            // changed again since
            if (current != Normalize(change.NewValue))
            {
                skipped.Add(change.Name);
                continue;
            }

            dictionary[change.Name] = change.OldValue;
            restored.Add(change.Name);
        }

        if (restored.Count > 0)
        {
            Record(this, boardSettings, nameof(ForumPages.Admin_SettingsHistory), admin.UserId, version.ID);

            this.Get<BoardSettingsService>().SaveRegistry(boardSettings);
            this.Get<BoardSettingsService>().ClearReplaceRules();
        }

        return (restored, skipped);
    }

    /// <summary>
    /// The value of a setting as it is saved.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    private static string Normalize(object value)
    {
        return value switch
            {
                null => string.Empty,
                string text => text,
                _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
            };
    }

    /// <summary>
    /// The saved values by name.
    /// </summary>
    /// <param name="rows">The rows of the registry.</param>
    /// <returns>The values.</returns>
    private static Dictionary<string, string> Saved(List<Registry> rows)
    {
        return rows.GroupBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => Normalize(g.First().Value), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The settings whose value differs from the saved one (or its default).
    /// </summary>
    /// <param name="values">The values that are saved.</param>
    /// <param name="saved">The saved values.</param>
    /// <param name="isBoard">The values of the board.</param>
    /// <returns>The changes.</returns>
    private static IEnumerable<SettingsChange> Compare(Dictionary<string, object> values, Dictionary<string, string> saved, bool isBoard)
    {
        foreach (var (key, value) in values)
        {
            if (InternalSettings.Contains(key))
            {
                continue;
            }

            var newValue = Normalize(value);

            var oldValue = saved.TryGetValue(key, out var savedValue)
                               ? savedValue
                               : Defaults.Value.GetValueOrDefault(key, string.Empty);

            if (newValue != oldValue)
            {
                yield return new SettingsChange
                                 {
                                     Name = key.ToLowerInvariant(), IsBoard = isBoard, OldValue = oldValue, NewValue = newValue
                                 };
            }
        }
    }

    /// <summary>
    /// The default values of the settings: the values of new settings.
    /// </summary>
    /// <returns>The values by name.</returns>
    private static Dictionary<string, string> LoadDefaults()
    {
        var settings = new BoardSettings();

        foreach (var property in SettingsHistoryHelper.All.Values)
        {
            try
            {
                property.SetValue(settings, property.GetValue(settings));
            }
            catch (Exception)
            {
                // a property that is not a setting
            }
        }

        return settings.Registry.Concat(settings.RegistryBoard)
            .GroupBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => Normalize(g.Last().Value), StringComparer.OrdinalIgnoreCase);
    }
}
