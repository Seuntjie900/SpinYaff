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

using SpinYaff.Configuration;
using SpinYaff.Core.Context;
using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;

/// <summary>
/// A message of the chat: the table <c>{qualifier}Chat_Message</c> of the extension (<see cref="ChatDbContext"/>).
/// </summary>
public class ChatMessage
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the user id (the forum's <c>User</c> table).
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Gets or sets the board id.
    /// </summary>
    public int BoardId { get; set; }

    /// <summary>
    /// Gets or sets the time (UTC).
    /// </summary>
    public DateTime Created { get; set; }

    /// <summary>
    /// Gets or sets the message.
    /// </summary>
    public string Message { get; set; }

    /// <summary>
    /// Gets the time as the board shows it (not stored).
    /// </summary>
    /// <value>The date time.</value>
    public string DateTime =>
        BoardContext.Current.Get<BoardSettings>().ShowRelativeTime
            ? this.Created.ToRelativeTime()
            : BoardContext.Current.Get<IDateTimeService>().Format(DateTimeFormat.Both, this.Created);
}
