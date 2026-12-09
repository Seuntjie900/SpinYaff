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

namespace SpinYaff.Tests.TestInfrastructure;

using System.Globalization;

using SpinYaff.Types.Interfaces.Services;

/// <summary>
/// An <see cref="IRequestInfo"/> with settable values.
/// </summary>
public sealed class FakeRequestInfo : IRequestInfo
{
    /// <inheritdoc />
    public string IpAddress { get; set; } = "203.0.113.10";

    /// <inheritdoc />
    public string UserAgent { get; set; } = "Mozilla/5.0 (Windows NT 10.0; Win64; x64)";

    /// <inheritdoc />
    public string Referrer { get; set; }

    /// <inheritdoc />
    public bool IsCrawler { get; set; }

    /// <inheritdoc />
    public CultureInfo Culture { get; set; } = CultureInfo.InvariantCulture;
}
