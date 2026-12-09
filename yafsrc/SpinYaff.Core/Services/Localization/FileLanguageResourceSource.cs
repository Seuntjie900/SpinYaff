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
using System.IO;
using System.Text.Json;

using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Language;

/// <summary>
/// The language files of an extension in a folder, e.g. <c>wwwroot/languages/content/german.json</c>.
/// </summary>
/// <param name="name">The name of the source (the module).</param>
/// <param name="directory">The folder of the language files.</param>
public class FileLanguageResourceSource(string name, string directory) : ILanguageResourceSource
{
    /// <inheritdoc />
    public string Name { get; } = name ?? throw new ArgumentNullException(nameof(name));

    /// <summary>
    /// Gets the folder of the language files.
    /// </summary>
    public string Directory { get; } = directory ?? throw new ArgumentNullException(nameof(directory));

    /// <inheritdoc />
    public LanguageResource Load(string languageFile)
    {
        var path = this.GetPath(languageFile);

        if (path is null)
        {
            return null;
        }

        // the stream skips the byte order mark of the files
        using var file = File.OpenRead(path);

        return JsonSerializer.Deserialize<LanguageResource>(file, JsonDefaults.Default);
    }

    /// <inheritdoc />
    public string GetVersion(string languageFile)
    {
        var path = this.GetPath(languageFile);

        return path is null ? "-" : File.GetLastWriteTimeUtc(path).Ticks.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// The path of a language file, null if it does not exist.
    /// </summary>
    private string GetPath(string languageFile)
    {
        if (languageFile.IsNotSet() || languageFile.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return null;
        }

        var path = Path.Combine(this.Directory, languageFile);

        return File.Exists(path) ? path : null;
    }
}
