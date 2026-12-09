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

using System;
using System.Collections.Generic;
using System.Reflection;

using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;

/// <summary>
/// The settings of the extensions in the registry of the forum.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class ExtensionSettingsService(IServiceLocator serviceLocator) : IExtensionSettingsService, IHaveServiceLocator
{
    /// <inheritdoc />
    public IServiceLocator ServiceLocator { get; } = serviceLocator;

    /// <summary>
    /// The prefix of the settings of a type: the name of its extension, the name of the type when it was not added
    /// by an extension.
    /// </summary>
    /// <param name="settingsType">The settings type.</param>
    /// <returns>The prefix.</returns>
    public static string GetPrefix(Type settingsType)
    {
        ArgumentNullException.ThrowIfNull(settingsType);

        return ForumExtensionRegistry.Default.GetSettingsOwner(settingsType)?.Name ?? settingsType.Name;
    }

    /// <inheritdoc />
    public TSettings Get<TSettings>(int? boardId = null)
        where TSettings : class, new()
    {
        var board = boardId ?? this.ServiceLocator.Get<ControlSettings>().BoardID;
        var prefix = $"{GetPrefix(typeof(TSettings))}.".ToLowerInvariant();

        // the values of all boards, then the values of the board
        var values = this.GetRepository<Registry>()
            .Get(r => r.BoardID == null || r.BoardID == board)
            .Where(r => r.Name != null && r.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .OrderBy(r => r.BoardID.HasValue)
            .GroupBy(r => r.Name[prefix.Length..], StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Last().Value, StringComparer.OrdinalIgnoreCase);

        var settings = new TSettings();

        foreach (var property in GetProperties(typeof(TSettings)))
        {
            if (values.TryGetValue(property.Name, out var value) && TryConvert(value, property.PropertyType, out var converted))
            {
                property.SetValue(settings, converted);
            }
        }

        return settings;
    }

    /// <inheritdoc />
    public void Save<TSettings>(TSettings settings, int? boardId = null)
        where TSettings : class, new()
    {
        ArgumentNullException.ThrowIfNull(settings);

        var board = boardId ?? this.ServiceLocator.Get<ControlSettings>().BoardID;
        var prefix = GetPrefix(typeof(TSettings));

        foreach (var property in GetProperties(typeof(TSettings)))
        {
            var value = property.GetValue(settings);

            this.GetRepository<Registry>().Save(
                $"{prefix}.{property.Name}",
                value is IFormattable formattable ? formattable.ToString(null, CultureInfo.InvariantCulture) : value,
                board);
        }
    }

    /// <summary>
    /// The properties that are stored: public, read and write, of a simple type.
    /// </summary>
    private static IEnumerable<PropertyInfo> GetProperties(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(
            p => p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0 && IsSupported(p.PropertyType));

    private static bool IsSupported(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;

        return type == typeof(string) || type == typeof(int) || type == typeof(long) || type == typeof(bool)
               || type == typeof(double) || type == typeof(decimal) || type.IsEnum;
    }

    /// <summary>
    /// Converts a stored value, a value that can't be converted keeps the default.
    /// </summary>
    private static bool TryConvert(string value, Type type, out object converted)
    {
        converted = null;

        var target = Nullable.GetUnderlyingType(type) ?? type;

        if (target == typeof(string))
        {
            converted = value;
            return true;
        }

        if (value.IsNotSet())
        {
            return Nullable.GetUnderlyingType(type) is not null;
        }

        try
        {
            converted = target.IsEnum
                            ? Enum.Parse(target, value, true)
                            : Convert.ChangeType(value, target, CultureInfo.InvariantCulture);
            return true;
        }
        catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException or ArgumentException)
        {
            return false;
        }
    }
}
