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
using System.Reflection;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

using SpinYaff.Core.Security;
using SpinYaff.Types.Notifications;
using SpinYaff.Types.Navigation;

/// <summary>
/// Adds the parts of an extension to the forum (<see cref="IForumExtension.ConfigureForum"/>).
/// </summary>
public interface IForumExtensionBuilder
{
    /// <summary>
    /// Gets the extension.
    /// </summary>
    IForumExtension Extension { get; }

    /// <summary>
    /// Gets the services of the application (Autofac takes them over), for the registrations of other assemblies
    /// (e.g. <c>AddDbContext&lt;TContext&gt;()</c> of <c>SpinYaff.Data.EF</c>).
    /// </summary>
    IServiceCollection Services { get; }

    /// <summary>
    /// Adds the custom pages of an assembly (<c>[ForumPageDescriptor]</c>); the assembly is scanned like the
    /// assemblies of the forum.
    /// </summary>
    /// <param name="assembly">The assembly.</param>
    /// <returns>The builder.</returns>
    IForumExtensionBuilder AddPages(Assembly assembly);

    /// <summary>
    /// Adds the menu entries of a contributor.
    /// </summary>
    /// <typeparam name="T">The contributor.</typeparam>
    /// <returns>The builder.</returns>
    IForumExtensionBuilder AddNavigation<T>()
        where T : INavigationContributor;

    /// <summary>
    /// Adds the language files embedded in an assembly (e.g. <c>Content.languages.german.json</c>).
    /// </summary>
    /// <param name="assembly">The assembly.</param>
    /// <param name="prefix">The prefix of the resource names (e.g. <c>Content.languages</c>).</param>
    /// <returns>The builder.</returns>
    IForumExtensionBuilder AddLanguageResources(Assembly assembly, string prefix);

    /// <summary>
    /// Adds the language files of a folder (e.g. <c>wwwroot/languages/content</c>).
    /// </summary>
    /// <param name="directory">The folder.</param>
    /// <returns>The builder.</returns>
    IForumExtensionBuilder AddLanguageFiles(string directory);

    /// <summary>
    /// Adds authorization policies.
    /// </summary>
    /// <param name="configure">Adds the policies.</param>
    /// <returns>The builder.</returns>
    IForumExtensionBuilder AddPolicies(Action<AuthorizationOptions> configure);

    /// <summary>
    /// Adds settings, stored per board in the registry of the forum as <c>&lt;extension&gt;.&lt;property&gt;</c>
    /// (<see cref="IExtensionSettingsService"/>).
    /// </summary>
    /// <typeparam name="TSettings">The settings (string, int, long, bool, double, enum properties).</typeparam>
    /// <returns>The builder.</returns>
    IForumExtensionBuilder AddSettings<TSettings>()
        where TSettings : class, new();

    /// <summary>
    /// Adds a page security rule.
    /// </summary>
    /// <typeparam name="T">The rule.</typeparam>
    /// <returns>The builder.</returns>
    IForumExtensionBuilder AddPageSecurityRule<T>()
        where T : IPageSecurityRule;

    /// <summary>
    /// Adds notification types (<see cref="INotificationTypeRegistry"/>). Use the name of the extension as the prefix of
    /// the keys (<c>Content.SubmissionApproved</c>): a key the forum or another extension has already fails the start.
    /// </summary>
    /// <param name="types">The types.</param>
    /// <returns>The builder.</returns>
    IForumExtensionBuilder AddNotificationTypes(params NotificationType[] types);

    /// <summary>
    /// Adds the notification types of a provider.
    /// </summary>
    /// <typeparam name="T">The provider.</typeparam>
    /// <returns>The builder.</returns>
    IForumExtensionBuilder AddNotificationTypes<T>()
        where T : INotificationTypeProvider;
}
