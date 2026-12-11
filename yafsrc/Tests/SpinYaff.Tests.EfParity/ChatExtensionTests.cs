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

namespace SpinYaff.Tests.EfParity;

using System.Data.Common;

using Autofac;
using Autofac.Builder;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using SpinYaff.Core.Context;
using SpinYaff.Core.Extensibility;
using SpinYaff.Core.Extensions;
using SpinYaff.Data.EF;
using SpinYaff.Tests.EfParity.TestInfrastructure;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Models;
using SpinYaff.UI.Chat;

/// <summary>
/// 50-15: the chat on its own table (<see cref="ChatDbContext"/>): the migrations create <c>yaf_Chat_Message</c> and
/// the install for a board copies the messages of the table of the YAF.NET 4 chat (<c>yaf_ChatMessage</c>).
/// </summary>
[TestFixture]
[NonParallelizable]
public class ChatExtensionTests
{
    private string database;

    private ForumApplication forum;

    private int adminId;

    private static IYafExtensionDbContextFactory<ChatDbContext> Factory =>
        BoardContext.Current.Get<IYafExtensionDbContextFactory<ChatDbContext>>();

    [OneTimeSetUp]
    public async Task CreateAsync()
    {
        this.database = DatabaseServer.Current.CreateDatabase("yaf_chat");

        // the registrations of the extension, without the static registry of the extensions
        var services = new ServiceCollection();

        new ChatExtension().ConfigureForum(new ForumExtensionBuilder(new ChatExtension(), services, new ForumExtensionRegistry()));

        this.forum = await ForumApplication.InstallAsync(this.database, builder => Register(builder, services));

        this.adminId = BoardContext.Current.GetRepository<User>().GetSingle(u => u.Name == ForumApplication.AdminName).ID;

        // the table of the chat of YAF.NET 4, with messages of board 1 and of a board the forum does not have
        await this.CreateLegacyTableAsync(
            (1, "Hello from 4.x", new DateTime(2025, 1, 2, 3, 4, 5, DateTimeKind.Utc)),
            (1, "Second", new DateTime(2025, 1, 2, 3, 5, 0, DateTimeKind.Utc)),
            (2, "Other board", new DateTime(2025, 1, 3, 0, 0, 0, DateTimeKind.Utc)));

        // what InitializeDb does on every start
        await new ForumExtensionInstaller(BoardContext.Current.ServiceLocator).RunAsync([new ChatExtension()]);
    }

    [OneTimeTearDown]
    public async Task DropAsync()
    {
        if (this.forum != null)
        {
            await this.forum.DisposeAsync();
        }

        DatabaseServer.Current.ClearPools();
        DatabaseServer.Current.DropDatabase(this.database);
    }

    [Test]
    public async Task The_Install_Copies_The_Messages_Of_The_Board_From_The_Chat_Of_YafNet_4()
    {
        await using var db = Factory.CreateDbContext();

        (await db.ForumTableExistsAsync("Chat_Message")).Should().BeTrue();
        (await db.ForumTableExistsAsync("ChatMessage")).Should().BeTrue("the old table is kept");
        (await db.ForumTableExistsAsync("NoSuchTable")).Should().BeFalse();

        var messages = await db.Messages.Where(m => m.Message != "Sent now").OrderBy(m => m.ID).ToListAsync();

        messages.Select(m => (m.BoardId, m.UserId, m.Message)).Should().Equal(
            (1, this.adminId, "Hello from 4.x"),
            (1, this.adminId, "Second"));
        messages[0].Created.Should().Be(new DateTime(2025, 1, 2, 3, 4, 5));

        // the next start does not copy them again (the extension is installed for the board)
        await new ForumExtensionInstaller(BoardContext.Current.ServiceLocator).RunAsync([new ChatExtension()]);

        (await db.Messages.CountAsync(m => m.Message != "Sent now")).Should().Be(2);
    }

    [Test]
    public async Task A_New_Message_Is_Read_With_Its_User()
    {
        await using (var db = Factory.CreateDbContext())
        {
            db.Messages.Add(new ChatMessage { BoardId = 1, UserId = this.adminId, Message = "Sent now", Created = DateTime.UtcNow });

            await db.SaveChangesAsync();
        }

        await using (var db = Factory.CreateDbContext())
        {
            // the query of the chat page
            var latest = await db.Messages.Where(m => m.BoardId == 1)
                             .Join(db.Users, m => m.UserId, u => u.ID, (m, u) => new { Message = m, User = u })
                             .OrderByDescending(x => x.Message.Created)
                             .ThenByDescending(x => x.Message.ID)
                             .Take(ChatRules.MessagesShown)
                             .ToListAsync();

            latest.Select(x => (x.Message.Message, x.User.Name)).First().Should().Be(("Sent now", ForumApplication.AdminName));
        }
    }

    /// <summary>
    /// Registers the services of a service collection (factories only) in the container of the forum.
    /// </summary>
    private static void Register(ContainerBuilder builder, IServiceCollection services)
    {
        foreach (var descriptor in services)
        {
            var factory = descriptor.ImplementationFactory!;

            builder.RegisterComponent(
                RegistrationBuilder.ForDelegate(descriptor.ServiceType, (c, _) => factory(c.Resolve<IServiceProvider>()))
                    .As(descriptor.ServiceType)
                    .SingleInstance()
                    .CreateRegistration());
        }
    }

    /// <summary>
    /// Creates the table <c>yaf_ChatMessage</c> as the chat of YAF.NET 4 created it (OrmLite, <c>CreateTableIfNotExists</c>).
    /// </summary>
    private async Task CreateLegacyTableAsync(params (int BoardId, string Message, DateTime Created)[] rows)
    {
        var server = DatabaseServer.Current;
        var q = server.Quote;

        var (key, text, date) = server.Name switch
        {
            "SqlServer" => ("int identity primary key", "nvarchar(max)", "datetime"),
            "MySql" => ("int auto_increment primary key", "longtext", "datetime"),
            "Sqlite" => ("INTEGER PRIMARY KEY AUTOINCREMENT", "NVARCHAR(8000)", "VARCHAR(8000)"),
            _ => ("serial primary key", "text", "timestamp")
        };

        await using var connection = await server.OpenAsync(this.database);

        await ExecuteAsync(
            connection,
            $"create table {q("yaf_ChatMessage")} ({q("PMessageID")} {key}, {q("UserId")} int not null, {q("BoardId")} int not null, {q("Created")} {date} not null, {q("Message")} {text} not null)");

        foreach (var (boardId, message, created) in rows)
        {
            await ExecuteAsync(
                connection,
                $"insert into {q("yaf_ChatMessage")} ({q("UserId")}, {q("BoardId")}, {q("Created")}, {q("Message")}) values (@user, @board, @created, @message)",
                ("@user", this.adminId),
                ("@board", boardId),
                // OrmLite wrote the dates of SQLite as text
                ("@created", server.Name == "Sqlite" ? created.ToString("yyyy-MM-dd HH:mm:ss.FFFFFFF", System.Globalization.CultureInfo.InvariantCulture) + "Z" : created),
                ("@message", message));
        }
    }

    private static async Task ExecuteAsync(DbConnection connection, string sql, params (string Name, object Value)[] parameters)
    {
        await using var command = connection.CreateCommand();

        command.CommandText = sql;

        foreach (var (name, value) in parameters)
        {
            var parameter = command.CreateParameter();

            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }

        await command.ExecuteNonQueryAsync();
    }
}
