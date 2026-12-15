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
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

/// <summary>
/// The plugins folder (upstream YAF.NET ff0d0bc077): the class libraries in the folder
/// (<see cref="SpinYaff.Types.Objects.BoardConfiguration.PluginsFolder"/>) that reference the forum are loaded when the
/// application starts, and their <see cref="IForumExtension"/> classes are registered like an extension added with
/// <c>AddForumExtension</c> in <c>Program.cs</c>.
/// </summary>
/// <remarks>
/// A dll in the folder runs with the rights of the forum: only the host should be able to write to the folder.
/// </remarks>
public static class ForumPlugins
{
    /// <summary>
    /// The default folder of the plugins.
    /// </summary>
    public const string DefaultFolder = "Plugins";

    /// <summary>
    /// The loaded plugins.
    /// </summary>
    private static List<Plugin> plugins = [];

    /// <summary>
    /// Gets the loaded plugins.
    /// </summary>
    public static IReadOnlyList<Plugin> Plugins => plugins;

    /// <summary>
    /// Gets the assemblies of the loaded plugins.
    /// </summary>
    public static IEnumerable<Assembly> Assemblies => plugins.Select(p => p.Assembly);

    /// <summary>
    /// Gets the full path of the plugins folder: a relative folder is relative to the content root, an empty one is
    /// <see cref="DefaultFolder"/>.
    /// </summary>
    /// <param name="contentRoot">The content root of the application (the application folder when empty).</param>
    /// <param name="folder">The configured folder.</param>
    /// <returns>The full path.</returns>
    public static string GetFolder(string contentRoot, string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
        {
            folder = DefaultFolder;
        }

        if (string.IsNullOrWhiteSpace(contentRoot))
        {
            contentRoot = AppContext.BaseDirectory;
        }

        return Path.GetFullPath(Path.IsPathRooted(folder) ? folder : Path.Combine(contentRoot, folder));
    }

    /// <summary>
    /// Loads the plugins of a folder and its sub folders (one sub folder per plugin keeps their dependencies apart).
    /// A library that does not reference the forum (a dependency of a plugin) and the assemblies of the application
    /// are not loaded; a plugin is loaded once.
    /// </summary>
    /// <param name="folder">The full path of the folder; a missing folder has no plugins.</param>
    /// <returns>All loaded plugins.</returns>
    public static IReadOnlyList<Plugin> Load(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return plugins;
        }

        var appAssemblies = GetApplicationAssemblyNames();

        var loaded = new List<Plugin>(plugins);

        foreach (var file in Directory.GetFiles(folder, "*.dll", SearchOption.AllDirectories).Order(StringComparer.OrdinalIgnoreCase))
        {
            string assemblyName;

            try
            {
                assemblyName = GetForumPluginName(file);
            }
            catch (BadImageFormatException)
            {
                // no .NET assembly (e.g. a native library of a dependency)
                continue;
            }

            if (assemblyName is null || appAssemblies.Contains(assemblyName)
                                     || loaded.Exists(p => p.Name.Equals(assemblyName, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var assembly = Assembly.LoadFrom(file);

            loaded.Add(new Plugin(assembly, Path.GetDirectoryName(file)));
        }

        plugins = loaded;

        return plugins;
    }

    /// <summary>
    /// Gets the extensions of the loaded plugins: the public, not abstract <see cref="IForumExtension"/> classes with
    /// a constructor without parameters.
    /// </summary>
    /// <returns>A new instance of every extension.</returns>
    public static IEnumerable<IForumExtension> CreateExtensions()
    {
        return CreateExtensions(Assemblies);
    }

    /// <summary>
    /// Gets the extensions of assemblies: the public, not abstract <see cref="IForumExtension"/> classes with a
    /// constructor without parameters.
    /// </summary>
    /// <param name="assemblies">The assemblies.</param>
    /// <returns>A new instance of every extension.</returns>
    public static IEnumerable<IForumExtension> CreateExtensions(IEnumerable<Assembly> assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);

        return assemblies.SelectMany(GetLoadableTypes)
            .Where(
                t => t is { IsClass: true, IsAbstract: false, IsPublic: true } && typeof(IForumExtension).IsAssignableFrom(t)
                     && t.GetConstructor(Type.EmptyTypes) is not null)
            .Select(t => (IForumExtension)Activator.CreateInstance(t));
    }

    /// <summary>
    /// Gets the types of an assembly that can be loaded.
    /// </summary>
    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.Where(t => t is not null);
        }
    }

    /// <summary>
    /// Gets the name of the assembly when it references the forum (a SpinYaff assembly), without loading it.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <returns>The name of the assembly, <c>null</c> when it does not reference the forum.</returns>
    /// <exception cref="BadImageFormatException">The file is no .NET assembly.</exception>
    private static string GetForumPluginName(string file)
    {
        using var stream = File.OpenRead(file);
        using var peReader = new PEReader(stream);

        if (!peReader.HasMetadata)
        {
            throw new BadImageFormatException();
        }

        var reader = peReader.GetMetadataReader();

        if (!reader.IsAssembly)
        {
            throw new BadImageFormatException();
        }

        var referencesForum = reader.AssemblyReferences.Select(r => reader.GetString(reader.GetAssemblyReference(r).Name))
            .Any(name => name.StartsWith("SpinYaff.", StringComparison.OrdinalIgnoreCase));

        return referencesForum ? reader.GetString(reader.GetAssemblyDefinition().Name) : null;
    }

    /// <summary>
    /// Gets the names of the assemblies of the application (they are not loaded a second time from the folder).
    /// </summary>
    private static HashSet<string> GetApplicationAssemblyNames()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") is string trusted)
        {
            foreach (var path in trusted.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                names.Add(Path.GetFileNameWithoutExtension(path));
            }
        }

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var name = assembly.GetName().Name;

            if (name is not null)
            {
                names.Add(name);
            }
        }

        return names;
    }
}

/// <summary>
/// A loaded plugin.
/// </summary>
/// <param name="Assembly">The assembly.</param>
/// <param name="Folder">The folder of the assembly.</param>
public record Plugin(Assembly Assembly, string Folder)
{
    /// <summary>
    /// Gets the name of the assembly.
    /// </summary>
    public string Name => this.Assembly.GetName().Name ?? string.Empty;

    /// <summary>
    /// Gets the folder of the static files of the plugin (wwwroot next to the assembly), served at
    /// <c>/plugins/{name}/</c>.
    /// </summary>
    public string WebRootFolder => Path.Combine(this.Folder, "wwwroot");
}
