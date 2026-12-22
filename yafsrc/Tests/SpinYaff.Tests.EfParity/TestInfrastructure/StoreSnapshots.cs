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

namespace SpinYaff.Tests.EfParity.TestInfrastructure;

using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

/// <summary>
/// The results the OrmLite stores gave in the parity tests, per provider (50-14): the expected values of the EF stores
/// after OrmLite was removed. A run (result, error, rows of the tables, repository events) is stored per call of
/// <see cref="ParityForum.RunAsync{TResult}(Func{SpinYaff.Core.Context.BoardContext, Task{TResult}}, string[])"/>, under the
/// name of the test and the number of the call in it.
/// <para>
/// The dates near the time the fixture seeded its forum (<see cref="RecentWindow"/>) depend on the day of the run: they
/// are stored as an offset to that time and compared with a tolerance (the result), or as <c>&lt;recent&gt;</c> (the
/// rows). Other dates are stored as they are, with the seed time of the run (<c>reference</c>): the dates up to
/// <see cref="RelatedWindow"/> away from it may have been made from the time of the run too (e.g. a topic posted 60
/// days ago): such a date matches as it is (a date of the test) or moved by the time between the two seeds. The values
/// the forum makes at random (Guids, password hashes, security stamps) are masked in the rows and only compared by
/// their kind in the result.
/// </para>
/// <para>
/// <c>YAF_TEST_RECORD=1</c> wrote them on the OrmLite engine, before 50-14 removed it; it writes the EF run (an intended change).
/// </para>
/// </summary>
public static class StoreSnapshots
{
    /// <summary>
    /// The dates this close to the seed time are relative to it.
    /// </summary>
    public readonly static TimeSpan RecentWindow = TimeSpan.FromDays(3);

    /// <summary>
    /// The dates this close to the seed time were made from the time of the run.
    /// </summary>
    public readonly static TimeSpan RelatedWindow = TimeSpan.FromDays(400);

    /// <summary>
    /// The columns and members whose values the forum makes at random.
    /// </summary>
    public readonly static HashSet<string> RandomColumns =
        new(["PasswordHash", "SecurityStamp", "ConcurrencyStamp"], StringComparer.OrdinalIgnoreCase);

    private const string RecentCell = "<recent>";

    private const string ReferenceKey = "reference";

    private const string RelativePrefix = "R:";

    private readonly static ConcurrentDictionary<string, JsonObject> Files = new();

    private readonly static ConcurrentDictionary<string, int> Calls = new();

    private readonly static Regex DateCell = new(
        @"^(\d{4}-\d{2}-\d{2}[ T]\d{2}:\d{2}|\d{2}/\d{2}/\d{4} \d{2}:\d{2})",
        RegexOptions.Compiled);

    /// <summary>
    /// Gets a value indicating whether the runs are recorded as the expected ones (<c>YAF_TEST_RECORD=1</c>): the runs
    /// of OrmLite were recorded before 50-14 removed it; a run is recorded again only for an intended change.
    /// </summary>
    public static bool Recording => Environment.GetEnvironmentVariable("YAF_TEST_RECORD") == "1";

    /// <summary>
    /// The key of the next call of the current test.
    /// </summary>
    /// <returns>The file (the fixture) and the key in it.</returns>
    public static (string File, string Key) NextKey()
    {
        var test = TestContext.CurrentContext.Test;
        var name = test.FullName;
        var call = Calls.AddOrUpdate(name, 0, (_, n) => n + 1);

        return (test.ClassName![(test.ClassName!.LastIndexOf('.') + 1)..], $"{name[(test.ClassName.Length + 1)..]}#{call}");
    }

    /// <summary>
    /// Records a run.
    /// </summary>
    public static void Record<TResult>(
        (string File, string Key) key,
        EngineRun<TResult> run,
        DateTime reference,
        TimeSpan elapsed)
    {
        var file = Files.GetOrAdd(key.File, Load);

        var node = new JsonObject
                       {
                           [ReferenceKey] = reference.ToString("O", CultureInfo.InvariantCulture),
                           ["error"] = run.Error?.GetType().FullName,
                           ["elapsed"] = (int)Math.Ceiling(elapsed.TotalSeconds),
                           ["result"] = run.Error == null
                                            ? JsonSerializer.SerializeToNode(run.Result, Options(reference))
                                            : null,
                           ["rows"] = new JsonObject(
                               run.Rows.Select(
                                   r => KeyValuePair.Create(
                                       r.Key,
                                       (JsonNode)new JsonArray([.. MaskRows(r.Value, reference).Select(row => (JsonNode)WithoutSearchVector(row))])))),
                           ["events"] = new JsonArray([.. run.Events.Select(e => (JsonNode)e)])
                       };

        lock (file)
        {
            file[key.Key] = node;

            var path = PathOf(key.File);

            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            File.WriteAllText(path, file.ToJsonString(WriteOptions));
        }
    }

    /// <summary>
    /// Reads the run recorded for a call.
    /// </summary>
    /// <returns>The run (its rows masked, its dates moved to the seed time of this run), the time the call took from
    /// the seed when it was recorded.</returns>
    public static (EngineRun<TResult> Run, TimeSpan Elapsed, DateTime Recorded) Read<TResult>((string File, string Key) key, DateTime reference)
    {
        var file = Files.GetOrAdd(key.File, Load);

        JsonNode node;

        lock (file)
        {
            node = file[key.Key];
        }

        if (node == null)
        {
            Assert.Inconclusive(
                $"No recorded result for {key.Key} in {PathOf(key.File)} ({DatabaseServer.Current.Name}).");
        }

        var recorded = DateTime.Parse(
            node![ReferenceKey]!.GetValue<string>(),
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);

        var error = node["error"]?.GetValue<string>();
        var result = error == null && node["result"] != null
                         ? node["result"].Deserialize<TResult>(Options(reference))
                         : default;

        var rows = node["rows"]!.AsObject().ToDictionary(
            r => r.Key,
            r => MaskRows([.. r.Value!.AsArray().Select(v => v!.GetValue<string>())], recorded));

        var events = node["events"]!.AsArray().Select(v => v!.GetValue<string>()).ToList();

        return (new EngineRun<TResult>("OrmLite (recorded)", result, error == null ? null : new RecordedError(error), rows, events),
                TimeSpan.FromSeconds(node["elapsed"]?.GetValue<int>() ?? 0),
                recorded);
    }

    /// <summary>
    /// Replaces the recent dates of the rows by <c>&lt;recent&gt;</c>, and the values made at random by
    /// <c>&lt;guid&gt;</c> or <c>&lt;random&gt;</c>.
    /// </summary>
    public static List<string> MaskRows(List<string> rows, DateTime reference)
    {
        return [.. rows.Select(
            row => string.Join(
                ParityResult.Separator,
                row.Split(ParityResult.Separator).Select(cell => MaskCell(cell, reference))))
            .Order(StringComparer.Ordinal)];
    }

    /// <summary>
    /// The row without the full text column of PostgreSQL: the database computes it, the comparison leaves it out.
    /// </summary>
    private static string WithoutSearchVector(string row)
    {
        return string.Join(
            ParityResult.Separator,
            row.Split(ParityResult.Separator).Where(cell => !cell.StartsWith("SearchVector=", StringComparison.Ordinal)));
    }

    private static string MaskCell(string cell, DateTime reference)
    {
        var separator = cell.IndexOf('=');

        if (separator < 0)
        {
            return cell;
        }

        var name = cell[..(separator + 1)];
        var value = cell[(separator + 1)..];

        if (RandomColumns.Contains(name[..^1]) && value != "null")
        {
            return $"{name}<random>";
        }

        if (Guid.TryParse(value, out _))
        {
            return $"{name}<guid>";
        }

        var offset = RelatedOffset(value, reference);

        if (offset == null)
        {
            return cell;
        }

        // a date further away is compared with the seed times of both runs (ParityResult.ShouldBeTheSame)
        return offset.Value.Duration() <= RecentWindow ? $"{name}{RecentCell}" : cell;
    }

    /// <summary>
    /// The offset of a date (as text) made from the time of a run to its seed time.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <param name="reference">The seed time of the run.</param>
    /// <returns>The offset, or null when the text is no such date.</returns>
    public static TimeSpan? RelatedOffset(string value, DateTime reference)
    {
        if (value == null
            || !DateCell.IsMatch(value)
            || !DateTime.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                out var date)
            || (date - reference).Duration() > RelatedWindow)
        {
            return null;
        }

        return date - reference;
    }

    private static JsonObject Load(string file)
    {
        var path = PathOf(file);

        return File.Exists(path) ? JsonNode.Parse(File.ReadAllText(path))!.AsObject() : [];
    }

    private static string PathOf(string file, [CallerFilePath] string source = "")
    {
        return Path.Combine(
            Path.GetDirectoryName(Path.GetDirectoryName(source))!,
            "Snapshots",
            DatabaseServer.Current.Name,
            $"{file}.json");
    }

    private readonly static JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static JsonSerializerOptions Options(DateTime reference)
    {
        return new JsonSerializerOptions
                   {
                       IncludeFields = true,
                       Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                       ReferenceHandler = ReferenceHandler.IgnoreCycles,
                       NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
                       Converters = { new RelativeDateConverter(reference), new PlainObjectConverter() }
                   };
    }

    /// <summary>
    /// The dates near the reference as an offset to it.
    /// </summary>
    private sealed class RelativeDateConverter(DateTime reference) : JsonConverter<DateTime>
    {
        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var text = reader.GetString()!;

            return text.StartsWith(RelativePrefix, StringComparison.Ordinal)
                       ? reference.AddMilliseconds(double.Parse(text[RelativePrefix.Length..], CultureInfo.InvariantCulture))
                       : DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        }

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        {
            var utc = value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value;
            var offset = utc - reference;

            writer.WriteStringValue(
                offset.Duration() <= RecentWindow
                    ? $"{RelativePrefix}{Math.Round(offset.TotalMilliseconds).ToString(CultureInfo.InvariantCulture)}"
                    : value.ToString("O", CultureInfo.InvariantCulture));
        }
    }
}

/// <summary>
/// A value of the type <see cref="object"/> as the .NET value of its JSON (a bool, a string, an int, a long or a double, a
/// list): the results of a type like <c>object[]</c> compare with the values of the stores.
/// </summary>
internal sealed class PlainObjectConverter : JsonConverter<object>
{
    public override object Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.True:
                return true;
            case JsonTokenType.False:
                return false;
            case JsonTokenType.String:
                return reader.GetString();
            case JsonTokenType.Number:
                if (reader.TryGetInt32(out var number))
                {
                    return number;
                }

                return reader.TryGetInt64(out var big) ? big : reader.GetDouble();
            case JsonTokenType.StartArray:
                var list = new List<object>();

                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                {
                    list.Add(this.Read(ref reader, typeToConvert, options));
                }

                return list;
            default:
                return JsonElement.ParseValue(ref reader);
        }
    }

    public override void Write(Utf8JsonWriter writer, object value, JsonSerializerOptions options)
    {
        JsonSerializer.Serialize(writer, value, value.GetType(), options);
    }
}

/// <summary>
/// The error of a recorded run: only its type is recorded.
/// </summary>
/// <param name="typeName">The full name of the type of the exception.</param>
public sealed class RecordedError(string typeName) : Exception(typeName)
{
    /// <summary>
    /// Gets the full name of the type of the exception.
    /// </summary>
    public string TypeName { get; } = typeName;
}
