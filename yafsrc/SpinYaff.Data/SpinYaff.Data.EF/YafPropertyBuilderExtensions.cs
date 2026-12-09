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

namespace SpinYaff.Data.EF;

using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

/// <summary>
/// The column kinds whose type the provider decides (50-02: the provider-specific types are not in the shared
/// configurations).
/// </summary>
public static class YafPropertyBuilderExtensions
{
    /// <summary>
    /// The annotation of a text column of unlimited length (OrmLite's <c>MaxTextUnicode</c> custom field).
    /// </summary>
    public const string MaxTextAnnotation = "Yaf:MaxText";

    /// <summary>
    /// The annotation of a string column without a length (OrmLite's default string column).
    /// </summary>
    public const string DefaultLengthTextAnnotation = "Yaf:DefaultLengthText";

    /// <param name="builder">The property builder.</param>
    extension(PropertyBuilder<string> builder)
    {
        /// <summary>
        /// Marks the column as text of unlimited length (<c>text</c> on PostgreSQL, <c>nvarchar(max)</c> on SQL Server).
        /// </summary>
        /// <returns>The builder.</returns>
        public PropertyBuilder<string> IsMaxText()
        {
            return builder.HasAnnotation(MaxTextAnnotation, true);
        }

        /// <summary>
        /// Marks the column as a string column without a length: the type OrmLite gives a string property without
        /// <c>[StringLength]</c>.
        /// </summary>
        /// <returns>The builder.</returns>
        public PropertyBuilder<string> IsDefaultLengthText()
        {
            return builder.HasAnnotation(DefaultLengthTextAnnotation, true);
        }
    }

    /// <param name="property">The property.</param>
    extension(IReadOnlyProperty property)
    {
        /// <summary>
        /// Gets whether the column is text of unlimited length.
        /// </summary>
        public bool IsMaxTextColumn => property.FindAnnotation(MaxTextAnnotation)?.Value is true;

        /// <summary>
        /// Gets whether the column is a string column without a length.
        /// </summary>
        public bool IsDefaultLengthTextColumn => property.FindAnnotation(DefaultLengthTextAnnotation)?.Value is true;
    }
}
