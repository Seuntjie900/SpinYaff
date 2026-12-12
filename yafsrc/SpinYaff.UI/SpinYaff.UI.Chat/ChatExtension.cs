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

using System;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Extensibility;
using SpinYaff.Data.EF;
using SpinYaff.Types.Interfaces;

/// <summary>
/// The chat as an extension of the forum (50-15): its table <c>{qualifier}Chat_Message</c> with its own migrations.
/// Registered in <c>Program.cs</c>, with the hub:
/// <code>
/// builder.Services.AddYafCore(builder.Configuration).AddForumExtension&lt;ChatExtension&gt;();
/// ...
/// app.MapHub&lt;AllChatHub&gt;("/AllChatHub");
/// </code>
/// </summary>
public sealed class ChatExtension : IForumExtension
{
    /// <summary>
    /// The name of the extension (also the prefix of its tables).
    /// </summary>
    public const string ExtensionName = "Chat";

    /// <inheritdoc />
    public string Name => ExtensionName;

    /// <inheritdoc />
    public Version Version => new(1, 0);

    /// <inheritdoc />
    public void ConfigureForum(IForumExtensionBuilder forum)
    {
        forum.AddDbContext<ChatDbContext>();
    }

    /// <inheritdoc />
    public async Task InstallAsync(IForumExtensionContext context)
    {
        // the first start for a board: the messages of the chat of YAF.NET 4 (the table ChatMessage, which it created
        // through the forum's repository) are copied, the old table is kept
        await using var db = context.Get<IYafExtensionDbContextFactory<ChatDbContext>>().CreateDbContext();

        var copied = await db.CopyLegacyMessagesAsync(context.BoardId);

        if (copied > 0)
        {
            context.Get<ILogger<ChatExtension>>().LogInformation(
                "The chat copied {Count} messages of board {BoardId} from the table ChatMessage of YAF.NET 4.",
                copied,
                context.BoardId);
        }
    }
}
