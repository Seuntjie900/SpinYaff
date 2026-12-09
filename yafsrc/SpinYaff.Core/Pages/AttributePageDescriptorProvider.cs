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
/// The custom pages of a set of assemblies: the classes with a <see cref="ForumPageDescriptorAttribute"/>.
/// </summary>
/// <param name="assemblies">The assemblies.</param>
internal class AttributePageDescriptorProvider(IEnumerable<Assembly> assemblies) : IPageDescriptorProvider
{
    /// <summary>
    /// The assemblies.
    /// </summary>
    private readonly List<Assembly> assemblies = [.. assemblies.Where(a => a is not null && !a.IsDynamic).Distinct()];

    /// <inheritdoc />
    public IEnumerable<PageDescriptor> GetDescriptors()
    {
        return this.assemblies.SelectMany(GetTypes).Where(t => t.IsClass)
            .Select(t => (Type: t, Attribute: t.GetCustomAttribute<ForumPageDescriptorAttribute>(false)))
            .Where(t => t.Attribute is not null).Select(t => t.Attribute.ToDescriptor(t.Type));
    }

    /// <summary>
    /// The types of an assembly that can be loaded.
    /// </summary>
    /// <param name="assembly">The assembly.</param>
    /// <returns>The types.</returns>
    private static IEnumerable<Type> GetTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t is not null);
        }
    }
}
