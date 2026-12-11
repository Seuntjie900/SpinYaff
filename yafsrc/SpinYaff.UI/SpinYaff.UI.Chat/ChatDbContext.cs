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

namespace SpinYaff.UI.Chat;

using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

using SpinYaff.Data.EF;
using SpinYaff.Data.EF.Sqlite;
using SpinYaff.Types.Models;

/// <summary>
/// The table of the chat (50-15): <c>{qualifier}Chat_Message</c>, with its own migrations (<c>Migrations</c>), and the
/// forum's <c>User</c> table to join (read-only).
/// </summary>
/// <param name="options">The options.</param>
public sealed class ChatDbContext(DbContextOptions<ChatDbContext> options) : YafExtensionDbContext(options)
{
    /// <summary>
    /// Gets the messages.
    /// </summary>
    public DbSet<ChatMessage> Messages => this.Set<ChatMessage>();

    /// <summary>
    /// Gets the members of the forum (read-only).
    /// </summary>
    public DbSet<User> Users => this.Set<User>();

    /// <inheritdoc />
    protected override void OnExtensionModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ChatMessage>(
            message =>
            {
                message.ToTable("Message");
                message.HasKey(m => m.ID);
                message.Property(m => m.Message).IsRequired();

                // the latest messages of a board
                message.HasIndex(m => new { m.BoardId, m.Created });

                // no foreign key to the user: the forum deletes its users without knowing the tables of the extensions
                // (SQLite runs without foreign keys, the other databases would refuse the delete); the page joins the
                // messages with the users, the messages of a deleted user are not shown
            });
    }

    /// <summary>
    /// Copies the messages of a board from the table of the chat of YAF.NET 4 (<c>{qualifier}ChatMessage</c>, created
    /// through the forum's repository), if the database has it.
    /// </summary>
    /// <param name="boardId">The board.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>The number of messages copied.</returns>
    internal async Task<int> CopyLegacyMessagesAsync(int boardId, CancellationToken token = default)
    {
        if (!await this.ForumTableExistsAsync("ChatMessage", token))
        {
            return 0;
        }

        var sql = this.GetService<ISqlGenerationHelper>();
        var columns = string.Join(", ", new[] { "UserId", "BoardId", "Created", "Message" }.Select(c => sql.DelimitIdentifier(c)));

        var copy = $"insert into {this.ForumTable("Chat_Message")} ({columns}) select {columns} from {this.ForumTable("ChatMessage")} " +
                   $"where {sql.DelimitIdentifier("BoardId")} = {{0}} order by {sql.DelimitIdentifier("PMessageID")}";

        // the names are fixed and delimited by the provider, the board is a parameter
#pragma warning disable S2077
        return await this.Database.ExecuteSqlRawAsync(copy, [boardId], token);
#pragma warning restore S2077
    }
}

/// <summary>
/// The context of <c>dotnet ef migrations add</c> (the migrations run on every provider, see
/// <see cref="YafExtensionMigration"/>):
/// <code>
/// dotnet ef migrations add &lt;Name&gt; -p SpinYaff.UI/SpinYaff.UI.Chat -s SpinYaff.UI/SpinYaff.UI.Chat -o Migrations
/// </code>
/// Then change the base class of the new migration to <see cref="YafExtensionMigration"/>.
/// </summary>
internal sealed class ChatDesignTimeFactory : IDesignTimeDbContextFactory<ChatDbContext>
{
    /// <inheritdoc />
    public ChatDbContext CreateDbContext(string[] args)
    {
        return new ChatDbContext(SqliteYafDesignTime.CreateOptions<ChatDbContext>(ChatExtension.ExtensionName));
    }
}
