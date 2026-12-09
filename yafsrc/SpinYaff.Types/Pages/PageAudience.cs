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

namespace SpinYaff.Types.Pages;

/// <summary>
/// Who can open a page.
/// </summary>
public enum PageAudience
{
    /// <summary>
    /// Everyone, also guests (unless the board requires a login and the page is protected).
    /// </summary>
    Everyone,

    /// <summary>
    /// Registered users.
    /// </summary>
    Registered,

    /// <summary>
    /// The moderators (of the forum of the page, or of any forum) and the admins.
    /// </summary>
    Moderator,

    /// <summary>
    /// The admins of the board (with the access to the page, see <see cref="PageSecurity.AdminPageAccessGrantable"/>).
    /// </summary>
    Admin,

    /// <summary>
    /// The host admins.
    /// </summary>
    HostAdmin
}
