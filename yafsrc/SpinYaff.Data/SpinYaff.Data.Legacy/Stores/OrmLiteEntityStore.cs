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

namespace SpinYaff.Data.Legacy.Stores;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

using SpinYaff.Types.Interfaces.Data.Stores;

/// <summary>
/// The OrmLite implementation of <see cref="IEntityStore{T}"/> (the bodies of the former generic repository
/// extensions, moved unchanged).
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
internal class OrmLiteEntityStore<T> : IEntityStore<T>
    where T : class, IEntity, new()
{
    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteEntityStore{T}"/> class.
    /// </summary>
    /// <param name="repository">The repository.</param>
    public OrmLiteEntityStore(IRepository<T> repository)
    {
        this.Repository = repository;
    }

    /// <summary>
    /// Gets the repository the operations work on.
    /// </summary>
    protected IRepository<T> Repository { get; }

    /// <inheritdoc />
    public bool DeleteAll()
    {
        var repository = this.Repository;
        var success = repository.DbAccess.Execute(db => db.Connection.DeleteAll<T>()) > 0;

        if (success)
        {
            repository.FireDeleted();
        }

        return success;
    }

    /// <inheritdoc />
    public int Delete(Expression<Func<T, bool>> criteria)
    {
        var repository = this.Repository;
        var deleted = repository.DbAccess.Execute(db => db.Connection.Delete(criteria));

        if (deleted > 0)
        {
            repository.FireDeleted();
        }

        return deleted;
    }

    /// <inheritdoc />
    public async Task<int> DeleteAsync(Expression<Func<T, bool>> criteria, CancellationToken token = default)
    {
        var repository = this.Repository;
        var deleted = await repository.DbAccess.ExecuteAsync(db => db.DeleteAsync(criteria, token: token));

        if (deleted > 0)
        {
            repository.FireDeleted();
        }

        return deleted;
    }

    /// <inheritdoc />
    public IList<T> GetByBoardId(int boardId)
    {
        return this.Repository.DbAccess.Execute(db => db.Connection.Where<T>(new { BoardID = boardId }));
    }

    /// <inheritdoc />
    public Task<List<T>> GetByBoardIdAsync(int boardId)
    {
        return this.Repository.DbAccess.ExecuteAsync(db => db.WhereAsync<T>(new { BoardID = boardId }));
    }

    /// <inheritdoc />
    public int Insert(T entity, bool selectIdentity = true)
    {
        ArgumentNullException.ThrowIfNull(entity);

        var repository = this.Repository;
        var newId = repository.DbAccess.Execute(db => db.Connection.Insert(entity, selectIdentity));

        repository.FireNew();

        return newId.ToType<int>();
    }

    /// <inheritdoc />
    public async Task<int> InsertAsync(T entity, bool selectIdentity = true, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        var repository = this.Repository;
        var newId = await repository.DbAccess.ExecuteAsync(db => db.InsertAsync(entity, selectIdentity, token: token));

        repository.FireNew();

        return newId.ToType<int>();
    }

    /// <inheritdoc />
    public void BulkInsert(IEnumerable<T> inserts)
    {
        var insertList = inserts.ToList();

        this.Repository.DbAccess.Execute(
            db =>
            {
                db.Connection.BulkInsert(insertList, new BulkInsertConfig
                {
                    Mode = BulkInsertMode.Sql
                });
                return insertList.Count;
            });
    }

    /// <inheritdoc />
    public async Task BulkInsertAsync(IEnumerable<T> inserts)
    {
        var insertList = inserts.ToList();

        await this.Repository.DbAccess.ExecuteAsync(
            async db =>
            {
                await db.BulkInsertAsync(insertList, new BulkInsertConfig
                {
                    Mode = BulkInsertMode.Sql
                });
                return insertList.Count;
            });
    }

    /// <inheritdoc />
    public void Upsert(T entity, Expression<Func<T, bool>> where)
    {
        ArgumentNullException.ThrowIfNull(entity);

        this.Repository.DbAccess.Upsert(entity, where);
    }

    /// <inheritdoc />
    public bool Update(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        var repository = this.Repository;
        var success = repository.DbAccess.Update(entity) > 0;

        repository.FireUpdated();

        return success;
    }

    /// <inheritdoc />
    public async Task<int> UpdateAsync(T entity, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        var repository = this.Repository;
        var updated = await repository.DbAccess.UpdateAsync(entity, token);

        repository.FireUpdated();

        return updated;
    }

    /// <inheritdoc />
    public int UpdateOnly(Expression<Func<T>> updateFields, Expression<Func<T, bool>> where = null)
    {
        return this.Repository.DbAccess.UpdateOnly(updateFields, where);
    }

    /// <inheritdoc />
    public Task<int> UpdateOnlyAsync(Expression<Func<T>> updateFields, Expression<Func<T, bool>> where = null)
    {
        return this.Repository.DbAccess.UpdateOnlyAsync(updateFields, where);
    }

    /// <inheritdoc />
    public bool TableExists()
    {
        return this.Repository.DbAccess.TableExists<T>();
    }

    /// <inheritdoc />
    public Task<bool> TableExistsAsync()
    {
        return this.Repository.DbAccess.TableExistsAsync<T>();
    }

    /// <inheritdoc />
    public bool Exists(Expression<Func<T, bool>> where = null)
    {
        return this.Repository.DbAccess.Exists(where);
    }

    /// <inheritdoc />
    public Task<bool> ExistsAsync(Expression<Func<T, bool>> where = null)
    {
        return this.Repository.DbAccess.ExistsAsync(where);
    }

    /// <inheritdoc />
    public long Count(Expression<Func<T, bool>> criteria)
    {
        return this.Repository.DbAccess.Execute(db => db.Connection.Count(criteria));
    }

    /// <inheritdoc />
    public Task<long> CountAsync(Expression<Func<T, bool>> criteria)
    {
        return this.Repository.DbAccess.ExecuteAsync(db => db.CountAsync(criteria));
    }

    /// <inheritdoc />
    public List<T> GetByIds(IEnumerable idValues)
    {
        return this.Repository.DbAccess.Execute(db => db.Connection.SelectByIds<T>(idValues));
    }

    /// <inheritdoc />
    public T GetSingle(Expression<Func<T, bool>> criteria)
    {
        return this.Repository.DbAccess.Execute(db => db.Connection.Single(criteria));
    }

    /// <inheritdoc />
    public Task<T> GetSingleAsync(Expression<Func<T, bool>> criteria, CancellationToken cancellationToken = default)
    {
        return this.Repository.DbAccess.ExecuteAsync(db => db.SingleAsync(criteria, token: cancellationToken));
    }

    /// <inheritdoc />
    public List<T> Get(Expression<Func<T, bool>> criteria)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        return this.Repository.DbAccess.Execute(db => db.Connection.Select(criteria));
    }

    /// <inheritdoc />
    public Task<List<T>> GetAsync(Expression<Func<T, bool>> criteria, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        return this.Repository.DbAccess.ExecuteAsync(db => db.SelectAsync(criteria, token: cancellationToken));
    }

    /// <inheritdoc />
    public List<T> GetAll()
    {
        return this.Repository.DbAccess.Execute(db => db.Connection.Select<T>());
    }

    /// <inheritdoc />
    public Task<List<T>> GetAllAsync()
    {
        return this.Repository.DbAccess.ExecuteAsync(db => db.SelectAsync<T>());
    }
}

/// <summary>
/// The OrmLite implementation of <see cref="IKeyedEntityStore{T}"/>.
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
internal class OrmLiteKeyedEntityStore<T> : OrmLiteEntityStore<T>, IKeyedEntityStore<T>
    where T : class, IEntity, IHaveID, new()
{
    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteKeyedEntityStore{T}"/> class.
    /// </summary>
    /// <param name="repository">The repository.</param>
    public OrmLiteKeyedEntityStore(IRepository<T> repository)
        : base(repository)
    {
    }

    /// <inheritdoc />
    public bool DeleteById(int id)
    {
        var repository = this.Repository;
        var success = repository.DbAccess.Execute(db => db.Connection.DeleteById<T>(id)) == 1;
        if (success)
        {
            repository.FireDeleted();
        }

        return success;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteByIdAsync(int id)
    {
        var repository = this.Repository;
        var success = await repository.DbAccess.ExecuteAsync(db => db.DeleteByIdAsync<T>(id)) == 1;
        if (success)
        {
            repository.FireDeleted();
        }

        return success;
    }

    /// <inheritdoc />
    public async Task DeleteByIdsAsync(IEnumerable<int> ids, CancellationToken token = default)
    {
        var repository = this.Repository;
        var enumerable = ids.ToList();

        await repository.DbAccess.ExecuteAsync(db => db.DeleteByIdsAsync<T>(enumerable, token: token));

        repository.FireDeleted();
    }

    /// <inheritdoc />
    public async Task<int> UpsertAsync(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        var repository = this.Repository;
        var newId = entity.ID;

        if (entity.ID > 0)
        {
            await repository.UpdateAsync(entity);
        }
        else
        {
            newId = await repository.InsertAsync(entity, selectIdentity: true);
        }

        return newId;
    }

    /// <inheritdoc />
    public int UpdateAdd(
        Expression<Func<T>> updateFields,
        Expression<Func<T, bool>> where = null,
        Action<IDbCommand> commandFilter = null)
    {
        return this.Repository.DbAccess.UpdateAdd(updateFields, where, commandFilter);
    }

    /// <inheritdoc />
    public Task<int> UpdateAddAsync(
        Expression<Func<T>> updateFields,
        Expression<Func<T, bool>> where = null,
        Action<IDbCommand> commandFilter = null)
    {
        return this.Repository.DbAccess.UpdateAddAsync(updateFields, where, commandFilter);
    }

    /// <inheritdoc />
    public T GetById(int id, bool includeReference = false)
    {
        return this.Repository.DbAccess.Execute(
            db => includeReference ? db.Connection.LoadSingleById<T>(id) : db.Connection.SingleById<T>(id));
    }

    /// <inheritdoc />
    public Task<T> GetByIdAsync(int id, bool includeReference = false)
    {
        return this.Repository.DbAccess.ExecuteAsync(
            db => includeReference ? db.LoadSingleByIdAsync<T>(id) : db.SingleByIdAsync<T>(id));
    }

    /// <inheritdoc />
    public List<T> GetPaged(Expression<Func<T, bool>> criteria, int? pageIndex = 0, int? pageSize = 10000000)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var expression = OrmLiteConfig.DialectProvider.SqlExpression<T>();

        expression.Where(criteria).OrderByDescending(item => item.ID).Page(pageIndex + 1, pageSize);

        return this.Repository.DbAccess.Execute(db => db.Connection.Select(expression));
    }

    /// <inheritdoc />
    public Task<List<T>> GetPagedAsync(Expression<Func<T, bool>> criteria, int? pageIndex = 0, int? pageSize = 10000000)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var expression = OrmLiteConfig.DialectProvider.SqlExpression<T>();

        expression.Where(criteria).OrderByDescending(item => item.ID).Page(pageIndex + 1, pageSize);

        return this.Repository.DbAccess.ExecuteAsync(db => db.SelectAsync(expression));
    }
}
