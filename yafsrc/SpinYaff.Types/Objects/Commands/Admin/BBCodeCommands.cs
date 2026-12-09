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

namespace SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// Saves a bb code extension of the board.
/// </summary>
/// <param name="Id">The bb code, null for a new one.</param>
/// <param name="Name">The name.</param>
/// <param name="Description">The description.</param>
/// <param name="OnClickJs">The script of the editor button.</param>
/// <param name="DisplayJs">The script of the display.</param>
/// <param name="EditJs">The script of the editor.</param>
/// <param name="DisplayCss">The styles of the display.</param>
/// <param name="SearchRegEx">The search expression.</param>
/// <param name="ReplaceRegEx">The replace expression.</param>
/// <param name="Variables">The variables.</param>
/// <param name="UseModule">A module renders the bb code.</param>
/// <param name="UseToolbar">The bb code has an editor button.</param>
/// <param name="ModuleClass">The class of the module.</param>
/// <param name="ExecOrder">The order of the execution.</param>
public record SaveBBCodeCommand(
    int? Id,
    string Name,
    string Description,
    string OnClickJs,
    string DisplayJs,
    string EditJs,
    string DisplayCss,
    string SearchRegEx,
    string ReplaceRegEx,
    string Variables,
    bool UseModule,
    bool UseToolbar,
    string ModuleClass,
    int ExecOrder);
