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


namespace SpinYaff.Types.Objects;

using System.Collections.Generic;

/// <summary>
/// A post in the reply graph of a topic (upstream YAF.NET 97e227c697).
/// </summary>
/// <param name="MessageID">The post.</param>
/// <param name="Position">The position of the post in the topic (0 is the first post).</param>
/// <param name="UserID">The author.</param>
/// <param name="UserName">The name of the author.</param>
/// <param name="UserDisplayName">The display name of the author.</param>
/// <param name="Parents">The posts the post replies to or quotes (without the first post of the topic).</param>
public record ConversationPost(
    int MessageID,
    int Position,
    int UserID,
    string UserName,
    string UserDisplayName,
    IReadOnlyList<int> Parents);
