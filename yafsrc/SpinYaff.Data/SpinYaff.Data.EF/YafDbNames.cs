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

using System;
using System.Linq;

/// <summary>
/// The names of the database objects of the forum: the same names OrmLite gives them (its naming strategy and dialect),
/// so the same database works with both engines (50-02). The object qualifier and the schema are runtime configuration.
/// </summary>
public class YafDbNames
{
    /// <summary>
    /// Initializes a new instance of the <see cref="YafDbNames"/> class.
    /// </summary>
    /// <param name="qualifier">The object qualifier (e.g. <c>yaf_</c>).</param>
    /// <param name="schema">The schema, <see langword="null"/> for the default schema.</param>
    public YafDbNames(string qualifier, string schema)
    {
        this.Qualifier = qualifier ?? string.Empty;
        this.Schema = string.IsNullOrWhiteSpace(schema) ? null : schema;
    }

    /// <summary>
    /// Gets the object qualifier.
    /// </summary>
    public string Qualifier { get; }

    /// <summary>
    /// Gets the schema, <see langword="null"/> for the default schema.
    /// </summary>
    public string Schema { get; }

    /// <summary>
    /// Gets the table (or view) name of a model: the qualifier and the model name, except for the old
    /// <c>Roles</c>/<c>UserRoles</c> tables.
    /// </summary>
    /// <param name="modelName">The model name (the type name or its alias).</param>
    /// <returns>The table name.</returns>
    public virtual string Table(string modelName)
    {
        return modelName is "UserRoles" or "Roles" ? modelName : $"{this.Qualifier}{modelName}";
    }

    /// <summary>
    /// Gets the name of the primary key constraint of a table.
    /// </summary>
    /// <param name="modelName">The model name.</param>
    /// <returns>The constraint name.</returns>
    public virtual string PrimaryKey(string modelName)
    {
        return $"PK_{this.Table(modelName)}";
    }

    /// <summary>
    /// Gets the name of the primary key constraint of a table with a composite key.
    /// </summary>
    /// <param name="modelName">The model name.</param>
    /// <returns>The constraint name.</returns>
    public virtual string CompositePrimaryKey(string modelName)
    {
        return this.PrimaryKey(modelName);
    }

    /// <summary>
    /// Gets the name of a foreign key constraint: <c>FK_{table}_{referenced table}_{column}</c>.
    /// </summary>
    /// <param name="modelName">The model name.</param>
    /// <param name="referencedModelName">The model name of the referenced table.</param>
    /// <param name="columnName">The column name.</param>
    /// <returns>The constraint name.</returns>
    public virtual string ForeignKey(string modelName, string referencedModelName, string columnName)
    {
        return $"FK_{this.Table(modelName)}_{this.Table(referencedModelName)}_{columnName}";
    }

    /// <summary>
    /// Gets the name of an index: <c>idx_{model}_{columns}</c> (<c>uidx_</c> when unique) in lower case, without the
    /// qualifier (as OrmLite names them).
    /// </summary>
    /// <param name="modelName">The model name.</param>
    /// <param name="columnNames">The column names, joined with <c>_</c> for a composite index.</param>
    /// <param name="unique">Whether the index is unique.</param>
    /// <returns>The index name.</returns>
    public virtual string Index(string modelName, string columnNames, bool unique)
    {
        return $"{(unique ? "u" : string.Empty)}idx_{SafeVarName(modelName)}_{columnNames}".ToLowerInvariant();
    }

    /// <summary>
    /// Gets the name of a unique constraint: <c>UC_{table}_{columns}</c>.
    /// </summary>
    /// <param name="modelName">The model name.</param>
    /// <param name="columnNames">The column names.</param>
    /// <returns>The constraint name.</returns>
    public virtual string UniqueConstraint(string modelName, params string[] columnNames)
    {
        return $"UC_{this.Table(modelName)}_{string.Join("_", columnNames)}";
    }

    /// <summary>
    /// Gets the name of a constraint the model names itself (e.g. <c>[UniqueConstraint(Name = ...)]</c>).
    /// </summary>
    /// <param name="name">The name in the model.</param>
    /// <returns>The constraint name.</returns>
    public virtual string NamedConstraint(string name)
    {
        return name;
    }

    /// <summary>
    /// The name with every character that is no letter or digit replaced by <c>_</c> (OrmLite's <c>SafeVarName</c>).
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The safe name.</returns>
    protected static string SafeVarName(string name)
    {
        return string.IsNullOrEmpty(name)
                   ? name
                   : new string([.. name.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_')]);
    }

    /// <summary>
    /// Gets the key of the model of these names (the model depends on the qualifier and the schema).
    /// </summary>
    /// <returns>The key.</returns>
    public virtual object ModelKey()
    {
        return (this.GetType(), this.Qualifier, this.Schema ?? string.Empty);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return $"{this.Schema}.{this.Qualifier}";
    }
}
