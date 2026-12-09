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

using SpinYaff.Types.Constants;

/// <summary>
/// The identity of a page: its path without the leading slash, e.g. <c>Admin/Users</c> for a page of the forum or
/// <c>Content/Submit</c> for a page of an extension (convention: <c>&lt;Module&gt;/&lt;Page&gt;</c>).
/// The keys are compared without case.
/// </summary>
/// <param name="Value">The key.</param>
public readonly record struct PageKey(string Value)
{
    /// <summary>
    /// The key of a page of the forum (<c>Admin_Users</c> becomes <c>Admin/Users</c>).
    /// </summary>
    /// <param name="page">The page.</param>
    /// <returns>The key.</returns>
    public static PageKey From(ForumPages page)
    {
        return new PageKey(page.ToString().Replace('_', '/'));
    }

    /// <summary>
    /// Gets the page path (<c>/Admin/Users</c>), what <c>asp-page</c> and the link generator use.
    /// </summary>
    public string PagePath => "/" + this.Value;

    /// <summary>
    /// Gets a value indicating whether the key is empty.
    /// </summary>
    public bool IsEmpty => string.IsNullOrEmpty(this.Value);

    /// <inheritdoc />
    public bool Equals(PageKey other)
    {
        return string.Equals(this.Value, other.Value, StringComparison.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        return this.Value is null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(this.Value);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return this.Value;
    }

    /// <summary>
    /// Converts a string (<c>"Content/Submit"</c>) to a key.
    /// </summary>
    /// <param name="value">The key.</param>
    public static implicit operator PageKey(string value)
    {
        return new PageKey(value);
    }
}
