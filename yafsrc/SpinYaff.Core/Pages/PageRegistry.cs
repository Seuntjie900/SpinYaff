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

namespace SpinYaff.Core.Pages;

using System;
using System.Collections.Generic;
using System.Reflection;

using SpinYaff.Types.Pages;

/// <summary>
/// All pages the forum knows, from the <see cref="IPageDescriptorProvider"/>s: the pages of the forum and the custom
/// pages. A key registered twice is an error at startup.
/// </summary>
internal class PageRegistry : IPageRegistry
{
    /// <summary>
    /// The pages by key.
    /// </summary>
    private readonly Dictionary<PageKey, PageDescriptor> byKey = [];

    /// <summary>
    /// The pages of the forum.
    /// </summary>
    private readonly Dictionary<ForumPages, PageDescriptor> byBuiltIn = [];

    /// <summary>
    /// The pages by path.
    /// </summary>
    private readonly Dictionary<string, PageDescriptor> byPath = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new instance of the <see cref="PageRegistry"/> class.
    /// </summary>
    /// <param name="providers">The providers of the pages.</param>
    /// <exception cref="InvalidOperationException">A key is registered twice, or a page has no key.</exception>
    public PageRegistry(IEnumerable<IPageDescriptorProvider> providers)
    {
        ArgumentNullException.ThrowIfNull(providers);

        foreach (var descriptor in providers.SelectMany(p => p.GetDescriptors()))
        {
            this.Add(descriptor);
        }

        this.All = [.. this.byKey.Values];
    }

    /// <summary>
    /// Creates the registry of the pages of the forum and the custom pages (with a
    /// <see cref="ForumPageDescriptorAttribute"/>) in the assemblies, without the container (e.g. at startup).
    /// </summary>
    /// <param name="assemblies">The assemblies with custom pages.</param>
    /// <param name="providers">More providers.</param>
    /// <returns>The registry.</returns>
    public static PageRegistry Create(IEnumerable<Assembly> assemblies, IEnumerable<IPageDescriptorProvider> providers = null)
    {
        return new PageRegistry(
            [
                new BuiltInPageDescriptorProvider(), new AttributePageDescriptorProvider(assemblies ?? []),
                .. providers ?? []
            ]);
    }

    /// <inheritdoc />
    public IReadOnlyCollection<PageDescriptor> All { get; }

    /// <inheritdoc />
    public PageDescriptor Get(PageKey key)
    {
        return this.TryGet(key, out var descriptor)
                   ? descriptor
                   : throw new KeyNotFoundException($"The page '{key}' is not registered.");
    }

    /// <inheritdoc />
    public PageDescriptor Get(ForumPages page)
    {
        return this.byBuiltIn.TryGetValue(page, out var descriptor)
                   ? descriptor
                   : throw new KeyNotFoundException($"The page '{page}' is not a page of the forum, use its key.");
    }

    /// <inheritdoc />
    public bool TryGet(PageKey key, out PageDescriptor descriptor)
    {
        if (key.IsEmpty)
        {
            descriptor = null;
            return false;
        }

        return this.byKey.TryGetValue(key, out descriptor);
    }

    /// <inheritdoc />
    public bool TryGetByPath(string viewEnginePath, out PageDescriptor descriptor)
    {
        if (string.IsNullOrEmpty(viewEnginePath))
        {
            descriptor = null;
            return false;
        }

        return this.byPath.TryGetValue(viewEnginePath.StartsWith('/') ? viewEnginePath : $"/{viewEnginePath}", out descriptor);
    }

    /// <summary>
    /// Adds a page.
    /// </summary>
    /// <param name="descriptor">The page.</param>
    private void Add(PageDescriptor descriptor)
    {
        if (descriptor?.Key.IsEmpty != false)
        {
            throw new InvalidOperationException($"A page without a key was registered ({descriptor?.ModuleName}).");
        }

        if (this.byKey.TryGetValue(descriptor.Key, out var existing))
        {
            throw new InvalidOperationException(
                $"The page '{descriptor.Key}' is registered twice: by {ModuleOf(existing)} and by {ModuleOf(descriptor)}.");
        }

        this.byKey.Add(descriptor.Key, descriptor);
        this.byPath[descriptor.Key.PagePath] = descriptor;

        if (descriptor.IsBuiltIn)
        {
            this.byBuiltIn[descriptor.BuiltIn] = descriptor;
        }
    }

    /// <summary>
    /// The name of the module of a page for the error message.
    /// </summary>
    /// <param name="descriptor">The page.</param>
    /// <returns>The name.</returns>
    private static string ModuleOf(PageDescriptor descriptor)
    {
        return descriptor.ModuleName ?? "the forum";
    }
}
