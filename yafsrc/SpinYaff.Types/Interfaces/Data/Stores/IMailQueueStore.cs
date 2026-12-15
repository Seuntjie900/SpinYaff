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

namespace SpinYaff.Types.Interfaces.Data.Stores;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Types.Models;

/// <summary>
/// The queries of the mail queue the generic repository has no form for.
/// </summary>
internal interface IMailQueueStore
{
    /// <summary>
    /// Gets the due mails that wait and are not locked by another sender, the oldest first (next attempt, id).
    /// </summary>
    /// <param name="status">The status of the waiting mails.</param>
    /// <param name="now">The time now (UTC).</param>
    /// <param name="count">The most mails.</param>
    /// <returns>The mails.</returns>
    Task<List<MailQueue>> GetDueAsync(int status, DateTime now, int count);
}
