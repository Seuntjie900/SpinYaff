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

namespace SpinYaff.Core.Security.PageRules;

using System.Collections.Concurrent;
using System.Reflection;
using System.Threading.Tasks;

using SpinYaff.Configuration;

/// <summary>
/// A board setting says who can see the page (<see cref="PageSecurity.ViewPermissionSetting"/>, e.g. the members list).
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
internal class ViewPermissionSettingRule(IServiceLocator serviceLocator) : PageSecurityRule(serviceLocator)
{
    /// <summary>
    /// The properties of the board settings by name.
    /// </summary>
    private readonly static ConcurrentDictionary<string, PropertyInfo> Properties = new();

    /// <inheritdoc />
    public override int Order => 700;

    /// <summary>
    /// Gets the value of a view permission setting.
    /// </summary>
    /// <param name="settings">The board settings.</param>
    /// <param name="setting">The name of the setting (an <c>int</c> property).</param>
    /// <returns>The permission.</returns>
    /// <exception cref="InvalidOperationException">The board settings have no such <c>int</c> property.</exception>
    public static ViewPermissions GetPermission(BoardSettings settings, string setting)
    {
        var property = Properties.GetOrAdd(
            setting,
            name => typeof(BoardSettings).GetProperty(name, BindingFlags.Public | BindingFlags.Instance));

        if (property?.PropertyType != typeof(int))
        {
            throw new System.InvalidOperationException(
                $"The view permission setting '{setting}' is not an int property of the board settings.");
        }

        return (ViewPermissions)(int)property.GetValue(settings)!;
    }

    /// <inheritdoc />
    public override Task<IActionResult> EvaluateAsync(PageSecurityContext context)
    {
        var setting = context.Security.ViewPermissionSetting;

        return Task.FromResult(
            setting.IsSet() ? this.Get<IPermissions>().HandleRequest(GetPermission(context.Settings, setting)) : null);
    }
}
