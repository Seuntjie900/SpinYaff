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

namespace YAF.Tests.EfParity.TestInfrastructure;

using System.IO;
using System.IO.Compression;
using System.Text;

using Npgsql;

/// <summary>
/// Restores a plain pg_dump (as the snapshots of the upgrade tests) through Npgsql, without psql: the statements end
/// with <c>;</c> at the end of a line, the <c>COPY ... FROM stdin;</c> blocks end with <c>\.</c>,
/// psql meta-commands (<c>\restrict</c>) are skipped.
/// </summary>
public static class PostgreSqlDump
{
    /// <summary>
    /// Finds a snapshot of the upgrade tests.
    /// </summary>
    /// <param name="fileName">The file name, e.g. <c>3.2.19-PostgreSQL.sql.gz</c>.</param>
    /// <returns>The path.</returns>
    public static string FindSnapshot(string fileName)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory != null)
        {
            var path = Path.Combine(directory.FullName, "Tests", "YAFNET.Tests.UpgradeTests", "Snapshots", fileName);

            if (File.Exists(path))
            {
                return path;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("The snapshot of the upgrade tests was not found.", fileName);
    }

    /// <summary>
    /// Restores a gzipped dump into a database.
    /// </summary>
    /// <param name="connectionString">The connection string of an empty database.</param>
    /// <param name="path">The path of the dump (<c>.sql.gz</c>).</param>
    /// <returns>The task.</returns>
    public async static Task RestoreAsync(string connectionString, string path)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        await using var file = File.OpenRead(path);
        await using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip, Encoding.UTF8);

        var statement = new StringBuilder();

        while (await reader.ReadLineAsync() is { } line)
        {
            if (statement.Length == 0)
            {
                if (line.Length == 0 || line.StartsWith("--", StringComparison.Ordinal) || line.StartsWith('\\'))
                {
                    continue;
                }

                if (line.StartsWith("COPY ", StringComparison.Ordinal) && line.EndsWith("FROM stdin;", StringComparison.Ordinal))
                {
                    await CopyAsync(connection, line, reader);
                    continue;
                }
            }

            statement.AppendLine(line);

            if (line.EndsWith(';'))
            {
                await using var command = new NpgsqlCommand(statement.ToString(), connection);
                await command.ExecuteNonQueryAsync();

                statement.Clear();
            }
        }
    }

    private async static Task CopyAsync(NpgsqlConnection connection, string copy, StreamReader reader)
    {
        await using (var writer = await connection.BeginTextImportAsync(copy.TrimEnd(';')))
        {
            while (await reader.ReadLineAsync() is { } line && line != "\\.")
            {
                await writer.WriteAsync(line);
                await writer.WriteAsync('\n');
            }
        }
    }
}
