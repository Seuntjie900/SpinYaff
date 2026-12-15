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

using SpinYaff.Types.Objects;

/// <summary>
/// The data the forum keeps about a member (Edit Settings &gt; Your data, upstream YAF.NET 0f599d2ac3).
/// </summary>
public interface IPersonalDataService
{
    /// <summary>
    /// Creates the ZIP file with the data of the actor (the data as JSON and the uploaded files) and logs the download.
    /// </summary>
    /// <param name="actor">The member.</param>
    /// <returns>The file, or <c>null</c> for a guest.</returns>
    Task<PersonalDataArchive> CreateArchiveAsync(IForumActor actor);
}
