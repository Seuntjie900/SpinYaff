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

namespace SpinYaff.Types.Interfaces.Services;

using System.Threading.Tasks;

using SpinYaff.Types.Objects;

/// <summary>
/// Reporting posts to the moderators.
/// </summary>
public interface IMessageReportService
{
    /// <summary>
    /// Reports a message. The actor must be able to read the message and be allowed to report posts
    /// (board setting <c>ReportPostPermissions</c>). The moderators of the forum are e-mailed the
    /// first time a user reports a message (board setting <c>EmailModeratorsOnReportedPost</c>),
    /// reporting it again only counts the report.
    /// </summary>
    /// <param name="actor">The user who reports the message.</param>
    /// <param name="messageId">The message id.</param>
    /// <param name="reportText">The text of the report (can be empty).</param>
    /// <returns>
    /// The result: <see cref="ServiceFailure.NotFound"/> when the message does not exist or the actor cannot read it,
    /// <see cref="ServiceFailure.AccessDenied"/> when the actor may not report posts, a validation error
    /// (<c>REPORTPOST.REPORTTEXT_TOOLONG</c>) when the text is too long.
    /// </returns>
    Task<ServiceResult> ReportAsync(IForumActor actor, int messageId, string reportText);
}
