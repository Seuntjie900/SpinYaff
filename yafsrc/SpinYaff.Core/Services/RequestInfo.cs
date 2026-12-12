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

namespace SpinYaff.Core.Services;

using SpinYaff.Types.Attributes;

/// <summary>
/// The data of the current HTTP request, read from <see cref="IHttpContextAccessor"/> when it is used.
/// Outside a request (background tasks) every value is empty, like <see cref="NullRequestInfo"/>.
/// </summary>
[Telemetry.NoServiceActivity]
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class RequestInfo : IRequestInfo
{
    /// <summary>
    /// The HTTP context accessor.
    /// </summary>
    private readonly IHttpContextAccessor httpContextAccessor;

    /// <summary>
    /// Initializes a new instance of the <see cref="RequestInfo"/> class.
    /// </summary>
    /// <param name="httpContextAccessor">The HTTP context accessor.</param>
    public RequestInfo(IHttpContextAccessor httpContextAccessor)
    {
        this.httpContextAccessor = httpContextAccessor;
    }

    /// <inheritdoc />
    public string IpAddress => this.Context?.GetUserRealIPAddress();

    /// <inheritdoc />
    public string UserAgent => this.Context?.Request.Headers.UserAgent.ToString();

    /// <inheritdoc />
    public string Referrer => this.Context?.Request.Headers.Referer.ToString();

    /// <inheritdoc />
    public bool IsCrawler => this.UserAgent is { } userAgent && UserAgentHelper.SearchEngineSpiderName(userAgent);

    /// <inheritdoc />
    public CultureInfo Culture => CultureInfo.CurrentUICulture;

    /// <summary>
    /// Gets the HTTP context, or <c>null</c> outside a request.
    /// </summary>
    private HttpContext Context => this.httpContextAccessor.HttpContext;
}

/// <summary>
/// The request info for code that runs outside a request (background tasks): every value is empty.
/// </summary>
internal sealed class NullRequestInfo : IRequestInfo
{
    /// <summary>
    /// The shared instance.
    /// </summary>
    public static readonly NullRequestInfo Instance = new();

    /// <inheritdoc />
    public string IpAddress => null;

    /// <inheritdoc />
    public string UserAgent => null;

    /// <inheritdoc />
    public string Referrer => null;

    /// <inheritdoc />
    public bool IsCrawler => false;

    /// <inheritdoc />
    public CultureInfo Culture => CultureInfo.InvariantCulture;
}
