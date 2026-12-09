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
using System.ComponentModel;
using System.Reflection;
using System.Threading;

/// <summary>
/// The extensions registered with <c>AddForumExtension</c>, their assemblies (scanned like the assemblies of the
/// forum) and their settings types. It is filled while the services are registered, before the container is built.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class ForumExtensionRegistry
{
    private readonly Lock sync = new();

    private readonly List<IForumExtension> extensions = [];

    private readonly List<Assembly> assemblies = [];

    private readonly Dictionary<Type, IForumExtension> settings = [];

    /// <summary>
    /// Gets the registry of the application.
    /// </summary>
    public static ForumExtensionRegistry Default { get; } = new();

    /// <summary>
    /// Gets the extensions.
    /// </summary>
    public IReadOnlyList<IForumExtension> Extensions
    {
        get
        {
            lock (this.sync)
            {
                return [.. this.extensions];
            }
        }
    }

    /// <summary>
    /// Gets the assemblies of the extensions.
    /// </summary>
    public IReadOnlyList<Assembly> Assemblies
    {
        get
        {
            lock (this.sync)
            {
                return [.. this.assemblies];
            }
        }
    }

    /// <summary>
    /// Adds an extension (once per type).
    /// </summary>
    /// <param name="extension">The extension.</param>
    /// <returns>False if an extension of the type is registered already.</returns>
    public bool Add(IForumExtension extension)
    {
        ArgumentNullException.ThrowIfNull(extension);

        lock (this.sync)
        {
            if (this.extensions.Exists(e => e.GetType() == extension.GetType()))
            {
                return false;
            }

            if (this.extensions.Exists(e => string.Equals(e.Name, extension.Name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException($"An extension with the name '{extension.Name}' is registered already.");
            }

            this.extensions.Add(extension);
            this.AddAssemblyInternal(extension.GetType().Assembly);

            return true;
        }
    }

    /// <summary>
    /// Adds an assembly that is scanned like the assemblies of the forum.
    /// </summary>
    /// <param name="assembly">The assembly.</param>
    public void AddAssembly(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        lock (this.sync)
        {
            this.AddAssemblyInternal(assembly);
        }
    }

    /// <summary>
    /// Adds the settings type of an extension.
    /// </summary>
    /// <param name="settingsType">The settings type.</param>
    /// <param name="extension">The extension.</param>
    public void AddSettings(Type settingsType, IForumExtension extension)
    {
        lock (this.sync)
        {
            this.settings[settingsType] = extension;
        }
    }

    /// <summary>
    /// The extension of a settings type.
    /// </summary>
    /// <param name="settingsType">The settings type.</param>
    /// <returns>The extension, null if the type was not added.</returns>
    public IForumExtension GetSettingsOwner(Type settingsType)
    {
        lock (this.sync)
        {
            return this.settings.GetValueOrDefault(settingsType);
        }
    }

    /// <summary>
    /// Removes all extensions (for tests).
    /// </summary>
    public void Clear()
    {
        lock (this.sync)
        {
            this.extensions.Clear();
            this.assemblies.Clear();
            this.settings.Clear();
        }
    }

    private void AddAssemblyInternal(Assembly assembly)
    {
        if (!this.assemblies.Contains(assembly))
        {
            this.assemblies.Add(assembly);
        }
    }
}
