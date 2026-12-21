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

using SpinYaff.Types.Models;

/// <summary>
/// A page of the moderation log with the users and topics of its entries.
/// </summary>
public class ModerationLogPage
{
    /// <summary>
    /// Gets or sets the entries.
    /// </summary>
    public List<ModerationAction> Actions { get; set; } = [];

    /// <summary>
    /// Gets or sets the number of all entries of the filter.
    /// </summary>
    public long Total { get; set; }

    /// <summary>
    /// Gets or sets the moderators, members and deciders of the entries by id.
    /// </summary>
    public Dictionary<int, User> Users { get; set; } = [];

    /// <summary>
    /// Gets or sets the topics of the entries by id.
    /// </summary>
    public Dictionary<int, Topic> Topics { get; set; } = [];

    /// <summary>
    /// Gets or sets the entries with an open appeal the reader can decide.
    /// </summary>
    public HashSet<int> Decidable { get; set; } = [];
}
