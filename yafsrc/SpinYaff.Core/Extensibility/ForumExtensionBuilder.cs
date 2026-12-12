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
using System.Reflection;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.Extensions.DependencyInjection;

using SpinYaff.Core.Security;
using SpinYaff.Core.Security.Authorization;
using SpinYaff.Core.Services.Localization;
using SpinYaff.Types.Navigation;
using SpinYaff.Types.Notifications;

/// <summary>
/// Adds the parts of an extension to the services and the registry of the extensions.
/// </summary>
/// <param name="extension">The extension.</param>
/// <param name="services">The services.</param>
/// <param name="registry">The registry.</param>
[EditorBrowsable(EditorBrowsableState.Never)]
internal sealed class ForumExtensionBuilder(IForumExtension extension, IServiceCollection services, ForumExtensionRegistry registry)
    : IForumExtensionBuilder
{
    /// <inheritdoc />
    public IForumExtension Extension { get; } = extension ?? throw new ArgumentNullException(nameof(extension));

    /// <inheritdoc />
    public IServiceCollection Services { get; } = services;

    /// <inheritdoc />
    public IForumExtensionBuilder AddPages(Assembly assembly)
    {
        registry.AddAssembly(assembly);

        // the pages and views of the assembly (a Razor class library): an application part, unless the website
        // references it already (then ASP.NET Core found it)
        this.Services.AddMvcCore().ConfigureApplicationPartManager(
            manager =>
            {
                if (manager.ApplicationParts.OfType<AssemblyPart>().Any(p => p.Assembly == assembly))
                {
                    return;
                }

                foreach (var part in ApplicationPartFactory.GetApplicationPartFactory(assembly).GetApplicationParts(assembly))
                {
                    manager.ApplicationParts.Add(part);
                }
            });

        return this;
    }

    /// <inheritdoc />
    public IForumExtensionBuilder AddNavigation<T>()
        where T : INavigationContributor
    {
        // the contributors of the scanned assemblies are registered by the forum
        registry.AddAssembly(typeof(T).Assembly);
        return this;
    }

    /// <inheritdoc />
    public IForumExtensionBuilder AddLanguageResources(Assembly assembly, string prefix)
    {
        this.Services.AddSingleton<ILanguageResourceSource>(new EmbeddedLanguageResourceSource(assembly, prefix, this.Extension.Name));
        return this;
    }

    /// <inheritdoc />
    public IForumExtensionBuilder AddLanguageFiles(string directory)
    {
        this.Services.AddSingleton<ILanguageResourceSource>(new FileLanguageResourceSource(this.Extension.Name, directory));
        return this;
    }

    /// <inheritdoc />
    public IForumExtensionBuilder AddPolicies(Action<AuthorizationOptions> configure)
    {
        this.Services.AddForumAuthorization(configure);
        return this;
    }

    /// <inheritdoc />
    public IForumExtensionBuilder AddSettings<TSettings>()
        where TSettings : class, new()
    {
        registry.AddSettings(typeof(TSettings), this.Extension);
        return this;
    }

    /// <inheritdoc />
    public IForumExtensionBuilder AddPageSecurityRule<T>()
        where T : IPageSecurityRule
    {
        // the rules of the scanned assemblies are registered by the forum
        registry.AddAssembly(typeof(T).Assembly);
        return this;
    }

    /// <inheritdoc />
    public IForumExtensionBuilder AddNotificationTypes(params NotificationType[] types)
    {
        ArgumentNullException.ThrowIfNull(types);

        this.Services.AddSingleton<INotificationTypeProvider>(new SpinYaff.Core.Notifications.NotificationTypeList([.. types]));
        return this;
    }

    /// <inheritdoc />
    public IForumExtensionBuilder AddNotificationTypes<T>()
        where T : INotificationTypeProvider
    {
        // the providers of the scanned assemblies are registered by the forum
        registry.AddAssembly(typeof(T).Assembly);
        return this;
    }
}
