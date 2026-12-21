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

namespace SpinYaff.Types.Objects;

using System.Collections.Generic;

using SpinYaff.Types.Models;

/// <summary>
/// A page of the settings history.
/// </summary>
public class SettingsHistoryPage
{
    /// <summary>
    /// Gets or sets the versions with their changes (filtered by the search).
    /// </summary>
    public List<(SettingsVersion Version, List<SettingsChange> Changes)> Versions { get; set; } = [];

    /// <summary>
    /// Gets or sets the number of all versions of the filter.
    /// </summary>
    public int Total { get; set; }

    /// <summary>
    /// Gets or sets the users who saved the versions by id.
    /// </summary>
    public Dictionary<int, User> Users { get; set; } = [];

    /// <summary>
    /// Gets or sets the versions the reverts restored by id.
    /// </summary>
    public Dictionary<int, SettingsVersion> Reverted { get; set; } = [];

    /// <summary>
    /// Gets or sets the names of the boards (only for a host admin with more than one board).
    /// </summary>
    public Dictionary<int, string> Boards { get; set; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether only the settings of the board are shown (a board admin).
    /// </summary>
    public bool BoardOnly { get; set; }
}
