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

namespace SpinYaff.Core.Services.Localization;

using System;
using System.Reflection;
using System.Text.Json;

using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Language;

/// <summary>
/// The language files of an extension as embedded resources of its assembly (preferred for a NuGet package or a
/// Razor class library), e.g. <c>&lt;EmbeddedResource Include="languages\*.json" /&gt;</c> gives the resources
/// <c>&lt;RootNamespace&gt;.languages.german.json</c>.
/// </summary>
/// <param name="assembly">The assembly.</param>
/// <param name="prefix">The prefix of the resource names, e.g. <c>Content.languages</c>.</param>
/// <param name="name">The name of the source (the module), the name of the assembly when null.</param>
public class EmbeddedLanguageResourceSource(Assembly assembly, string prefix, string name = null) : ILanguageResourceSource
{
    /// <summary>
    /// Gets the assembly.
    /// </summary>
    public Assembly Assembly { get; } = assembly ?? throw new ArgumentNullException(nameof(assembly));

    /// <inheritdoc />
    public string Name { get; } = name ?? assembly.GetName().Name;

    /// <inheritdoc />
    public LanguageResource Load(string languageFile)
    {
        var resourceName = this.GetResourceName(languageFile);

        if (resourceName is null)
        {
            return null;
        }

        using var stream = this.Assembly.GetManifestResourceStream(resourceName);

        return stream is null ? null : JsonSerializer.Deserialize<LanguageResource>(stream, JsonDefaults.Default);
    }

    /// <inheritdoc />
    public string GetVersion(string languageFile)
    {
        // the resources change with the assembly
        return this.GetResourceName(languageFile) is null ? "-" : this.Assembly.ManifestModule.ModuleVersionId.ToString("N");
    }

    /// <summary>
    /// The name of the resource of a language file (the case is ignored), null if there is none.
    /// </summary>
    private string GetResourceName(string languageFile)
    {
        if (languageFile.IsNotSet())
        {
            return null;
        }

        var expected = prefix.IsSet() ? $"{prefix}.{languageFile}" : languageFile;

        return Array.Find(
            this.Assembly.GetManifestResourceNames(),
            n => n.Equals(expected, StringComparison.OrdinalIgnoreCase));
    }
}
