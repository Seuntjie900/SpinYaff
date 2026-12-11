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

using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// The migrations of the tables of an extension (50-15, registered by <c>forum.AddDbContext&lt;TContext&gt;()</c> of
/// <c>SpinYaff.Data.EF</c>). They run on every start, after the forum is installed or upgraded and before the extension
/// is installed or upgraded for the boards (<see cref="ForumExtensionInstaller"/>).
/// </summary>
public interface IForumExtensionDataMigration
{
    /// <summary>
    /// Gets the name of the extension.
    /// </summary>
    string ExtensionName { get; }

    /// <summary>
    /// Applies the migrations that are not applied yet.
    /// </summary>
    /// <param name="token">The cancellation token.</param>
    /// <returns>A task.</returns>
    Task MigrateAsync(CancellationToken token = default);
}
