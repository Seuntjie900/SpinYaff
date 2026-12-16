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

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using MimeKit;

using SpinYaff.Types.Objects;

/// <summary>
/// The mail provider: sends the mails of the mail queue. The default sends them to the mail server of the
/// <c>MailConfiguration</c> section (SMTP); <c>services.AddForumMailSender&lt;T&gt;()</c> replaces it, e.g. with the
/// HTTP API of a mail service. It is a single instance and must be thread safe.
/// </summary>
public interface IMailSender
{
    /// <summary>
    /// Gets until when the provider throttles the sending (no mail is sent until then), or null.
    /// </summary>
    DateTimeOffset? PausedUntil { get; }

    /// <summary>
    /// Sends the mails (in one connection or batch, when the provider has them), one after the other.
    /// <paramref name="onResult"/> must get the result of every mail that was tried (with its index): Sent,
    /// Permanent (never sent again), Temporary (sent again later) or Throttled (no mail is sent for a while). The
    /// mails without a result (e.g. after a lost connection or a throttle) are released and sent later. When the
    /// connection or the login fails every mail gets that (temporary) error.
    /// </summary>
    /// <param name="messages">The mails.</param>
    /// <param name="onResult">Gets the index and the result of a mail.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    Task SendAsync(
        IReadOnlyList<MimeMessage> messages,
        Func<int, MailSendResult, Task> onResult,
        CancellationToken cancellationToken = default);
}
