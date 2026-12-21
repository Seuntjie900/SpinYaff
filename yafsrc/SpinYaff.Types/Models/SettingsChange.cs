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

namespace SpinYaff.Types.Models;

/// <summary>
/// A class which represents the SettingsChange table: a setting that a <see cref="SettingsVersion"/> changed, with
/// its value before and after the save.
/// </summary>
[Serializable]
public class SettingsChange : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the version.
    /// </summary>
    public int SettingsVersionID { get; set; }

    /// <summary>
    /// Gets or sets the name of the setting (in lower case, as in the registry).
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the setting belongs to the board (else to the whole installation).
    /// </summary>
    public bool IsBoard { get; set; }

    /// <summary>
    /// Gets or sets the value before the save.
    /// </summary>
    public string OldValue { get; set; }

    /// <summary>
    /// Gets or sets the value after the save.
    /// </summary>
    public string NewValue { get; set; }
}
