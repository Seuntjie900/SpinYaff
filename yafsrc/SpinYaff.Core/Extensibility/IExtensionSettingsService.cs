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

/// <summary>
/// The settings of the extensions (<see cref="IForumExtensionBuilder.AddSettings{TSettings}"/>), stored in the
/// registry of the forum as <c>&lt;extension&gt;.&lt;property&gt;</c>: a value of the board overrides the value of
/// all boards, a property without a value keeps the default of the settings class.
/// </summary>
public interface IExtensionSettingsService
{
    /// <summary>
    /// Reads the settings of a board.
    /// </summary>
    /// <typeparam name="TSettings">The settings.</typeparam>
    /// <param name="boardId">The board, the current board when null.</param>
    /// <returns>The settings.</returns>
    TSettings Get<TSettings>(int? boardId = null)
        where TSettings : class, new();

    /// <summary>
    /// Saves the settings of a board.
    /// </summary>
    /// <typeparam name="TSettings">The settings.</typeparam>
    /// <param name="settings">The settings.</param>
    /// <param name="boardId">The board, the current board when null.</param>
    void Save<TSettings>(TSettings settings, int? boardId = null)
        where TSettings : class, new();
}
