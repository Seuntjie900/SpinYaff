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

namespace SpinYaff.Types.Interfaces.Services;

using SpinYaff.Types.Objects.Language;

/// <summary>
/// The texts of an extension: a language file (<c>english.json</c>, <c>german.json</c>...) in the format of the
/// language files of the forum, from files or embedded resources. The pages of the sources are added to the pages of
/// the forum when a language is loaded; a page of the forum is never replaced.
/// </summary>
public interface ILanguageResourceSource
{
    /// <summary>
    /// Gets the name of the source (the module of the extension), for the warnings and the language editor.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Loads a language file of the source.
    /// </summary>
    /// <param name="languageFile">The name of the language file, e.g. <c>german.json</c>.</param>
    /// <returns>The texts, or null when the source has no such file.</returns>
    LanguageResource Load(string languageFile);

    /// <summary>
    /// The version of a language file of the source (e.g. the time it was written), a part of the cache key of the
    /// language: a changed file is read again.
    /// </summary>
    /// <param name="languageFile">The name of the language file.</param>
    /// <returns>The version.</returns>
    string GetVersion(string languageFile);
}
