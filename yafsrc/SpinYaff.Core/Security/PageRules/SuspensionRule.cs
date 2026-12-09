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

namespace SpinYaff.Core.Security.PageRules;

using System;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Models;

/// <summary>
/// A suspended user is sent to the info page; an expired suspension is ended (and the user notified).
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
internal class SuspensionRule(IServiceLocator serviceLocator) : PageSecurityRule(serviceLocator)
{
    /// <inheritdoc />
    public override int Order => 300;

    /// <inheritdoc />
    public override async Task<IActionResult> EvaluateAsync(PageSecurityContext context)
    {
        var board = context.Board;

        if (!board.Globals.IsSuspendCheckEnabled || !board.IsSuspended)
        {
            return null;
        }

        if (this.Get<IDateTimeService>().GetUserDateTime(board.SuspendedUntil)
            > this.Get<IDateTimeService>().GetUserDateTime(DateTime.UtcNow))
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Suspended);
        }

        await this.GetRepository<User>().SuspendAsync(board.PageUserID);

        await this.Get<ISendNotification>().SendUserSuspensionEndedNotificationAsync(board.PageUser);

        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(board.PageUserID));

        return null;
    }
}
