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

namespace SpinYaff.Types.Objects.Model;

using System.Collections.Generic;

using SpinYaff.Types.Models;

/// <summary>
/// The private message conversations of a user.
/// </summary>
/// <param name="Users">The users of the conversations (the ones with unread messages first, then the latest).</param>
/// <param name="UnreadCounts">The number of unread messages by the user id of the sender.</param>
/// <param name="LastMessages">The last message of each conversation by the user id of the other user.</param>
public record PrivateMessageConversations(
    List<User> Users,
    Dictionary<int, int> UnreadCounts,
    Dictionary<int, PrivateMessage> LastMessages);
