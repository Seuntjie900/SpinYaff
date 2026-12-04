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

using Npgsql;

/// <summary>
/// The PostgreSQL server of the tests: the connection string is in the environment variable <c>YAF_TEST_POSTGRES</c>
/// (without a database), by default a local server on port 55432
/// (<c>docker run -d -p 55432:5432 -e POSTGRES_PASSWORD=yafpass postgres:17-alpine</c>).
/// Each fixture works on its own database. Without a server the tests are ignored.
/// </summary>
public static class PostgreSqlTestServer
{
    /// <summary>
    /// The default connection string.
    /// </summary>
    public const string DefaultConnectionString = "Host=localhost;Port=55432;Username=postgres;Password=yafpass";

    /// <summary>
    /// Gets the connection string of the server.
    /// </summary>
    public static string ConnectionString =>
        Environment.GetEnvironmentVariable("YAF_TEST_POSTGRES") is { Length: > 0 } value ? value : DefaultConnectionString;

    /// <summary>
    /// Creates a new empty database, or ignores the test when there is no server.
    /// </summary>
    /// <param name="prefix">The prefix of the database name.</param>
    /// <returns>The connection string of the database.</returns>
    public static string CreateDatabase(string prefix)
    {
        var name = $"{prefix}_{Guid.NewGuid():N}"[..Math.Min(prefix.Length + 33, 63)].ToLowerInvariant();

        try
        {
            using var connection = new NpgsqlConnection(ConnectionString);
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = $"CREATE DATABASE \"{name}\"";
            command.ExecuteNonQuery();
        }
        catch (NpgsqlException exception)
        {
            Assert.Ignore($"No PostgreSQL server for the EF parity tests ({exception.Message}).");
        }
        catch (System.Net.Sockets.SocketException exception)
        {
            Assert.Ignore($"No PostgreSQL server for the EF parity tests ({exception.Message}).");
        }

        return new NpgsqlConnectionStringBuilder(ConnectionString) { Database = name }.ConnectionString;
    }

    /// <summary>
    /// Drops a database of the tests.
    /// </summary>
    /// <param name="connectionString">The connection string of the database.</param>
    public static void DropDatabase(string connectionString)
    {
        if (connectionString == null)
        {
            return;
        }

        var name = new NpgsqlConnectionStringBuilder(connectionString).Database;

        NpgsqlConnection.ClearAllPools();

        using var connection = new NpgsqlConnection(ConnectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)";
        command.ExecuteNonQuery();
    }
}
