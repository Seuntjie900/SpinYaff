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

using System;
using System.Collections.Generic;

using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;

/// <summary>
/// A page of the mail queue (Host &gt; Mail Queue) with the number of mails of each state and the state of the
/// sending.
/// </summary>
/// <param name="Status">The state of the listed mails; -1 for all mails.</param>
/// <param name="Mails">The mails of the page.</param>
/// <param name="Total">The number of mails of the listed state.</param>
/// <param name="Counts">The number of mails of each state.</param>
/// <param name="PausedUntil">The end of the pause of the sending when the mail server throttles it (UTC).</param>
/// <param name="MaxMailsPerHour">The most mails an hour; 0 for no limit.</param>
/// <param name="SentLastHour">The mails sent in the last hour (only with a limit).</param>
public record MailQueueOverview(
    int Status,
    List<MailQueue> Mails,
    int Total,
    Dictionary<MailQueueStatus, int> Counts,
    DateTime? PausedUntil,
    int MaxMailsPerHour,
    int SentLastHour);
