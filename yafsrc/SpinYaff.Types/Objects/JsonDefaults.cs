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

using System.ComponentModel;

using System.Text.Json;
using System.Text.Json.Serialization;

namespace SpinYaff.Types.Objects;

/// <summary>
/// The shared <see cref="JsonSerializerOptions"/> of the forum (System.Text.Json), which replace the settings
/// of Newtonsoft.Json.
/// </summary>
/// <remarks>
/// All presets read JSON as leniently as Newtonsoft.Json did: property names in any case, numbers in strings
/// ("5"), comments and trailing commas. Newtonsoft.Json also read single-quoted strings and property names
/// without quotes, which System.Text.Json can't read.
/// The options are read-only (a change throws an <see cref="InvalidOperationException"/>). To change a setting,
/// copy them: <c>new JsonSerializerOptions(JsonDefaults.Default) { … }</c>.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class JsonDefaults
{
    /// <summary>
    /// Gets the default options: the property names as they are (PascalCase), compact, nulls are written and
    /// the characters that are unsafe in HTML (&lt; &gt; &amp; ' ") and non-ASCII characters are escaped.
    /// </summary>
    public static JsonSerializerOptions Default { get; } = Create(_ => { });

    /// <summary>
    /// Gets the options of the JSON the browser reads (e.g. the responses of the API controllers):
    /// the property names and dictionary keys in camelCase, otherwise as <see cref="Default"/>.
    /// </summary>
    public static JsonSerializerOptions CamelCase { get; } = Create(
        options =>
        {
            options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            options.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
        });

    /// <summary>
    /// Gets the options of JSON files and stored JSON (e.g. the language files, the event log): indented and
    /// only the characters that JSON requires are escaped (<see cref="MinimalJsonEncoder"/>), as Newtonsoft.Json
    /// wrote them: umlauts, emoji, non-breaking spaces and "&lt;" are written as they are, not as escape sequences.
    /// </summary>
    /// <remarks>
    /// Don't write JSON of these options into an HTML page without encoding it, the HTML characters aren't escaped.
    /// </remarks>
    public static JsonSerializerOptions Indented { get; } = Create(
        options =>
        {
            options.WriteIndented = true;
            options.Encoder = MinimalJsonEncoder.Instance;
        });

    /// <summary>
    /// Creates read-only options with the lenient reading of Newtonsoft.Json and the given settings.
    /// </summary>
    /// <param name="configure">Sets the settings of the preset.</param>
    /// <returns>The read-only options.</returns>
    private static JsonSerializerOptions Create(Action<JsonSerializerOptions> configure)
    {
        var options = new JsonSerializerOptions
                          {
                              PropertyNameCaseInsensitive = true,
                              NumberHandling = JsonNumberHandling.AllowReadingFromString,
                              ReadCommentHandling = JsonCommentHandling.Skip,
                              AllowTrailingCommas = true
                          };

        configure(options);

        options.MakeReadOnly(populateMissingResolver: true);

        return options;
    }
}
