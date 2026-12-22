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
using System.Collections.Generic;

using SpinYaff.Core.Model;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The OrmLite implementation of <see cref="IThanksStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteThanksStore : IThanksStore
{
    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<Thanks> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteThanksStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteThanksStore(IRepository<Thanks> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public long ThanksFromUser(int thanksFromUserId)
    {
        return repository.Count(thanks => thanks.ThanksFromUserID == thanksFromUserId);
    }

    /// <inheritdoc />
    public (int Posts, string ThanksReceived) ThanksToUser(int thanksToUserId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Thanks>();

        expression.Where<Thanks>(t => t.ThanksToUserID == thanksToUserId).Select(
            u => new { ThankesPosts = Sql.CountDistinct(u.MessageID), ThankesReceived = Sql.Count("*") });

        return repository.DbAccess
            .Execute(db => db.Connection.Single<(int Posts, string ThanksReceived)>(expression));
    }

    /// <inheritdoc />
    public void AddMessageThanks(int fromUserId, int toUserId, int messageId, ReactionType reaction = ReactionType.Love)
    {
        repository.Insert(
            new Thanks
            {
                ThanksFromUserID = fromUserId,
                ThanksToUserID = toUserId,
                MessageID = messageId,
                ThanksDate = DateTime.UtcNow,
                Reaction = (int)reaction
            });
    }

    /// <inheritdoc />
    public void UpdateMessageReaction(int fromUserId, int messageId, ReactionType reaction)
    {
        repository.UpdateOnly(
            () => new Thanks { Reaction = (int)reaction },
            t => t.ThanksFromUserID == fromUserId && t.MessageID == messageId);
    }

    /// <inheritdoc />
    public List<Tuple<Thanks, User>> MessageGetThanksList(int messageId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Thanks>();

        expression.Join<User>((a, b) => a.ThanksFromUserID == b.ID).Where<Thanks>(b => b.MessageID == messageId);

        return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Thanks, User>(expression));
    }

    /// <inheritdoc />
    public List<Tuple<Thanks, User>> MessagesGetThanksList(List<int> messageIds)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Thanks>();

        expression.Join<User>((a, b) => a.ThanksFromUserID == b.ID).Where<Thanks>(b => Sql.In(b.MessageID, messageIds));

        return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Thanks, User>(expression));
    }

    /// <inheritdoc />
    public void RemoveMessageThanks(int fromUserId, int messageId)
    {
        repository.Delete(t => t.ThanksFromUserID == fromUserId && t.MessageID == messageId);
    }

    /// <inheritdoc />
    public bool ThankedMessage(int messageId, int userId)
    {
        var thankCount = repository.Count(t => t.MessageID == messageId && t.ThanksFromUserID == userId);

        return thankCount > 0;
    }
}
