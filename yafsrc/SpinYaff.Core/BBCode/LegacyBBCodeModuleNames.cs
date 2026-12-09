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

namespace SpinYaff.Core.BBCode;

using System;
using System.Linq;

/// <summary>
/// The module classes of custom BBCodes are stored as assembly qualified type names in the BBCode table and in BBCode
/// export files. The forum's assemblies and namespaces were renamed from YAF.* to SpinYaff.*, so a name such as
/// <c>YAF.Web.BBCodes.SpoilerBBCodeModule, YAF.Web</c> is mapped to <c>SpinYaff.Web.BBCodes.SpoilerBBCodeModule, SpinYaff.Web</c>.
/// </summary>
internal static class LegacyBBCodeModuleNames
{
    /// <summary>
    /// The length of the old prefix "YAF.".
    /// </summary>
    private const int LegacyPrefixLength = 4;

    /// <summary>
    /// The old names of the forum's assemblies that can hold a BBCode module.
    /// </summary>
    private static readonly string[] LegacyAssemblies = ["YAF.Web", "YAF.Core", "YAF.Types", "YAF.Configuration"];

    /// <summary>
    /// Maps the old name of a module class of the forum to its current name. Other names (modules of extensions, names
    /// without an assembly) are returned as they are.
    /// </summary>
    /// <param name="moduleClass">The assembly qualified type name, e.g. "YAF.Web.BBCodes.Attach, YAF.Web".</param>
    /// <returns>The current name, e.g. "SpinYaff.Web.BBCodes.Attach, SpinYaff.Web".</returns>
    public static string Map(string moduleClass)
    {
        if (string.IsNullOrWhiteSpace(moduleClass))
        {
            return moduleClass;
        }

        var parts = moduleClass.Split(',');

        if (parts.Length < 2)
        {
            return moduleClass;
        }

        var typeName = parts[0].Trim();
        var assemblyName = parts[1].Trim();

        if (!LegacyAssemblies.Contains(assemblyName, StringComparer.Ordinal)
            || !typeName.StartsWith(assemblyName + ".", StringComparison.Ordinal))
        {
            return moduleClass;
        }

        // the version, culture and public key token of the old assembly (if any) do not match the new one
        return $"SpinYaff.{typeName[LegacyPrefixLength..]}, SpinYaff.{assemblyName[LegacyPrefixLength..]}";
    }
}
