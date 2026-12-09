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

namespace SpinYaff.Core.Security;

/// <summary>
/// What the page security rules check: the page, the board context of the request (user, settings, forum access) and
/// the request.
/// </summary>
public sealed class PageSecurityContext
{
    /// <summary>
    /// Gets the page.
    /// </summary>
    public required PageDescriptor Page { get; init; }

    /// <summary>
    /// Gets the board context of the request (the user, the board settings, the access to the forum of the page).
    /// </summary>
    public required BoardContext Board { get; init; }

    /// <summary>
    /// Gets the request.
    /// </summary>
    public HttpContext Http { get; init; }

    /// <summary>
    /// Gets the board settings.
    /// </summary>
    public SpinYaff.Configuration.BoardSettings Settings => this.Board.BoardSettings;

    /// <summary>
    /// Gets the security of the page.
    /// </summary>
    public PageSecurity Security => this.Page.Security ?? PageSecurity.Default;

    /// <summary>
    /// Gets or sets a value indicating whether the remaining rules and the checks of the page itself are skipped
    /// (an account page: login, register...). A rule sets it and returns null.
    /// </summary>
    public bool SkipPageChecks { get; set; }
}
