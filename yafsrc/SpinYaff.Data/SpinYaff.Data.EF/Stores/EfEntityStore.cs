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

namespace SpinYaff.Data.EF.Stores;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Data;
using SpinYaff.Types.Interfaces.Data.Stores;

/// <summary>
/// The generic data operations on EF Core (50-06): the same results and repository events as
/// <c>OrmLiteEntityStore</c>. Each operation uses its own context (see <see cref="IYafDbContextFactory"/>).
/// The writes of entities only write the entity itself, never the entities its navigations reference (OrmLite does
/// not write references either): the entity is attached with its state and the change detection is off.
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
/// <param name="repository">The repository (board and events).</param>
/// <param name="factory">The context factory.</param>
internal class EfEntityStore<T>(IRepository<T> repository, IYafDbContextFactory factory) : IEntityStore<T>
    where T : class, IEntity, new()
{
    /// <summary>
    /// Gets the repository.
    /// </summary>
    protected IRepository<T> Repository { get; } = repository;

    /// <summary>
    /// Gets the context factory.
    /// </summary>
    protected IYafDbContextFactory Factory { get; } = factory;

    /// <inheritdoc />
    public bool DeleteAll()
    {
        using var context = this.Factory.CreateDbContext();

        var success = context.Set<T>().ExecuteDelete() > 0;

        if (success)
        {
            this.Repository.FireDeleted();
        }

        return success;
    }

    /// <inheritdoc />
    public int Delete(Expression<Func<T, bool>> criteria)
    {
        using var context = this.Factory.CreateDbContext();

        var deleted = Where(context, criteria).ExecuteDelete();

        if (deleted > 0)
        {
            this.Repository.FireDeleted();
        }

        return deleted;
    }

    /// <inheritdoc />
    public async Task<int> DeleteAsync(Expression<Func<T, bool>> criteria, CancellationToken token = default)
    {
        await using var context = this.Factory.CreateDbContext();

        var deleted = await Where(context, criteria).ExecuteDeleteAsync(token);

        if (deleted > 0)
        {
            this.Repository.FireDeleted();
        }

        return deleted;
    }

    /// <inheritdoc />
    public IList<T> GetByBoardId(int boardId)
    {
        using var context = this.Factory.CreateDbContext();

        return [.. context.Set<T>().Where(EntityExpressions.BoardIs<T>(boardId))];
    }

    /// <inheritdoc />
    public async Task<List<T>> GetByBoardIdAsync(int boardId)
    {
        await using var context = this.Factory.CreateDbContext();

        return await context.Set<T>().Where(EntityExpressions.BoardIs<T>(boardId)).ToListAsync();
    }

    /// <inheritdoc />
    public int Insert(T entity, bool selectIdentity = true)
    {
        ArgumentNullException.ThrowIfNull(entity);

        int newId;

        using (var context = this.CreateWriteContext())
        {
            var restore = AddEntity(context, entity);

            context.SaveChanges();

            newId = NewId(entity, selectIdentity);
            restore();
        }

        this.Repository.FireNew();

        return newId;
    }

    /// <inheritdoc />
    public async Task<int> InsertAsync(T entity, bool selectIdentity = true, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        int newId;

        await using (var context = this.CreateWriteContext())
        {
            var restore = AddEntity(context, entity);

            await context.SaveChangesAsync(token);

            newId = NewId(entity, selectIdentity);
            restore();
        }

        this.Repository.FireNew();

        return newId;
    }

    /// <inheritdoc />
    public void BulkInsert(IEnumerable<T> inserts)
    {
        using var context = this.CreateWriteContext();

        var restores = inserts.Select(entity => AddEntity(context, entity)).ToList();

        context.SaveChanges();

        restores.ForEach(restore => restore());
    }

    /// <inheritdoc />
    public async Task BulkInsertAsync(IEnumerable<T> inserts)
    {
        await using var context = this.CreateWriteContext();

        var restores = inserts.Select(entity => AddEntity(context, entity)).ToList();

        await context.SaveChangesAsync();

        restores.ForEach(restore => restore());
    }

    /// <inheritdoc />
    public void Upsert(T entity, Expression<Func<T, bool>> where)
    {
        ArgumentNullException.ThrowIfNull(entity);

        // OrmLite: UPDATE ... WHERE; INSERT ... WHERE NOT EXISTS (... WHERE), in one command; here in one transaction
        using var context = this.CreateWriteContext();

        context.Database.CreateExecutionStrategy().Execute(
            () =>
            {
                context.ChangeTracker.Clear();

                // inside a unit of work (50-15) the context has its transaction already
                using var transaction = context.Database.CurrentTransaction == null ? context.Database.BeginTransaction() : null;

                var updated = Where(context, where)
                    .ExecuteUpdate(EntityExpressions.AllColumns(EntityType(context), entity));

                if (updated == 0)
                {
                    var restore = AddEntity(context, entity);

                    context.SaveChanges();

                    restore();
                }

                transaction?.Commit();
            });
    }

    /// <inheritdoc />
    public bool Update(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        bool success;

        using (var context = this.CreateWriteContext())
        {
            context.Entry(entity).State = EntityState.Modified;

            success = SaveUpdate(() => context.SaveChanges()) > 0;
        }

        this.Repository.FireUpdated();

        return success;
    }

    /// <inheritdoc />
    public async Task<int> UpdateAsync(T entity, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        int updated;

        await using (var context = this.CreateWriteContext())
        {
            context.Entry(entity).State = EntityState.Modified;

            updated = await SaveUpdateAsync(() => context.SaveChangesAsync(token));
        }

        this.Repository.FireUpdated();

        return updated;
    }

    /// <inheritdoc />
    public int UpdateOnly(Expression<Func<T>> updateFields, Expression<Func<T, bool>> where = null)
    {
        using var context = this.Factory.CreateDbContext();

        var setters = EntityExpressions.Setters(EntityType(context), updateFields, add: false);

        return setters == null ? 0 : Where(context, where).ExecuteUpdate(setters);
    }

    /// <inheritdoc />
    public async Task<int> UpdateOnlyAsync(Expression<Func<T>> updateFields, Expression<Func<T, bool>> where = null)
    {
        await using var context = this.Factory.CreateDbContext();

        var setters = EntityExpressions.Setters(EntityType(context), updateFields, add: false);

        return setters == null ? 0 : await Where(context, where).ExecuteUpdateAsync(setters);
    }

    /// <inheritdoc />
    public bool TableExists()
    {
        using var context = this.Factory.CreateDbContext();

        var entityType = EntityType(context);

        return context.Database
                   .SqlQuery<int>(context.Provider.TableExistsQuery(entityType.GetTableName()!, entityType.GetSchema()))
                   .AsEnumerable().Single() > 0;
    }

    /// <inheritdoc />
    public async Task<bool> TableExistsAsync()
    {
        await using var context = this.Factory.CreateDbContext();

        var entityType = EntityType(context);

        return (await context.Database
                    .SqlQuery<int>(context.Provider.TableExistsQuery(entityType.GetTableName()!, entityType.GetSchema()))
                    .ToListAsync()).Single() > 0;
    }

    /// <inheritdoc />
    public bool Exists(Expression<Func<T, bool>> where = null)
    {
        using var context = this.Factory.CreateDbContext();

        return Where(context, where).Any();
    }

    /// <inheritdoc />
    public async Task<bool> ExistsAsync(Expression<Func<T, bool>> where = null)
    {
        await using var context = this.Factory.CreateDbContext();

        return await Where(context, where).AnyAsync();
    }

    /// <inheritdoc />
    public long Count(Expression<Func<T, bool>> criteria)
    {
        using var context = this.Factory.CreateDbContext();

        return Where(context, criteria).LongCount();
    }

    /// <inheritdoc />
    public async Task<long> CountAsync(Expression<Func<T, bool>> criteria)
    {
        await using var context = this.Factory.CreateDbContext();

        return await Where(context, criteria).LongCountAsync();
    }

    /// <inheritdoc />
    public List<T> GetByIds(IEnumerable idValues)
    {
        using var context = this.Factory.CreateDbContext();

        return [.. context.Set<T>().Where(EntityExpressions.KeyIn<T>(EntityType(context), idValues))];
    }

    /// <inheritdoc />
    public T GetSingle(Expression<Func<T, bool>> criteria)
    {
        using var context = this.Factory.CreateDbContext();

        return Where(context, criteria).FirstOrDefault();
    }

    /// <inheritdoc />
    public async Task<T> GetSingleAsync(Expression<Func<T, bool>> criteria, CancellationToken cancellationToken = default)
    {
        await using var context = this.Factory.CreateDbContext();

        return await Where(context, criteria).FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public List<T> Get(Expression<Func<T, bool>> criteria)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        using var context = this.Factory.CreateDbContext();

        return [.. Where(context, criteria)];
    }

    /// <inheritdoc />
    public async Task<List<T>> GetAsync(Expression<Func<T, bool>> criteria, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        await using var context = this.Factory.CreateDbContext();

        return await Where(context, criteria).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public List<T> GetAll()
    {
        using var context = this.Factory.CreateDbContext();

        return [.. context.Set<T>()];
    }

    /// <inheritdoc />
    public async Task<List<T>> GetAllAsync()
    {
        await using var context = this.Factory.CreateDbContext();

        return await context.Set<T>().ToListAsync();
    }

    /// <summary>
    /// The rows of the criteria (all rows without criteria), with the OrmLite helpers translated.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="criteria">The criteria.</param>
    /// <returns>The query.</returns>
    protected static IQueryable<T> Where(YafDbContext context, Expression<Func<T, bool>> criteria)
    {
        return criteria == null ? context.Set<T>() : context.Set<T>().Where(EntityExpressions.ForEf(criteria));
    }

    /// <summary>
    /// The entity type of <typeparamref name="T"/> in the model.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>The entity type.</returns>
    protected static IEntityType EntityType(YafDbContext context)
    {
        return context.Model.FindEntityType(typeof(T)) ??
               throw new InvalidOperationException($"{typeof(T).Name} is not in the EF model.");
    }

    /// <summary>
    /// A context for the writes of entities: no change detection, so only the attached entity is written.
    /// </summary>
    /// <returns>The context.</returns>
    protected YafDbContext CreateWriteContext()
    {
        var context = this.Factory.CreateDbContext();

        context.ChangeTracker.AutoDetectChangesEnabled = false;

        return context;
    }

    /// <summary>
    /// Adds an entity to insert, as OrmLite inserts it: the value of a generated key (auto increment) is not written
    /// (the database generates it), and afterwards the entity has its old value again (OrmLite does not set the new id
    /// on the entity, an entity can be inserted twice).
    /// </summary>
    /// <param name="context">The write context.</param>
    /// <param name="entity">The entity.</param>
    /// <returns>Restores the generated keys of the entity (after the save).</returns>
    protected static Action AddEntity(YafDbContext context, T entity)
    {
        var generated = EntityType(context).GetProperties()
            .Where(p => p.ValueGenerated == ValueGenerated.OnAdd && EntityExpressions.IsStoreGenerated(p) && p.PropertyInfo != null)
            .Select(p => (p.PropertyInfo, Value: p.PropertyInfo!.GetValue(entity)))
            .ToList();

        foreach (var (property, _) in generated)
        {
            property!.SetValue(entity, property.PropertyType.IsValueType ? Activator.CreateInstance(property.PropertyType) : null);
        }

        context.Entry(entity).State = EntityState.Added;

        return () =>
        {
            foreach (var (property, value) in generated)
            {
                property!.SetValue(entity, value);
            }
        };
    }

    /// <summary>
    /// The result of OrmLite's <c>Insert</c>:the new id when <paramref name="selectIdentity"/>, otherwise the number
    /// of inserted rows.
    /// </summary>
    private static int NewId(T entity, bool selectIdentity)
    {
        if (!selectIdentity)
        {
            return 1;
        }

        return entity is IHaveID keyed ? keyed.ID : 0;
    }

    /// <summary>
    /// An update of a row that does not exist updates nothing (OrmLite returns 0, EF throws).
    /// </summary>
    private static int SaveUpdate(Func<int> save)
    {
        try
        {
            return save();
        }
        catch (DbUpdateConcurrencyException)
        {
            return 0;
        }
    }

    private async static Task<int> SaveUpdateAsync(Func<Task<int>> save)
    {
        try
        {
            return await save();
        }
        catch (DbUpdateConcurrencyException)
        {
            return 0;
        }
    }
}

/// <summary>
/// The generic data operations of an entity with an <c>ID</c> primary key on EF Core (50-06).
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
/// <param name="repository">The repository (board and events).</param>
/// <param name="factory">The context factory.</param>
internal class EfKeyedEntityStore<T>(IRepository<T> repository, IYafDbContextFactory factory)
    : EfEntityStore<T>(repository, factory), IKeyedEntityStore<T>
    where T : class, IEntity, IHaveID, new()
{
    /// <inheritdoc />
    public bool DeleteById(int id)
    {
        using var context = this.Factory.CreateDbContext();

        var success = context.Set<T>().Where(e => e.ID == id).ExecuteDelete() == 1;

        if (success)
        {
            this.Repository.FireDeleted();
        }

        return success;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteByIdAsync(int id)
    {
        await using var context = this.Factory.CreateDbContext();

        var success = await context.Set<T>().Where(e => e.ID == id).ExecuteDeleteAsync() == 1;

        if (success)
        {
            this.Repository.FireDeleted();
        }

        return success;
    }

    /// <inheritdoc />
    public async Task DeleteByIdsAsync(IEnumerable<int> ids, CancellationToken token = default)
    {
        var list = ids.ToList();

        await using (var context = this.Factory.CreateDbContext())
        {
            await context.Set<T>().Where(e => list.Contains(e.ID)).ExecuteDeleteAsync(token);
        }

        this.Repository.FireDeleted();
    }

    /// <inheritdoc />
    public async Task<int> UpsertAsync(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        if (entity.ID > 0)
        {
            await this.UpdateAsync(entity);

            return entity.ID;
        }

        return await this.InsertAsync(entity, selectIdentity: true);
    }

    /// <inheritdoc />
    public int UpdateAdd(
        Expression<Func<T>> updateFields,
        Expression<Func<T, bool>> where = null,
        Action<IDbCommand> commandFilter = null)
    {
        NoCommandFilter(commandFilter);

        using var context = this.Factory.CreateDbContext();

        var setters = EntityExpressions.Setters(EntityType(context), updateFields, add: true);

        return setters == null ? 0 : Where(context, where).ExecuteUpdate(setters);
    }

    /// <inheritdoc />
    public async Task<int> UpdateAddAsync(
        Expression<Func<T>> updateFields,
        Expression<Func<T, bool>> where = null,
        Action<IDbCommand> commandFilter = null)
    {
        NoCommandFilter(commandFilter);

        await using var context = this.Factory.CreateDbContext();

        var setters = EntityExpressions.Setters(EntityType(context), updateFields, add: true);

        return setters == null ? 0 : await Where(context, where).ExecuteUpdateAsync(setters);
    }

    /// <inheritdoc />
    public T GetById(int id, bool includeReference = false)
    {
        using var context = this.Factory.CreateDbContext();

        return ById(context, id, includeReference).FirstOrDefault();
    }

    /// <inheritdoc />
    public async Task<T> GetByIdAsync(int id, bool includeReference = false)
    {
        await using var context = this.Factory.CreateDbContext();

        return await ById(context, id, includeReference).FirstOrDefaultAsync();
    }

    /// <inheritdoc />
    public List<T> GetPaged(Expression<Func<T, bool>> criteria, int? pageIndex = 0, int? pageSize = 10000000)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        using var context = this.Factory.CreateDbContext();

        return [.. Page(Where(context, criteria), pageIndex, pageSize)];
    }

    /// <inheritdoc />
    public async Task<List<T>> GetPagedAsync(Expression<Func<T, bool>> criteria, int? pageIndex = 0, int? pageSize = 10000000)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        await using var context = this.Factory.CreateDbContext();

        return await Page(Where(context, criteria), pageIndex, pageSize).ToListAsync();
    }

    /// <summary>
    /// The row with the id; <paramref name="includeReference"/> loads the navigations (OrmLite's <c>[Reference]</c>).
    /// </summary>
    private static IQueryable<T> ById(YafDbContext context, int id, bool includeReference)
    {
        var query = context.Set<T>().Where(e => e.ID == id);

        if (includeReference)
        {
            query = EntityType(context).GetNavigations().Aggregate(query, (current, navigation) => current.Include(navigation.Name));
        }

        return query;
    }

    /// <summary>
    /// The page of OrmLite's <c>Page(pageIndex + 1, pageSize)</c> after the newest (highest id) first.
    /// </summary>
    private static IQueryable<T> Page(IQueryable<T> query, int? pageIndex, int? pageSize)
    {
        return query.OrderByDescending(e => e.ID).OrmLitePage(pageIndex, pageSize);
    }

    private static void NoCommandFilter(Action<IDbCommand> commandFilter)
    {
        if (commandFilter != null)
        {
            throw new NotSupportedException("A command filter of UpdateAdd is OrmLite only.");
        }
    }
}
