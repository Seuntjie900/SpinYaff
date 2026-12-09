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
using System.ComponentModel;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the extensions of the forum.
/// </summary>
public static class ForumExtensionServiceCollectionExtensions
{
    /// <summary>
    /// Registers an extension of the forum: its services, its parts (<see cref="IForumExtension.ConfigureForum"/>) and
    /// its assembly, which is scanned like the assemblies of the forum (no <c>SpinYaff*.dll</c> file name needed).
    /// </summary>
    /// <example>
    /// <code>
    /// builder.Services.AddYafCore(builder.Configuration, "/")
    ///        .AddForumExtension&lt;ContentExtension&gt;();
    /// </code>
    /// </example>
    /// <typeparam name="T">The extension.</typeparam>
    /// <param name="services">The services.</param>
    /// <returns>The services.</returns>
    public static IServiceCollection AddForumExtension<T>(this IServiceCollection services)
        where T : IForumExtension, new()
    {
        return services.AddForumExtension(new T());
    }

    /// <summary>
    /// Registers an extension of the forum (see <see cref="AddForumExtension{T}(IServiceCollection)"/>).
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="extension">The extension.</param>
    /// <param name="registry">The registry, the registry of the application when null.</param>
    /// <returns>The services.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IServiceCollection AddForumExtension(
        this IServiceCollection services,
        IForumExtension extension,
        ForumExtensionRegistry registry = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(extension);

        registry ??= ForumExtensionRegistry.Default;

        if (!registry.Add(extension))
        {
            return services;
        }

        services.AddSingleton(extension);

        var configuration = services.LastOrDefault(d => d.ServiceType == typeof(IConfiguration))?.ImplementationInstance
                                as IConfiguration;

        extension.ConfigureServices(services, configuration);
        extension.ConfigureForum(new ForumExtensionBuilder(extension, services, registry));

        return services;
    }
}
