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
using System.Threading.Tasks;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// An extension of the forum (e.g. a content section of a website): its services, pages, menu entries, texts,
/// policies and settings, and its install and upgrade per board. It is registered explicitly with
/// <c>services.AddForumExtension&lt;T&gt;()</c> (no file name rule), its assembly is scanned like the assemblies of the
/// forum (pages, <c>[ExportService]</c>, Autofac modules, navigation contributors, page security rules).
/// </summary>
public interface IForumExtension
{
    /// <summary>
    /// Gets the name: the prefix of its page keys, language pages, settings and tables (e.g. <c>Content</c>).
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets the version; a higher version than the installed one runs <see cref="UpgradeAsync"/>.
    /// </summary>
    Version Version { get; }

    /// <summary>
    /// Registers services with the service collection of the application (Autofac takes them over).
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="configuration">The configuration of the application, may be null.</param>
    void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    /// <summary>
    /// Registers services with the Autofac container of the forum.
    /// </summary>
    /// <param name="builder">The container builder.</param>
    void ConfigureContainer(ContainerBuilder builder)
    {
    }

    /// <summary>
    /// Adds the parts of the extension to the forum: pages, menu entries, texts, policies, settings, page rules.
    /// </summary>
    /// <param name="forum">The builder.</param>
    void ConfigureForum(IForumExtensionBuilder forum);

    /// <summary>
    /// Installs the extension for a board, once (e.g. creates a forum, a group, settings). It runs after the
    /// forum is installed or upgraded, on the first request.
    /// </summary>
    /// <param name="context">The board and the services.</param>
    /// <returns>A task.</returns>
    Task InstallAsync(IForumExtensionContext context) => Task.CompletedTask;

    /// <summary>
    /// Upgrades the extension for a board from an installed version.
    /// </summary>
    /// <param name="context">The board and the services.</param>
    /// <param name="from">The installed version.</param>
    /// <returns>A task.</returns>
    Task UpgradeAsync(IForumExtensionContext context, Version from) => Task.CompletedTask;
}
