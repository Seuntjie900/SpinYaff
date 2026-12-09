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
/// The description of an event log entry, which the logger (DbLogger) saves as JSON, e.g.
/// <c>{"Message":"…","UserIP":"…","Url":"…","UserAgent":"…","ExceptionMessage":"…","ExceptionStackTrace":"…","ExceptionSource":"…"}</c>.
/// Values that are not set (null) are not written. Older entries can be plain text.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public record EventLogDescription
{
    /// <summary>
    /// The options of the saved JSON: compact, without the values that are not set, and the texts as they are
    /// (the pages encode them), as Newtonsoft.Json wrote the entries.
    /// </summary>
    private static readonly JsonSerializerOptions WriteOptions = CreateWriteOptions();

    /// <summary>
    /// Gets the message.
    /// </summary>
    public string Message { get; init; }

    /// <summary>
    /// Gets the IP address of the user.
    /// </summary>
    public string UserIP { get; init; }

    /// <summary>
    /// Gets the url of the request.
    /// </summary>
    public string Url { get; init; }

    /// <summary>
    /// Gets the user agent of the request.
    /// </summary>
    public string UserAgent { get; init; }

    /// <summary>
    /// Gets the message of the exception.
    /// </summary>
    public string ExceptionMessage { get; init; }

    /// <summary>
    /// Gets the stack trace of the exception.
    /// </summary>
    public string ExceptionStackTrace { get; init; }

    /// <summary>
    /// Gets the source of the exception.
    /// </summary>
    public string ExceptionSource { get; init; }

    /// <summary>
    /// Gets the JSON of the description, as it is saved in the event log.
    /// </summary>
    /// <returns>The JSON.</returns>
    public string ToJson()
    {
        return JsonSerializer.Serialize(this, WriteOptions);
    }

    /// <summary>
    /// Reads the description of an event log entry.
    /// </summary>
    /// <param name="description">The saved description.</param>
    /// <param name="result">The description, if it is a JSON object.</param>
    /// <returns>False if the description is not a JSON object (e.g. the plain text of an older entry) or a value of
    /// it is not a text.</returns>
    public static bool TryParse(string description, out EventLogDescription result)
    {
        result = null;

        if (string.IsNullOrWhiteSpace(description) || !description.TrimStart().StartsWith('{'))
        {
            return false;
        }

        try
        {
            result = JsonSerializer.Deserialize<EventLogDescription>(description, JsonDefaults.Default);

            return result is not null;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Creates the options of the saved JSON.
    /// </summary>
    /// <returns>The read-only options.</returns>
    private static JsonSerializerOptions CreateWriteOptions()
    {
        var options = new JsonSerializerOptions(JsonDefaults.Default)
                          {
                              DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                              Encoder = MinimalJsonEncoder.Instance
                          };

        options.MakeReadOnly(populateMissingResolver: true);

        return options;
    }
}
