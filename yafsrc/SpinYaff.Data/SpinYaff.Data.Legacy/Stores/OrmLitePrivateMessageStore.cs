/* Yet Another Forum.NET
*Copyright (C) 2003-2005 Bjørnar Henden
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
using System.Collections.Generic;
using System.Threading.Tasks;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The OrmLite implementation of <see cref="IPrivateMessageStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLitePrivateMessageStore : IPrivateMessageStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<PrivateMessage> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLitePrivateMessageStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLitePrivateMessageStore(IRepository<PrivateMessage> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public async Task<List<PrivateMessage>> GetConversationAsync(int userId, int toUserId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<PrivateMessage>();

        // Get conversations from From user to To User
        expression.Where(p => p.FromUserId == userId && p.ToUserId == toUserId && (p.Flags & 2) != 2)
            .Select<PrivateMessage>(p => p);

        var expression2 = OrmLiteConfig.DialectProvider.SqlExpression<PrivateMessage>();

        // Get conversations from To user to From User
        expression2.Where(p => p.ToUserId == userId && p.FromUserId == toUserId && (p.Flags & 4) != 4)
            .Select<PrivateMessage>(p => p);

        // clear lazy data.
        BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));

        // Mark all to messages as read
        await repository.DbAccess.ExecuteAsync(
            db =>
            {
                var updateExpression = OrmLiteConfig.DialectProvider.SqlExpression<PrivateMessage>();

                return db.ExecuteSqlAsync(
                    $" update {updateExpression.Table<PrivateMessage>()} set {updateExpression.Column<PrivateMessage>(x => x.Flags)} = {updateExpression.Column<PrivateMessage>(x => x.Flags)} | 1 where {updateExpression.Column<PrivateMessage>(x => x.FromUserId)} = {toUserId} and {updateExpression.Column<PrivateMessage>(x => x.ToUserId)} = {userId}");
            });

        var list = await repository.DbAccess.ExecuteAsync(
            db => db.SelectAsync(expression.UnionAll(expression2)));

        return [.. list.OrderBy(x => x.ID)];
    }

    /// <inheritdoc />
    public async Task DeleteConversationAsync(int userId, int toUserId)
    {
        // Delete From UserId
        await repository.DbAccess.ExecuteAsync(
            db =>
            {
                var updateExpression = OrmLiteConfig.DialectProvider.SqlExpression<PrivateMessage>();

                return db.ExecuteSqlAsync(
                    $" update {updateExpression.Table<PrivateMessage>()} set {updateExpression.Column<PrivateMessage>(x => x.Flags)} = {updateExpression.Column<PrivateMessage>(x => x.Flags)} | 2 where {updateExpression.Column<PrivateMessage>(x => x.FromUserId)} = {userId} and {updateExpression.Column<PrivateMessage>(x => x.ToUserId)} = {toUserId}");
            });

        await repository.DeleteAsync(
            x => x.FromUserId == userId && x.ToUserId == toUserId && (x.Flags & 4) == 4 && (x.Flags & 2) == 2);

        // Delete to UserId
        await repository.DbAccess.ExecuteAsync(
            db =>
            {
                var updateExpression = OrmLiteConfig.DialectProvider.SqlExpression<PrivateMessage>();

                return db.ExecuteSqlAsync(
                    $" update {updateExpression.Table<PrivateMessage>()} set {updateExpression.Column<PrivateMessage>(x => x.Flags)} = {updateExpression.Column<PrivateMessage>(x => x.Flags)} | 4 where {updateExpression.Column<PrivateMessage>(x => x.ToUserId)} = {userId} and {updateExpression.Column<PrivateMessage>(x => x.FromUserId)} = {toUserId}");
            });

        await repository.DeleteAsync(
            x => x.ToUserId == userId && x.FromUserId == toUserId && (x.Flags & 4) == 4 && (x.Flags & 2) == 2);
    }

    /// <inheritdoc />
    public async Task<List<User>> GetUserListAsync(int userId)
    {
        var list = await repository.DbAccess.ExecuteAsync(
            db =>
            {
                var expression = db.From<PrivateMessage>(db.TableAlias("from"));

                expression.Where(
                    from => Sql.TableAlias(from.FromUserId, "from") == userId
                            && (Sql.TableAlias(from.Flags, "from") & 2) != 2);

                // Get from user friends
                expression.Join<User>(
                        (from, u) => u.ID == Sql.TableAlias(from.ToUserId, "from") && u.ID != userId)
                    .Select<User>(u => u);

                var expression2 = db.From<PrivateMessage>(db.TableAlias("to"));

                expression2.Where(
                    to => Sql.TableAlias(to.ToUserId, "to") == userId
                          && (Sql.TableAlias(to.Flags, "to") & 4) != 4);

                // Get from user friends
                expression2.Join<User>(
                        (to, u) => u.ID == Sql.TableAlias(to.FromUserId, "to") && u.ID != userId)
                    .Select<User>(u => u);

                return db.SelectAsync<User, PrivateMessage>(expression.UnionAll(expression2));
            });

        return [.. list.DistinctBy(x => x.ID).OrderBy(x => x.Name)];
    }

    /// <inheritdoc />
    public async Task<User> GetLatestConversationUserAsync(int userId)
    {
        var list = await repository.DbAccess.ExecuteAsync(db =>
        {
            var expression = db.From<PrivateMessage>(db.TableAlias("from"));

            expression.Where(from =>
                Sql.TableAlias(from.ToUserId, "from") == userId && (Sql.TableAlias(from.Flags, "from") & 4) != 4 &&
                (Sql.TableAlias(from.Flags, "from") & 1) != 1);

            expression.Join<User>((from, u) => u.ID == Sql.TableAlias(from.FromUserId, "from"));

            // the newest message last
            expression.OrderBy(from => Sql.TableAlias(from.Created, "from"))
                .ThenBy(from => Sql.TableAlias(from.ID, "from"));

            expression.Select<User>(u => u);

            return db.SelectAsync<User>(expression);
        });

        return list.LastOrDefault();
    }

    /// <inheritdoc />
    public Task<int> PruneAllAsync(int boardId, int days)
    {
        days = Math.Max(days, 1);

        return repository.DbAccess.ExecuteAsync(
            db =>
            {
                var q = db.From<PrivateMessage>();

                q.Where(
                    $"{OrmLiteConfig.DialectProvider.DateDiffFunction("dd", q.Column<PrivateMessage>(b1 => b1.Created, true), OrmLiteConfig.DialectProvider.GetUtcDateFunction())} > {days}");

                // only the messages of this board
                q.And(m => Sql.In(m.FromUserId, db.From<User>().Where(u => u.BoardID == boardId).Select(u => u.ID)));

                return db.DeleteAsync(q);
            });
    }

    /// <inheritdoc />
    public long CountBoardMessages(int boardId)
    {
        return repository.DbAccess.Execute(
            db =>
            {
                var q = db.Connection.From<PrivateMessage>()
                    .Where(m => (m.Flags & 2) != 2 || (m.Flags & 4) != 4)
                    .And(m => Sql.In(m.FromUserId, db.Connection.From<User>().Where(u => u.BoardID == boardId).Select(u => u.ID)));

                return db.Connection.Count(q);
            });
    }

    /// <inheritdoc />
    public Task<Dictionary<int, int>> GetLastConversationIdsAsync(int userId)
    {
        return this.repository.DbAccess.ExecuteAsync(
            async db =>
            {
                var sent = await db.DictionaryAsync<int, int>(
                    db.From<PrivateMessage>().Where(p => p.FromUserId == userId && (p.Flags & 2) != 2)
                        .GroupBy(p => p.ToUserId).Select(p => new { p.ToUserId, Id = Sql.Max(p.ID) }));

                var received = await db.DictionaryAsync<int, int>(
                    db.From<PrivateMessage>().Where(p => p.ToUserId == userId && (p.Flags & 4) != 4)
                        .GroupBy(p => p.FromUserId).Select(p => new { p.FromUserId, Id = Sql.Max(p.ID) }));

                return MergeLastIds(sent, received);
            });
    }

    /// <inheritdoc />
    public Task MarkAllReadAsync(int toUserId)
    {
        // quoted columns, as the other updates of the store (50-09: the unquoted names of the test data page failed on PostgreSQL)
        return this.repository.DbAccess.ExecuteAsync(
            db =>
            {
                var updateExpression = OrmLiteConfig.DialectProvider.SqlExpression<PrivateMessage>();

                return db.ExecuteSqlAsync(
                    $" update {updateExpression.Table<PrivateMessage>()} set {updateExpression.Column<PrivateMessage>(x => x.Flags)} = {updateExpression.Column<PrivateMessage>(x => x.Flags)} | 1 where {updateExpression.Column<PrivateMessage>(x => x.ToUserId)} = {toUserId}");
            });
    }

    /// <summary>
    /// Keeps the higher id of the sent and the received messages of each conversation.
    /// </summary>
    /// <param name="sent">The last sent message id by the receiving user id.</param>
    /// <param name="received">The last received message id by the sending user id.</param>
    /// <returns>The merged ids (in <paramref name="sent"/>).</returns>
    private static Dictionary<int, int> MergeLastIds(Dictionary<int, int> sent, Dictionary<int, int> received)
    {
        foreach (var (otherUserId, id) in received)
        {
            if (!sent.TryGetValue(otherUserId, out var sentId) || sentId < id)
            {
                sent[otherUserId] = id;
            }
        }

        return sent;
    }
}
