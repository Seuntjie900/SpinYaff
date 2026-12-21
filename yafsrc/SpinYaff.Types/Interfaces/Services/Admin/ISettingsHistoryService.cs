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

namespace SpinYaff.Types.Interfaces.Services;

using SpinYaff.Types.Objects;

/// <summary>
/// The history of the settings (upstream YAF.NET b865506df9): every save of the host settings, the board settings and
/// the board announcement that changes a value is kept as a version (recorded when the settings are saved), which an
/// admin can revert.
/// </summary>
public interface ISettingsHistoryService
{
    /// <summary>
    /// Gets a page of the versions: a board admin sees the settings of the board, a host admin all versions.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="search">A part of the name of a setting.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The page.</returns>
    SettingsHistoryPage GetVersions(IForumActor admin, string search, int pageIndex, int pageSize);

    /// <summary>
    /// Restores the old values of a version (or of one setting of it); a setting that was changed again since is
    /// skipped.
    /// </summary>
    /// <param name="admin">The admin.</param>
    /// <param name="versionId">The version.</param>
    /// <param name="name">The setting, or <see langword="null"/> for all of the version.</param>
    /// <returns>The restored and the skipped settings.</returns>
    (System.Collections.Generic.List<string> Restored, System.Collections.Generic.List<string> Skipped) Revert(
        IForumActor admin,
        int versionId,
        string name);
}
