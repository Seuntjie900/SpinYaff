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

namespace SpinYaff.Types.Extensions;

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

using SpinYaff.Types.Objects.Language;

/// <summary>
/// Reads the texts of a page of a language file: a list (an array), or a single text (an object), as the
/// conversion of the old XML language files wrote a page with one text. Writes a list (an array).
/// </summary>
internal class ResourceListConverter : JsonConverter<List<Resource>>
{
    /// <summary>
    /// Reads the texts of a page.
    /// </summary>
    /// <param name="reader">The reader.</param>
    /// <param name="typeToConvert">The type to convert.</param>
    /// <param name="options">The options of the serializer.</param>
    /// <returns>The texts.</returns>
    public override List<Resource> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.StartArray => JsonSerializer.Deserialize<List<Resource>>(ref reader, options),
            JsonTokenType.StartObject => [JsonSerializer.Deserialize<Resource>(ref reader, options)],
            _ => throw new JsonException($"The texts of a page must be an array or an object, not {reader.TokenType}.")
        };
    }

    /// <summary>
    /// Writes the texts of a page as an array.
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <param name="value">The texts.</param>
    /// <param name="options">The options of the serializer.</param>
    public override void Write(Utf8JsonWriter writer, List<Resource> value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();

        value.ForEach(resource => JsonSerializer.Serialize(writer, resource, options));

        writer.WriteEndArray();
    }
}
