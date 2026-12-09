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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace SpinYaff.Tests.TestInfrastructure;

using System.Collections;
using System.Data.Common;
using System.Linq.Expressions;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Data.EF;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Data.EF.Stores;
using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Interfaces.Events;

/// <summary>
/// Seeds and reads the rows of a <see cref="TestDatabase"/> without the forum's services: the generic EF stores of the
/// forum, without repository events. The names are the ones of the OrmLite connection the tests used before 50-14
/// (<c>Insert</c>, <c>Select</c>, <c>SingleById</c>, ...).
/// </summary>
public sealed class TestDb : IDisposable
{
    private readonly IYafDbContextFactory factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="TestDb"/> class.
    /// </summary>
    /// <param name="factory">The context factory of the database.</param>
    internal TestDb(IYafDbContextFactory factory)
    {
        this.factory = factory;
    }

    /// <summary>
    /// Inserts a row.
    /// </summary>
    /// <returns>The new identity (with <paramref name="selectIdentity"/>), otherwise 0.</returns>
    public long Insert<T>(T entity, bool selectIdentity = false)
        where T : class, IEntity, new()
    {
        return Store<T>().Insert(entity, selectIdentity);
    }

    /// <summary>
    /// Inserts rows.
    /// </summary>
    public void InsertAll<T>(IEnumerable<T> entities)
        where T : class, IEntity, new()
    {
        foreach (var entity in entities)
        {
            Store<T>().Insert(entity, false);
        }
    }

    /// <summary>
    /// The rows of a table.
    /// </summary>
    public List<T> Select<T>(Expression<Func<T, bool>> where = null)
        where T : class, IEntity, new()
    {
        return where == null ? Store<T>().GetAll() : Store<T>().Get(where);
    }

    /// <summary>
    /// The row with an ID.
    /// </summary>
    public T SingleById<T>(int id)
        where T : class, IEntity, IHaveID, new()
    {
        return KeyedStore<T>().GetById(id);
    }

    /// <summary>
    /// The first row that matches, null if there is none.
    /// </summary>
    public T Single<T>(Expression<Func<T, bool>> where)
        where T : class, IEntity, new()
    {
        return Store<T>().GetSingle(where);
    }

    /// <summary>
    /// The number of rows that match.
    /// </summary>
    public long Count<T>(Expression<Func<T, bool>> where = null)
        where T : class, IEntity, new()
    {
        return Store<T>().Count(where ?? (_ => true));
    }

    /// <summary>
    /// Whether a row matches.
    /// </summary>
    public bool Exists<T>(Expression<Func<T, bool>> where = null)
        where T : class, IEntity, new()
    {
        return Store<T>().Exists(where);
    }

    /// <summary>
    /// Updates the fields of the initializer in the rows that match.
    /// </summary>
    public int UpdateOnly<T>(Expression<Func<T>> updateFields, Expression<Func<T, bool>> where = null)
        where T : class, IEntity, new()
    {
        return Store<T>().UpdateOnly(updateFields, where);
    }

    /// <summary>
    /// Adds the values of the initializer to the rows that match.
    /// </summary>
    public int UpdateAdd<T>(Expression<Func<T>> updateFields, Expression<Func<T, bool>> where = null)
        where T : class, IEntity, IHaveID, new()
    {
        return KeyedStore<T>().UpdateAdd(updateFields, where);
    }

    /// <summary>
    /// Updates a row by its key.
    /// </summary>
    public bool Update<T>(T entity)
        where T : class, IEntity, new()
    {
        return Store<T>().Update(entity);
    }

    /// <summary>
    /// Deletes the rows that match.
    /// </summary>
    public int Delete<T>(Expression<Func<T, bool>> where)
        where T : class, IEntity, new()
    {
        return Store<T>().Delete(where);
    }

    /// <summary>
    /// Deletes the row with an ID.
    /// </summary>
    public bool DeleteById<T>(int id)
        where T : class, IEntity, IHaveID, new()
    {
        return KeyedStore<T>().DeleteById(id);
    }

    /// <summary>
    /// A value of the rows that match (e.g. <c>q => q.Max(m => (int?)m.Position)</c>).
    /// </summary>
    public TValue Scalar<T, TValue>(Func<IQueryable<T>, TValue> query)
        where T : class
    {
        using var context = this.factory.CreateDbContext();

        return query(context.Set<T>());
    }

    /// <summary>
    /// Runs SQL (the table names with the qualifier <c>yaf_</c>).
    /// </summary>
    /// <returns>The number of rows changed.</returns>
    public int ExecuteSql(string sql)
    {
        using var context = this.factory.CreateDbContext();

        return context.Database.ExecuteSqlRaw(sql);
    }

    /// <summary>
    /// Runs SQL that returns one value.
    /// </summary>
    public T SqlScalar<T>(string sql)
    {
        using var context = this.factory.CreateDbContext();

        var connection = context.Database.GetDbConnection();
        context.Database.OpenConnection();

        using var command = connection.CreateCommand();
        command.CommandText = sql;

        var value = command.ExecuteScalar();

        return value is null or DBNull ? default : (T)Convert.ChangeType(value, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T), System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Opens a context of the forum's EF model on the database.
    /// </summary>
    /// <returns>The context.</returns>
    internal YafDbContext CreateContext()
    {
        return this.factory.CreateDbContext();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        // every operation uses its own context
    }

    private EfEntityStore<T> Store<T>()
        where T : class, IEntity, new()
    {
        return new EfEntityStore<T>(new NoEventsRepository<T>(), this.factory);
    }

    private EfKeyedEntityStore<T> KeyedStore<T>()
        where T : class, IEntity, IHaveID, new()
    {
        return new EfKeyedEntityStore<T>(new NoEventsRepository<T>(), this.factory);
    }

    /// <summary>
    /// The repository of the stores: the board of the tests, no events.
    /// </summary>
    private sealed class NoEventsRepository<T> : IRepository<T>
    {
        public int BoardID { get; set; } = TestDatabase.BoardId;

        public IRaiseEvent DbEvent { get; } = new NoEvents();

        public IDbAccess DbAccess => throw new NotSupportedException("The tests' database has no OrmLite access.");
    }

    private sealed class NoEvents : IRaiseEvent
    {
        public void Raise<T>(T eventObject)
            where T : IAmEvent
        {
            // the seed raises no events
        }

        public void RaiseIsolated<T>(T eventObject, Action<string, Exception> logExceptionAction)
            where T : IAmEvent
        {
            // the seed raises no events
        }
    }
}
