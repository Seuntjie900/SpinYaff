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

namespace SpinYaff.Types.Navigation;

using System.Collections.Generic;

using SpinYaff.Types.Interfaces.Services;

/// <summary>
/// Adds entries (and sections) to the menus of the forum, e.g. the pages of an extension. The contributors are
/// services; the forum finds them in its assemblies and the assemblies of the extensions.
/// </summary>
public interface INavigationContributor
{
    /// <summary>
    /// The entries for the user.
    /// </summary>
    /// <param name="user">The user of the request.</param>
    /// <returns>The entries.</returns>
    IEnumerable<NavItem> GetItems(ICurrentForumUser user);

    /// <summary>
    /// The sections (sub menus).
    /// </summary>
    /// <returns>The sections.</returns>
    IEnumerable<NavSection> GetSections() => [];
}
