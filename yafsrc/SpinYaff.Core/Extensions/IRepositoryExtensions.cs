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

namespace SpinYaff.Core.Extensions;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

using SpinYaff.Core.Data;
using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Interfaces.Data.Stores;

/// <summary>
///     The repository extensions: the generic data operations, forwarded to the
///     <see cref="IEntityStore{T}"/> / <see cref="IKeyedEntityStore{T}"/> of the repository (50-01).
/// </summary>
public static class IRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <typeparam name="T">
    /// The type parameter.
    /// </typeparam>
    extension<T>(IRepository<T> repository) where T : class, IEntity, new()
    {
        /// <inheritdoc cref="IEntityStore{T}.DeleteAll"/>
        public bool DeleteAll() => repository.Stores.Get<IEntityStore<T>>().DeleteAll();

        /// <inheritdoc cref="IEntityStore{T}.Delete"/>
        public int Delete(Expression<Func<T, bool>> criteria) => repository.Stores.Get<IEntityStore<T>>().Delete(criteria);

        /// <inheritdoc cref="IEntityStore{T}.DeleteAsync"/>
        public Task<int> DeleteAsync(Expression<Func<T, bool>> criteria,
            CancellationToken token = default) =>
            repository.Stores.Get<IEntityStore<T>>().DeleteAsync(criteria, token);

        /// <inheritdoc cref="IEntityStore{T}.Insert"/>
        public int Insert(T entity,
            bool selectIdentity = true) =>
            repository.Stores.Get<IEntityStore<T>>().Insert(entity, selectIdentity);

        /// <inheritdoc cref="IEntityStore{T}.InsertAsync"/>
        public Task<int> InsertAsync(T entity,
            bool selectIdentity = true,
            CancellationToken token = default) =>
            repository.Stores.Get<IEntityStore<T>>().InsertAsync(entity, selectIdentity, token);

        /// <inheritdoc cref="IEntityStore{T}.BulkInsert"/>
        public void BulkInsert(IEnumerable<T> inserts) => repository.Stores.Get<IEntityStore<T>>().BulkInsert(inserts);

        /// <inheritdoc cref="IEntityStore{T}.BulkInsertAsync"/>
        public Task BulkInsertAsync(IEnumerable<T> inserts) =>
            repository.Stores.Get<IEntityStore<T>>().BulkInsertAsync(inserts);

        /// <inheritdoc cref="IEntityStore{T}.Upsert"/>
        public void Upsert(T entity,
            Expression<Func<T, bool>> where) =>
            repository.Stores.Get<IEntityStore<T>>().Upsert(entity, where);

        /// <inheritdoc cref="IEntityStore{T}.Update"/>
        public bool Update(T entity) => repository.Stores.Get<IEntityStore<T>>().Update(entity);

        /// <inheritdoc cref="IEntityStore{T}.UpdateAsync"/>
        public Task<int> UpdateAsync(T entity,
            CancellationToken token = default) =>
            repository.Stores.Get<IEntityStore<T>>().UpdateAsync(entity, token);

        /// <inheritdoc cref="IEntityStore{T}.UpdateOnly"/>
        public int UpdateOnly(Expression<Func<T>> updateFields,
            Expression<Func<T, bool>> where = null) =>
            repository.Stores.Get<IEntityStore<T>>().UpdateOnly(updateFields, where);

        /// <inheritdoc cref="IEntityStore{T}.UpdateOnlyAsync"/>
        public Task<int> UpdateOnlyAsync(Expression<Func<T>> updateFields,
            Expression<Func<T, bool>> where = null) =>
            repository.Stores.Get<IEntityStore<T>>().UpdateOnlyAsync(updateFields, where);

        /// <inheritdoc cref="IEntityStore{T}.TableExists"/>
        public bool TableExists() => repository.Stores.Get<IEntityStore<T>>().TableExists();

        /// <inheritdoc cref="IEntityStore{T}.TableExistsAsync"/>
        public Task<bool> TableExistsAsync() => repository.Stores.Get<IEntityStore<T>>().TableExistsAsync();

        /// <inheritdoc cref="IEntityStore{T}.Exists"/>
        public bool Exists(Expression<Func<T, bool>> where = null) => repository.Stores.Get<IEntityStore<T>>().Exists(where);

        /// <inheritdoc cref="IEntityStore{T}.ExistsAsync"/>
        public Task<bool> ExistsAsync(Expression<Func<T, bool>> where = null) =>
            repository.Stores.Get<IEntityStore<T>>().ExistsAsync(where);

        /// <inheritdoc cref="IEntityStore{T}.Count"/>
        public long Count(Expression<Func<T, bool>> criteria) => repository.Stores.Get<IEntityStore<T>>().Count(criteria);

        /// <inheritdoc cref="IEntityStore{T}.CountAsync"/>
        public Task<long> CountAsync(Expression<Func<T, bool>> criteria) =>
            repository.Stores.Get<IEntityStore<T>>().CountAsync(criteria);

        /// <inheritdoc cref="IEntityStore{T}.GetByIds"/>
        public List<T> GetByIds(IEnumerable idValues) => repository.Stores.Get<IEntityStore<T>>().GetByIds(idValues);

        /// <inheritdoc cref="IEntityStore{T}.GetSingle"/>
        public T GetSingle(Expression<Func<T, bool>> criteria) => repository.Stores.Get<IEntityStore<T>>().GetSingle(criteria);

        /// <inheritdoc cref="IEntityStore{T}.GetSingleAsync"/>
        public Task<T> GetSingleAsync(Expression<Func<T, bool>> criteria, CancellationToken cancellationToken = default) =>
            repository.Stores.Get<IEntityStore<T>>().GetSingleAsync(criteria, cancellationToken);

        /// <inheritdoc cref="IEntityStore{T}.Get"/>
        public List<T> Get(Expression<Func<T, bool>> criteria) => repository.Stores.Get<IEntityStore<T>>().Get(criteria);

        /// <inheritdoc cref="IEntityStore{T}.GetAsync"/>
        public Task<List<T>> GetAsync(Expression<Func<T, bool>> criteria, CancellationToken cancellationToken = default) =>
            repository.Stores.Get<IEntityStore<T>>().GetAsync(criteria, cancellationToken);

        /// <inheritdoc cref="IEntityStore{T}.GetAll"/>
        public List<T> GetAll() => repository.Stores.Get<IEntityStore<T>>().GetAll();

        /// <inheritdoc cref="IEntityStore{T}.GetAllAsync"/>
        public Task<List<T>> GetAllAsync() => repository.Stores.Get<IEntityStore<T>>().GetAllAsync();
    }

    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <typeparam name="T">
    /// The type parameter.
    /// </typeparam>
    extension<T>(IRepository<T> repository) where T : class, IEntity, IHaveBoardID, new()
    {
        /// <summary>
        /// Gets the rows of the board.
        /// </summary>
        /// <param name="boardId">The board id, the board of the repository when <see langword="null"/>.</param>
        /// <returns>The rows.</returns>
        public IList<T> GetByBoardId(int? boardId = null) =>
            repository.Stores.Get<IEntityStore<T>>().GetByBoardId(boardId ?? repository.BoardID);

        /// <summary>
        /// Gets the rows of the board.
        /// </summary>
        /// <param name="boardId">The board id, the board of the repository when <see langword="null"/>.</param>
        /// <returns>The rows.</returns>
        public Task<List<T>> GetByBoardIdAsync(int? boardId = null) =>
            repository.Stores.Get<IEntityStore<T>>().GetByBoardIdAsync(boardId ?? repository.BoardID);
    }

    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <typeparam name="T">
    /// The type parameter.
    /// </typeparam>
    extension<T>(IRepository<T> repository) where T : class, IEntity, IHaveID, new()
    {
        /// <inheritdoc cref="IKeyedEntityStore{T}.DeleteById"/>
        public bool DeleteById(int id) => repository.Stores.Get<IKeyedEntityStore<T>>().DeleteById(id);

        /// <inheritdoc cref="IKeyedEntityStore{T}.DeleteByIdAsync"/>
        public Task<bool> DeleteByIdAsync(int id) => repository.Stores.Get<IKeyedEntityStore<T>>().DeleteByIdAsync(id);

        /// <inheritdoc cref="IKeyedEntityStore{T}.DeleteByIdsAsync"/>
        public Task DeleteByIdsAsync(IEnumerable<int> ids,
            CancellationToken token = default) =>
            repository.Stores.Get<IKeyedEntityStore<T>>().DeleteByIdsAsync(ids, token);

        /// <inheritdoc cref="IKeyedEntityStore{T}.UpsertAsync"/>
        public Task<int> UpsertAsync(T entity) => repository.Stores.Get<IKeyedEntityStore<T>>().UpsertAsync(entity);

        /// <inheritdoc cref="IKeyedEntityStore{T}.UpdateAdd"/>
        public int UpdateAdd(Expression<Func<T>> updateFields,
            Expression<Func<T, bool>> where = null,
            Action<IDbCommand> commandFilter = null) =>
            repository.Stores.Get<IKeyedEntityStore<T>>().UpdateAdd(updateFields, where, commandFilter);

        /// <inheritdoc cref="IKeyedEntityStore{T}.UpdateAddAsync"/>
        public Task<int> UpdateAddAsync(Expression<Func<T>> updateFields,
            Expression<Func<T, bool>> where = null,
            Action<IDbCommand> commandFilter = null) =>
            repository.Stores.Get<IKeyedEntityStore<T>>().UpdateAddAsync(updateFields, where, commandFilter);

        /// <inheritdoc cref="IKeyedEntityStore{T}.GetById"/>
        public T GetById(int id, bool includeReference = false) =>
            repository.Stores.Get<IKeyedEntityStore<T>>().GetById(id, includeReference);

        /// <inheritdoc cref="IKeyedEntityStore{T}.GetByIdAsync"/>
        public Task<T> GetByIdAsync(int id, bool includeReference = false) =>
            repository.Stores.Get<IKeyedEntityStore<T>>().GetByIdAsync(id, includeReference);

        /// <inheritdoc cref="IKeyedEntityStore{T}.GetPaged"/>
        public List<T> GetPaged(Expression<Func<T, bool>> criteria,
            int? pageIndex = 0,
            int? pageSize = 10000000) =>
            repository.Stores.Get<IKeyedEntityStore<T>>().GetPaged(criteria, pageIndex, pageSize);

        /// <inheritdoc cref="IKeyedEntityStore{T}.GetPagedAsync"/>
        public Task<List<T>> GetPagedAsync(Expression<Func<T, bool>> criteria,
            int? pageIndex = 0,
            int? pageSize = 10000000) =>
            repository.Stores.Get<IKeyedEntityStore<T>>().GetPagedAsync(criteria, pageIndex, pageSize);
    }
}
