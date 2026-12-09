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

namespace SpinYaff.Data.Legacy.Migrations;

using ServiceStack.DataAnnotations;

using SpinYaff.Types.Models;

/// <summary>
/// Version 1011 Migrations
/// </summary>
[Description("Adds the notification type, the entity, the link and the payload to the notifications (Activity), and the index of the notification list.")]
internal class Migration1011 : MigrationBase
{
    /// <summary>
    /// Migrations
    /// </summary>
    public override void Up()
    {
        // the indexes are compared before the columns are added: on PostgreSQL the schema of the columns is read on a
        // second connection (Npgsql, KeyInfo), which waits for the lock of the ALTER TABLE of this transaction
        var diff = this.Db.GetSchemaDiff<Activity>();

        diff.Changes.RemoveAll(c => c.Type != SchemaChangeType.CreateIndex);

        if (!this.Db.ColumnExists<Activity>(x => x.TypeKey))
        {
            this.Db.AddColumn<Activity>(x => x.TypeKey);
        }

        if (!this.Db.ColumnExists<Activity>(x => x.EntityType))
        {
            this.Db.AddColumn<Activity>(x => x.EntityType);
        }

        if (!this.Db.ColumnExists<Activity>(x => x.EntityKey))
        {
            this.Db.AddColumn<Activity>(x => x.EntityKey);
        }

        if (!this.Db.ColumnExists<Activity>(x => x.Url))
        {
            this.Db.AddColumn<Activity>(x => x.Url);
        }

        if (!this.Db.ColumnExists<Activity>(x => x.Data))
        {
            this.Db.AddColumn<Activity>(x => x.Data);
        }

        // the index of the notification list (user, unread, date): only the missing indexes of the model are created
        this.Db.ApplySchemaDiff(diff);
    }
}
