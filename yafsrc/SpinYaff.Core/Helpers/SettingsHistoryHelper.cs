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

namespace SpinYaff.Core.Helpers;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

/// <summary>
/// The settings of the settings history (upstream YAF.NET b865506df9): the property of a setting and whether its value
/// is a secret that is not shown.
/// </summary>
public static class SettingsHistoryHelper
{
    /// <summary>
    /// The parts of the names of the settings whose values are not shown.
    /// </summary>
    private readonly static string[] SecretParts = ["key", "secret", "password", "token"];

    /// <summary>
    /// The settings by name.
    /// </summary>
    private readonly static Lazy<Dictionary<string, PropertyInfo>> Properties = new(
        () => typeof(BoardSettings).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0)
            .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase));

    /// <summary>
    /// Gets the settings by name.
    /// </summary>
    public static IReadOnlyDictionary<string, PropertyInfo> All => Properties.Value;

    /// <summary>
    /// Gets whether the value of a setting is a secret (a key, secret, password or token).
    /// </summary>
    /// <param name="name">The name of the setting.</param>
    /// <returns>If the value is not shown.</returns>
    public static bool IsSecret(string name)
    {
        return SecretParts.Any(part => name.Contains(part, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Gets the property of a setting.
    /// </summary>
    /// <param name="name">The name of the setting (case insensitive).</param>
    /// <returns>The property, or <see langword="null"/>.</returns>
    public static PropertyInfo GetProperty(string name)
    {
        return Properties.Value.GetValueOrDefault(name);
    }
}
