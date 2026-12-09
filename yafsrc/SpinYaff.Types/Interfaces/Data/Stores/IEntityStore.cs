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

namespace SpinYaff.Types.Interfaces.Data.Stores;

using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// The generic data operations of an entity (50-01: the engine behind <c>SpinYaff.Core.Extensions.IRepositoryExtensions</c>).
/// The writes raise the repository events where the OrmLite version raised them.
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
internal interface IEntityStore<T>
    where T : class, IEntity, new()
{
    /// <summary>Deletes all rows.</summary>
    /// <returns>Whether a row was deleted.</returns>
    bool DeleteAll();

    /// <summary>Deletes the rows that match the criteria.</summary>
    /// <param name="criteria">The criteria.</param>
    /// <returns>The number of deleted rows.</returns>
    int Delete(Expression<Func<T, bool>> criteria);

    /// <summary>Deletes the rows that match the criteria.</summary>
    /// <param name="criteria">The criteria.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>The number of deleted rows.</returns>
    Task<int> DeleteAsync(Expression<Func<T, bool>> criteria, CancellationToken token = default);

    /// <summary>Gets the rows of a board.</summary>
    /// <param name="boardId">The board id.</param>
    /// <returns>The rows.</returns>
    IList<T> GetByBoardId(int boardId);

    /// <summary>Gets the rows of a board.</summary>
    /// <param name="boardId">The board id.</param>
    /// <returns>The rows.</returns>
    Task<List<T>> GetByBoardIdAsync(int boardId);

    /// <summary>Inserts an entity.</summary>
    /// <param name="entity">The entity.</param>
    /// <param name="selectIdentity">Whether the new id is returned.</param>
    /// <returns>The new id.</returns>
    int Insert(T entity, bool selectIdentity = true);

    /// <summary>Inserts an entity.</summary>
    /// <param name="entity">The entity.</param>
    /// <param name="selectIdentity">Whether the new id is returned.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>The new id.</returns>
    Task<int> InsertAsync(T entity, bool selectIdentity = true, CancellationToken token = default);

    /// <summary>Inserts the entities (no event).</summary>
    /// <param name="inserts">The entities.</param>
    void BulkInsert(IEnumerable<T> inserts);

    /// <summary>Inserts the entities (no event).</summary>
    /// <param name="inserts">The entities.</param>
    /// <returns>The task.</returns>
    Task BulkInsertAsync(IEnumerable<T> inserts);

    /// <summary>Updates the row that matches <paramref name="where"/>, or inserts the entity (no event).</summary>
    /// <param name="entity">The entity.</param>
    /// <param name="where">The criteria.</param>
    void Upsert(T entity, Expression<Func<T, bool>> where);

    /// <summary>Updates all columns of the entity.</summary>
    /// <param name="entity">The entity.</param>
    /// <returns>Whether a row was updated.</returns>
    bool Update(T entity);

    /// <summary>Updates all columns of the entity.</summary>
    /// <param name="entity">The entity.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>The number of updated rows.</returns>
    Task<int> UpdateAsync(T entity, CancellationToken token = default);

    /// <summary>Sets the fields of the member initialization on the rows that match (no event).</summary>
    /// <param name="updateFields">The fields, <c>() =&gt; new T { A = a }</c>.</param>
    /// <param name="where">The criteria.</param>
    /// <returns>The number of updated rows.</returns>
    int UpdateOnly(Expression<Func<T>> updateFields, Expression<Func<T, bool>> where = null);

    /// <summary>Sets the fields of the member initialization on the rows that match (no event).</summary>
    /// <param name="updateFields">The fields, <c>() =&gt; new T { A = a }</c>.</param>
    /// <param name="where">The criteria.</param>
    /// <returns>The number of updated rows.</returns>
    Task<int> UpdateOnlyAsync(Expression<Func<T>> updateFields, Expression<Func<T, bool>> where = null);

    /// <summary>Gets whether the table exists.</summary>
    /// <returns>Whether the table exists.</returns>
    bool TableExists();

    /// <summary>Gets whether the table exists.</summary>
    /// <returns>Whether the table exists.</returns>
    Task<bool> TableExistsAsync();

    /// <summary>Gets whether a row matches.</summary>
    /// <param name="where">The criteria.</param>
    /// <returns>Whether a row matches.</returns>
    bool Exists(Expression<Func<T, bool>> where = null);

    /// <summary>Gets whether a row matches.</summary>
    /// <param name="where">The criteria.</param>
    /// <returns>Whether a row matches.</returns>
    Task<bool> ExistsAsync(Expression<Func<T, bool>> where = null);

    /// <summary>Counts the rows that match.</summary>
    /// <param name="criteria">The criteria.</param>
    /// <returns>The number of rows.</returns>
    long Count(Expression<Func<T, bool>> criteria);

    /// <summary>Counts the rows that match.</summary>
    /// <param name="criteria">The criteria.</param>
    /// <returns>The number of rows.</returns>
    Task<long> CountAsync(Expression<Func<T, bool>> criteria);

    /// <summary>Gets the rows with the primary key values.</summary>
    /// <param name="idValues">The primary key values.</param>
    /// <returns>The rows.</returns>
    List<T> GetByIds(IEnumerable idValues);

    /// <summary>Gets the first row that matches.</summary>
    /// <param name="criteria">The criteria.</param>
    /// <returns>The row or <see langword="null"/>.</returns>
    T GetSingle(Expression<Func<T, bool>> criteria);

    /// <summary>Gets the first row that matches.</summary>
    /// <param name="criteria">The criteria.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The row or <see langword="null"/>.</returns>
    Task<T> GetSingleAsync(Expression<Func<T, bool>> criteria, CancellationToken cancellationToken = default);

    /// <summary>Gets the rows that match.</summary>
    /// <param name="criteria">The criteria.</param>
    /// <returns>The rows.</returns>
    List<T> Get(Expression<Func<T, bool>> criteria);

    /// <summary>Gets the rows that match.</summary>
    /// <param name="criteria">The criteria.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The rows.</returns>
    Task<List<T>> GetAsync(Expression<Func<T, bool>> criteria, CancellationToken cancellationToken = default);

    /// <summary>Gets all rows.</summary>
    /// <returns>The rows.</returns>
    List<T> GetAll();

    /// <summary>Gets all rows.</summary>
    /// <returns>The rows.</returns>
    Task<List<T>> GetAllAsync();
}

/// <summary>
/// The generic data operations of an entity with an <c>ID</c> primary key.
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
internal interface IKeyedEntityStore<T> : IEntityStore<T>
    where T : class, IEntity, IHaveID, new()
{
    /// <summary>Deletes the row with the id.</summary>
    /// <param name="id">The id.</param>
    /// <returns>Whether the row was deleted.</returns>
    bool DeleteById(int id);

    /// <summary>Deletes the row with the id.</summary>
    /// <param name="id">The id.</param>
    /// <returns>Whether the row was deleted.</returns>
    Task<bool> DeleteByIdAsync(int id);

    /// <summary>Deletes the rows with the ids.</summary>
    /// <param name="ids">The ids.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>The task.</returns>
    Task DeleteByIdsAsync(IEnumerable<int> ids, CancellationToken token = default);

    /// <summary>Updates the entity if it has an id, otherwise inserts it.</summary>
    /// <param name="entity">The entity.</param>
    /// <returns>The id.</returns>
    Task<int> UpsertAsync(T entity);

    /// <summary>Adds the values of the member initialization to the fields of the rows that match (no event).</summary>
    /// <param name="updateFields">The fields, <c>() =&gt; new T { Count = 1 }</c>.</param>
    /// <param name="where">The criteria.</param>
    /// <param name="commandFilter">The command filter.</param>
    /// <returns>The number of updated rows.</returns>
    int UpdateAdd(Expression<Func<T>> updateFields, Expression<Func<T, bool>> where = null, Action<IDbCommand> commandFilter = null);

    /// <summary>Adds the values of the member initialization to the fields of the rows that match (no event).</summary>
    /// <param name="updateFields">The fields, <c>() =&gt; new T { Count = 1 }</c>.</param>
    /// <param name="where">The criteria.</param>
    /// <param name="commandFilter">The command filter.</param>
    /// <returns>The number of updated rows.</returns>
    Task<int> UpdateAddAsync(Expression<Func<T>> updateFields, Expression<Func<T, bool>> where = null, Action<IDbCommand> commandFilter = null);

    /// <summary>Gets the row with the id.</summary>
    /// <param name="id">The id.</param>
    /// <param name="includeReference">Whether the references (<c>[Reference]</c> navigations) are loaded.</param>
    /// <returns>The row or <see langword="null"/>.</returns>
    T GetById(int id, bool includeReference = false);

    /// <summary>Gets the row with the id.</summary>
    /// <param name="id">The id.</param>
    /// <param name="includeReference">Whether the references (<c>[Reference]</c> navigations) are loaded.</param>
    /// <returns>The row or <see langword="null"/>.</returns>
    Task<T> GetByIdAsync(int id, bool includeReference = false);

    /// <summary>Gets a page of the rows that match, the newest (highest id) first.</summary>
    /// <param name="criteria">The criteria.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The rows.</returns>
    List<T> GetPaged(Expression<Func<T, bool>> criteria, int? pageIndex = 0, int? pageSize = 10000000);

    /// <summary>Gets a page of the rows that match, the newest (highest id) first.</summary>
    /// <param name="criteria">The criteria.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The rows.</returns>
    Task<List<T>> GetPagedAsync(Expression<Func<T, bool>> criteria, int? pageIndex = 0, int? pageSize = 10000000);
}
