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

using System.ComponentModel;

using System.Globalization;

/// <summary>
/// The data of the current HTTP request that services need (logging, spam checks).
/// Outside a request every value is empty.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface IRequestInfo
{
    /// <summary>
    /// Gets the IP address of the client (with trusted proxy headers applied), or <c>null</c>.
    /// </summary>
    string IpAddress { get; }

    /// <summary>
    /// Gets the user agent, or <c>null</c>.
    /// </summary>
    string UserAgent { get; }

    /// <summary>
    /// Gets the referrer, or <c>null</c>.
    /// </summary>
    string Referrer { get; }

    /// <summary>
    /// Gets a value indicating whether the client is a search engine crawler.
    /// </summary>
    bool IsCrawler { get; }

    /// <summary>
    /// Gets the culture of the request.
    /// </summary>
    CultureInfo Culture { get; }
}
