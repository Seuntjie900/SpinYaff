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

using System.Threading.Tasks;

using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// Shows the entity of an extension that a topic is linked to ("This topic discusses: ..."). Provided by the
/// extension (any service registered as <see cref="IExternalLinkRenderer"/>).
/// </summary>
public interface IExternalLinkRenderer
{
    /// <summary>
    /// Whether the renderer shows the link (e.g. the extension name and the entity type match).
    /// </summary>
    /// <param name="link">The link.</param>
    /// <returns>If the renderer shows the link.</returns>
    bool CanRender(ExternalLink link);

    /// <summary>
    /// Gets the text and the url of the entity.
    /// </summary>
    /// <param name="link">The link.</param>
    /// <returns>The backlink, or null when the entity is not shown (e.g. deleted, or the user may not see it).</returns>
    Task<ExternalBacklink> GetBacklinkAsync(ExternalLink link);
}
