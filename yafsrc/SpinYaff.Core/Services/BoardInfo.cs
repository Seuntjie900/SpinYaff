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

using Microsoft.AspNetCore.Hosting;

namespace SpinYaff.Core.Services;

using System;
using System.Reflection;

/// <summary>
/// Class provides helper functions related to the forum path and URLs as well as forum version information.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="BoardInfo"/> class.
/// </remarks>
/// <param name="serviceLocator">The service locator.</param>
public class BoardInfo(IServiceLocator serviceLocator) : IHaveServiceLocator
{
    /// <summary>
    /// Gets or sets the ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; } = serviceLocator;

    /// <summary>
    /// Gets the Current YAF Application Version string
    /// </summary>
    public string AppVersionName => this.Get<BoardInfo>().AppVersionNameFromCode();

    /// <summary>
    /// Gets the Current YAF Database Version
    /// </summary>
    public int AppVersion { get; set; } = 1024;

    /// <summary>
    /// Gets the Current YAF Build Date
    /// </summary>
    public DateTime AppVersionDate { get; set; } = new (2026, 12, 17, 09, 11, 41, DateTimeKind.Utc);

    /// <summary>
    /// Creates a string that is the YAF Application Version from a long value
    /// </summary>
    /// <returns>
    /// Application Version String
    /// </returns>
    public string AppVersionNameFromCode()
    {
        return ProductVersion;
    }

    /// <summary>
    /// Gets the version of the forum: the &lt;Version&gt; of Directory.Build.props (tools/set-version.ps1 sets it),
    /// with its pre-release suffix (e.g. 5.0.3-beta) but without the commit the SDK appends (+sha).
    /// </summary>
    private static string ProductVersion { get; } = ReadProductVersion();

    /// <summary>
    /// Reads the version of the forum from the assembly.
    /// </summary>
    /// <returns>The version.</returns>
    private static string ReadProductVersion()
    {
        var assembly = typeof(BoardInfo).Assembly;
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        if (string.IsNullOrWhiteSpace(informational))
        {
            return assembly.GetName().Version?.ToString(3) ?? string.Empty;
        }

        var metadata = informational.IndexOf('+');

        return metadata >= 0 ? informational[..metadata] : informational;
    }

#pragma warning disable CA1822
    /// <summary>
    /// Helper function that creates the URL to the themes folder.
    /// </summary>
    /// <param name="resourceName">Name of the resource.</param>
    /// <returns>
    /// Returns the URL including the themes path
    /// </returns>
    public string GetUrlToContentThemes(string resourceName)
    {
        ArgumentNullException.ThrowIfNull(resourceName);

        return $"/css/themes/{resourceName}";
    }

    /// <summary>
    /// Helper function that creates the URL to the css folder.
    /// </summary>
    /// <param name="resourceName">Name of the resource.</param>6
    /// <returns>System.String.</returns>
    public string GetUrlToCss(string resourceName)
    {
        ArgumentNullException.ThrowIfNull(resourceName);

        return $"~/css/{resourceName}";
    }
#pragma warning restore CA1822

    /// <summary>
    /// Gets complete application external (client-side) URL of the forum. (e.g. https://domain.com/forum
    /// </summary>
    public string ForumBaseUrl
    {
        get
        {
            // No HttpContext is available outside an HTTP request (e.g. background tasks
            // like the digest sender), so fall back to the configured base URL mask.
            var baseUrlMask = this.Get<IHttpContextAccessor>().HttpContext?.Request.BaseUrl()
                               ?? this.Get<BoardSettings>().BaseUrlMask;

            return TreatBaseUrl(baseUrlMask);
        }
    }

    /// <summary>
    /// Gets the web root path.
    /// </summary>
    /// <value>The web root path.</value>
    public string WebRootPath => Config.WebRootPath.IsSet() ? Config.WebRootPath : this.Get<IWebHostEnvironment>().WebRootPath;

    /// <summary>
    /// Treats the base URL.
    /// </summary>
    /// <param name="baseUrl">The base url.</param>
    /// <returns>
    /// The treat base url.
    /// </returns>
    private static string TreatBaseUrl(string baseUrl)
    {
        if (baseUrl.IsNotSet())
        {
            return baseUrl;
        }

        if (baseUrl.EndsWith('/'))
        {
            // remove ending slash...
            baseUrl = baseUrl[..^1];
        }

        return baseUrl;
    }
}