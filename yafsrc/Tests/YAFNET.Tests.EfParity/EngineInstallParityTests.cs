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


namespace YAF.Tests.EfParity;

using System.Text.RegularExpressions;

using Autofac;

using Npgsql;

using YAF.Core.Data;
using YAF.Tests.EfParity.TestInfrastructure;

/// <summary>
/// 50-07: a new install with every store on the EF engine (<c>Data:Engine = EF</c>; the stores without an EF version
/// stay on OrmLite) writes the same rows as an install on OrmLite.
/// </summary>
[TestFixture]
[NonParallelizable]
public class EngineInstallParityTests
{
    /// <summary>
    /// The values of a new install that differ between two installs: dates, keys and hashes of the accounts.
    /// </summary>
    private static readonly Regex Volatile = new(
        @"^(?:\d{2}/\d{2}/\d{4} \d{2}:\d{2}:\d{2}|\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}Z|[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}|AQAAAA.*|[A-Z0-9]{32})$",
        RegexOptions.CultureInvariant);

    [Test]
    public async Task Install_Writes_The_Same_Rows()
    {
        var ormLite = PostgreSqlTestServer.CreateDatabase("yaf_install_ormlite");
        var ef = PostgreSqlTestServer.CreateDatabase("yaf_install_ef");

        await using (await ForumApplication.InstallAsync(ormLite))
        {
        }

        NpgsqlConnection.ClearAllPools();

        var selector = new ParityForum.ParityEngineSelector { Engine = DataEngines.EF };

        await using (await ForumApplication.InstallAsync(ef, builder => builder.RegisterInstance(selector).As<IDataEngineSelector>()))
        {
        }

        NpgsqlConnection.ClearAllPools();

        // the migrations table logs the connection string and the SQL of the migrations
        foreach (var table in (await TablesAsync(ormLite)).Where(t => t != "yaf_Migration"))
        {
            var expected = (await ParityForum.ReadRowsAsync(ormLite, table)).Select(Stable).Order(StringComparer.Ordinal).ToList();
            var actual = (await ParityForum.ReadRowsAsync(ef, table)).Select(Stable).Order(StringComparer.Ordinal).ToList();

            actual.Should().Equal(expected, $"the rows of {table} are the same");
        }
    }

    private static string Stable(string row)
    {
        return string.Join(
            ParityResult.Separator,
            // the generated columns of the full-text search are only in the EF schema (50-11)
            row.Split(ParityResult.Separator).Where(cell => !cell.StartsWith("SearchVector=", StringComparison.Ordinal)).Select(
                cell =>
                {
                    var index = cell.IndexOf('=', StringComparison.Ordinal);

                    return index > 0 && Volatile.IsMatch(cell[(index + 1)..]) ? $"{cell[..index]}=*" : cell;
                }));
    }

    private async static Task<List<string>> TablesAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            "select table_name from information_schema.tables where table_schema = current_schema() and table_type = 'BASE TABLE' order by table_name",
            connection);
        await using var reader = await command.ExecuteReaderAsync();

        var tables = new List<string>();

        while (await reader.ReadAsync())
        {
            tables.Add(reader.GetString(0));
        }

        return tables;
    }
}
