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

namespace SpinYaff.Tests.Data;

using System.Reflection;

using ServiceStack.DataAnnotations;

using SpinYaff.Data.Legacy.Migrations;

/// <summary>
/// The descriptions of the legacy (OrmLite) migrations are saved in the migration table, whose Description column
/// MySQL creates as VARCHAR(255): a longer description stopped the upgrade on MySQL (upstream YAF.NET bd0c0c7ca1
/// widened the column; SpinYaff's legacy migrations are kept short instead, new migrations are EF migrations).
/// </summary>
[TestFixture]
public class LegacyMigrationDescriptionTests
{
    [Test]
    public void Every_Legacy_Migration_Description_Fits_The_MySql_Column()
    {
        var descriptions = typeof(Migration1012).Assembly.GetTypes()
            .Where(t => t.Namespace == typeof(Migration1012).Namespace && t.GetCustomAttribute<DescriptionAttribute>() != null)
            .Select(t => (t.Name, t.GetCustomAttribute<DescriptionAttribute>()!.Description))
            .ToList();

        descriptions.Should().NotBeEmpty();
        descriptions.Where(d => d.Description.Length > 255).Should().BeEmpty();
    }
}
