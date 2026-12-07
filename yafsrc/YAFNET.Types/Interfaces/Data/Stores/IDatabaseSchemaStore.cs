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

namespace YAF.Types.Interfaces.Data.Stores;

/// <summary>
/// The schema of the forum database (50-04): created by the OrmLite migrations and views, or by the EF migrations.
/// The engine is the one of <c>Data:Engine</c> (or <c>Data:Stores:IDatabaseSchemaStore</c>).
/// </summary>
internal interface IDatabaseSchemaStore
{
    /// <summary>
    /// Creates the schema of a new install: tables, indexes and views. An install that is continued (the schema is
    /// there already) keeps its tables.
    /// </summary>
    void Create();

    /// <summary>
    /// Brings the schema to the current version after the upgrade steps of the OrmLite migrations
    /// (<c>UpgradeService</c>): nothing on OrmLite; on EF the baseline is marked as applied for a database without
    /// the EF history, then the migrations after it run.
    /// </summary>
    void CompleteUpgrade();

    /// <summary>
    /// Opens a connection to the database (the install wizard and the start of the forum, 50-12).
    /// </summary>
    /// <param name="errorMessage">The error of the database, when it failed.</param>
    /// <returns><see langword="true"/> when the connection was opened.</returns>
    bool TestConnection(out string errorMessage);
}
