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

/// <summary>
/// The user of the current request as <see cref="IForumActor"/>.
/// Page-scoped data (forum, topic of the page) is added here only where a service needs it.
/// </summary>
public interface ICurrentForumUser : IForumActor
{
    /// <summary>
    /// Gets the id of the forum of the current page (0 when the page has no forum).
    /// </summary>
    int PageForumId { get; }

    /// <summary>
    /// Gets the rights of the user in the forum of the current page, as the page load read them
    /// (<c>null</c> when the page has no forum).
    /// </summary>
    Objects.ForumRights PageForumRights { get; }
}
