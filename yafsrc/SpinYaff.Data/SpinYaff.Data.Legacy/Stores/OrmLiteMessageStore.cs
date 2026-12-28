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
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Model;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The OrmLite implementation of <see cref="IMessageStore"/> (the bodies of the former repository extensions, moved unchanged).
/// </summary>
internal class OrmLiteMessageStore : IMessageStore
{

    private static int GetMessageCount(
        int topicId,
        bool showDeleted,
        DateTime sincePostedDate,
        DateTime toPostedDate)
    {
        // -- find total returned count
        return BoardContext.Current.GetRepository<Message>().DbAccess.Execute(
            db =>
                {
                    var countTotalExpression = db.Connection.From<Message>();

                    countTotalExpression.Where<Message>(
                        m => m.TopicID == topicId && (m.Flags & 16) == 16 && m.Posted >= sincePostedDate &&
                             m.Posted <= toPostedDate);

                    if (!showDeleted)
                    {
                        countTotalExpression.And(m => (m.Flags & 8) != 8);
                    }

                    countTotalExpression.Select(Sql.Count($"{countTotalExpression.Column<Message>(x => x.ID)}"));

                    return db.Connection.SqlScalar<int>(countTotalExpression);
                });
    }

    /// <summary>
    /// The repository the operations work on.
    /// </summary>
    private readonly IRepository<Message> repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrmLiteMessageStore"/> class.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    public OrmLiteMessageStore(IRepository<Message> repository)
    {
        this.repository = repository;
    }

    /// <inheritdoc />
    public bool RepliedTopic(int topicId, int userId)
    {
        return repository.Count(m => m.TopicID == topicId && m.UserID == userId) > 0;
    }

    /// <inheritdoc />
    public Message GetMessage(int messageId)
    {
        return repository.DbAccess.Execute(db => db.Connection.LoadSingleById<Message>(messageId));
    }

    /// <inheritdoc />
    public Tuple<Topic, Message, User, Forum> GetMessageAsTuple(int messageId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Topic>();

        expression.Join<Message>((t, m) => m.TopicID == t.ID).Join<Message, User>((m, u) => u.ID == m.UserID)
            .Join<Forum>((t, f) => f.ID == t.ForumID).Where<Message>(m => m.ID == messageId);

        return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Topic, Message, User, Forum>(expression))
            .FirstOrDefault();
    }

    /// <inheritdoc />
    public Tuple<Topic, Message, User, Forum> GetMessageWithAccess(int messageId, int userId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Topic>();

        expression.Join<Message>((t, m) => m.TopicID == t.ID).Join<Message, User>((m, u) => u.ID == m.UserID)
            .Join<Forum>((t, f) => f.ID == t.ForumID).LeftJoin<ActiveAccess>((t, x) => x.ForumID == t.ForumID)
            .Where<Message, ActiveAccess>((m, x) => m.ID == messageId && x.UserID == userId && x.ReadAccess);

        return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Topic, Message, User, Forum>(expression))
            .FirstOrDefault();
    }

    /// <inheritdoc />
    public List<Tuple<Forum, Topic, Message>> GetDeletedMessages(int boardId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Forum>();

        expression.Join<Forum, Category>((forum, category) => category.ID == forum.CategoryID)
            .Join<Topic>((f, t) => t.ForumID == f.ID).Join<Topic, Message>((t, m) => m.TopicID == t.ID)
            .Where<Message, Category>((m, category) => category.BoardID == boardId && (m.Flags & 8) == 8 && (category.Flags & 1) == 1);

        return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Forum, Topic, Message>(expression));
    }

    /// <inheritdoc />
    public List<PagedMessage> GetDeletedMessagesPaged(int boardId, int pageIndex, int pageSize)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Forum>();

        expression.Join<Forum, Category>((forum, category) => category.ID == forum.CategoryID)
            .Join<Topic>((f, t) => t.ForumID == f.ID).Join<Topic, Message>((t, m) => m.TopicID == t.ID)
            .Join<Message, User>((m, u) => u.ID == m.UserID)
            .Where<Message, Category>((m, category) => category.BoardID == boardId && (m.Flags & 8) == 8 && (category.Flags & 1) == 1);

        // -- count total
        var countTotalExpression = expression;

        var countTotalSql = countTotalExpression
            .Select(Sql.Count($"{countTotalExpression.Column<Message>(x => x.ID)}")).ToSelectStatement();

        expression.Select<Forum, Topic, Message, User>(
            (g, d, m, u) => new {
                m.UserID,
                UserName = u.Name,
                u.DisplayName,
                u.Suspended,
                TopicID = d.ID,
                Topic = d.TopicName,
                d.Priority,
                d.Description,
                d.Status,
                d.Styles,
                d.PollID,
                TopicOwnerID = d.UserID,
                d.AnswerMessageId,
                TopicFlags = d.Flags,
                ForumFlags = g.Flags,
                ForumName = g.Name,
                MessageID = m.ID,
                m.Posted,
                Message = m.MessageText,
                m.IP,
                m.Flags,
                m.EditReason,
                m.IsModeratorChanged,
                IsDeleted =
                    Sql.Custom<bool>(
                        $"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<Message>(x => x.Flags, true)}&8")})"),
                m.Position,
                m.DeleteReason,
                m.ExternalMessageId,
                d.Views,
                d.ForumID,
                Edited = m.Edited ?? m.Posted,
                TotalRows = Sql.Custom($"({countTotalSql})")
            });

        // Set Paging
        expression.Page(pageIndex + 1, pageSize);

        return repository.DbAccess.Execute(db => db.Connection.Select<PagedMessage>(expression));
    }

    /// <inheritdoc />
    public List<PagedMessage> PostListPaged(int topicId, int userId, bool updateViewCount, bool showDeleted, DateTime sincePostedDate, DateTime toPostedDate, int pageIndex, int pageSize, int messagePosition)
    {
        if (updateViewCount)
        {
            BoardContext.Current.GetRepository<Topic>().UpdateAdd(
                () => new Topic { Views = 1 },
                t => t.ID == topicId);
        }

        // Get Total Rows
        var totalRows = GetMessageCount(topicId, showDeleted, sincePostedDate, toPostedDate);

        // the (0-based) page that is queried
        var queryPageIndex = pageIndex;

        if (messagePosition > 0)
        {
            // Change index to the page containing the message
            queryPageIndex = messagePosition / pageSize;

            // the returned PageIndex is used as the (1-based) page number in the url, 0 is the first page
            pageIndex = queryPageIndex > 0 ? queryPageIndex + 1 : 0;
        }

        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

        return repository.DbAccess.Execute(
            db =>
                {
                    expression.Join<User>((m, u) => u.ID == m.UserID).Join<Topic>((m, t) => t.ID == m.TopicID)
                        .Join<Topic, Forum>((t, f) => f.ID == t.ForumID)
                        .Join<Forum, Category>((f, c) => c.ID == f.CategoryID)
                        .Join<User, Rank>((u, r) => r.ID == u.RankID);

                    expression.Where<Message>(
                        m => m.TopicID == topicId && (m.Flags & 16) == 16 && m.Posted >= sincePostedDate &&
                             m.Posted <= toPostedDate);

                    if (!showDeleted)
                    {
                        expression.And(m => (m.Flags & 8) != 8);
                    }

                    var pageIndexCheck = queryPageIndex + 1;
                    var totalPages = IPagerExtensions.PageCount(totalRows, pageSize);

                    if (totalPages == 0)
                    {
                        totalPages = 1;
                    }

                    if (pageIndexCheck > totalPages)
                    {
                        // Fix if position is wrong
                        expression.OrderBy<Message>(m => m.Posted).ThenBy<Message>(m => m.ID).Page(totalPages, pageSize);
                    }
                    else
                    {
                        // posts of the same second (MySQL saves whole seconds) in the order they were posted
                        expression.OrderBy<Message>(m => m.Posted).ThenBy<Message>(m => m.ID).Page(queryPageIndex + 1, pageSize);
                    }

                    var reputationExpression = db.Connection.From<ReputationVote>(db.Connection.TableAlias("x"));
                    reputationExpression.Where(
                        $"""
                         x.{reputationExpression.Column<ReputationVote>(x => x.ReputationToUserID)}={expression.Column<User>(b => b.ID, true)}
                                                                 and x.{reputationExpression.Column<ReputationVote>(x => x.ReputationFromUserID)}={userId}
                         """);
                    var reputationSql = reputationExpression
                        .Select($"{reputationExpression.Column<ReputationVote>(x => x.VoteDate)}").Limit(1)
                        .ToSelectStatement();

                    var isThankByUserExpression = db.Connection.From<Thanks>(db.Connection.TableAlias("ta"));
                    isThankByUserExpression.Where(
                        $"""
                         ta.{isThankByUserExpression.Column<Thanks>(x => x.ThanksFromUserID)}={userId}
                                                             and ta.{isThankByUserExpression.Column<Thanks>(x => x.MessageID)}={expression.Column<Message>(x => x.ID, true)}
                         """);
                    var isThankByUserSql = isThankByUserExpression.Select(Sql.Count("1")).ToSelectStatement();

                    var thanksCountExpression = db.Connection.From<Thanks>(db.Connection.TableAlias("ta"));
                    thanksCountExpression.Where(
                        $"ta.{thanksCountExpression.Column<Thanks>(x => x.MessageID)}={expression.Column<Message>(x => x.ID, true)}");
                    var thanksCountSql = thanksCountExpression
                        .Select(Sql.Count($"{thanksCountExpression.Column<Thanks>(x => x.ID)}")).ToSelectStatement();

#pragma warning disable IDE0075
#pragma warning disable S1125 // Boolean literals should not be redundant
                    expression.Select<Message, User, Topic, Forum, Category, Rank>(
                        (m, b, d, g, h, c) => new
                                                  {
                                                      TopicID = d.ID,
                                                      Topic = d.TopicName,
                                                      d.Priority,
                                                      d.Description,
                                                      d.Status,
                                                      d.Styles,
                                                      d.PollID,
                                                      TopicOwnerID = d.UserID,
                                                      d.AnswerMessageId,
                                                      TopicFlags = d.Flags,
                                                      ForumFlags = g.Flags,
                                                      ForumName = g.Name,
                                                      MessageID = m.ID,
                                                      m.Posted,
                                                      m.MessageText,
                                                      UserID = b.ID,
                                                      m.IP,
                                                      m.Flags,
                                                      m.EditReason,
                                                      m.IsModeratorChanged,
                                                      IsDeleted =
                                                          Sql.Custom<bool>(
                                                              $"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<Message>(x => x.Flags, true)}&8")})"),
                                                      m.Position,
                                                      m.DeleteReason,
                                                      m.ExternalMessageId,
                                                      UserName = m.UserName ?? b.Name,
                                                      DisplayName = m.UserDisplayName ?? b.DisplayName,
                                                      b.BlockFlags,
                                                      b.Suspended,
                                                      b.Joined,
                                                      b.Avatar,
                                                      b.Signature,
                                                      Posts = b.NumPosts,
                                                      b.Points,
                                                      ReputationVoteDate =
                                                          Sql.Custom<DateTime>(
                                                              $"{OrmLiteConfig.DialectProvider.IsNullFunction(reputationSql, "null")}"),
                                                      IsGuest =
                                                          Sql.Custom<bool>(
                                                              $"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<User>(x => x.Flags, true)}&4")})"),
                                                      d.Views,
                                                      d.ForumID,
                                                      RankName = c.Name,
                                                      RankStyle = c.Style,
                                                      Style = b.UserStyle,
                                                      Edited = m.Edited ?? m.Posted,
                                                      HasAvatarImage = b.AvatarImage != null ? true : false,
                                                      IsThankedByUser = Sql.Custom($"({isThankByUserSql})"),
                                                      ThanksNumber = Sql.Custom($"({thanksCountSql})"),
                                                      PageIndex = pageIndex,
                                                      TotalRows = totalRows
                                                  });
#pragma warning restore S1125 // Boolean literals should not be redundant
#pragma warning restore IDE0075

                    return db.Connection.Select<PagedMessage>(expression);
                });
    }

    /// <inheritdoc />
    public List<Tuple<Message, User>> LastPosts(int topicId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

        expression.Join<Message, User>((m, u) => m.UserID == u.ID)
            .Where<Message>(m => m.TopicID == topicId && (m.Flags & 24) == 16).OrderByDescending(m => m.Posted)
            .Take(10);

        return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Message, User>(expression));
    }

    /// <inheritdoc />
    public IOrderedEnumerable<Message> GetAllUserMessages(int userId)
    {
        return repository.DbAccess.Execute(db => db.Connection.LoadSelect<Message>(m => m.UserID == userId)
            .OrderByDescending(m => m.Posted));
    }

    /// <inheritdoc />
    public List<Tuple<Message, Topic, User>> GetAllUserMessagesWithAccess(int boardId, int userId, int pageUserId, int count)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

        expression.Join<User>((a, b) => b.ID == a.UserID)
            .Join<Topic>((a, c) => c.ID == a.TopicID)
            .Join<Topic, Forum>((c, d) => d.ID == c.ForumID)
            .Join<Forum, Category>((d, e) => e.ID == d.CategoryID)
            .Join<Forum, ActiveAccess>((forum, access) => access.ForumID == forum.ID)
            .Where<Topic, Message, ActiveAccess, Category>(
                (topic, message, x, e) => message.UserID == userId && x.UserID == pageUserId && x.ReadAccess &&
                                          e.BoardID == boardId && (e.Flags & 1) == 1 && (topic.Flags & 8) != 8 &&
                                          (message.Flags & 8) != 8 && (message.Flags & 16) == 16).OrderByDescending<Message>(x => x.Posted)
            .Take(count);

        return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Message, Topic, User>(expression));
    }

    /// <inheritdoc />
    public IEnumerable<SearchMessage> GetAllSearchMessagesByForum(int forumId, List<Tag> topicTags, DateTime? changedSince = null)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Forum>();

        expression.Join<Topic>((forum, topic) => topic.ForumID == forum.ID)
            .Join<Topic, Message>((topic, message) => message.TopicID == topic.ID)
            .Join<Message, User>((message, user) => user.ID == message.UserID).Where<Forum, Topic, Message>(
                (forum, topic, message) => forum.ID == forumId && (topic.Flags & 8) != 8 &&
                                           (message.Flags & 8) != 8 && (message.Flags & 16) == 16 &&
                                           topic.TopicMovedID == null);

        if (changedSince.HasValue)
        {
            var since = changedSince.Value;

            expression.And<Message>(message => message.Posted > since || message.Edited > since);
        }

        expression.OrderByDescending<Message>(x => x.Posted);

        return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Forum, Topic, Message, User>(expression))
            .ConvertAll(x => new SearchMessage(x, topicTags));
    }

    /// <inheritdoc />
    public async Task ApproveAsync(int messageId, int forumId)
    {
        var message = repository.GetMessage(messageId);

        var flags = message.MessageFlags;

        flags.IsApproved = true;

        // -- update Message table, set message flag to approved
        await repository.UpdateFlagsAsync(messageId, flags.BitValue);

        if (!await BoardContext.Current.GetRepository<Forum>().ExistsAsync(f => f.ID == forumId && (f.Flags & 4) == 4))
        {
            // -- update User table to increase post count
            await BoardContext.Current.GetRepository<User>().UpdateAddAsync(
                () => new User { NumPosts = 1 },
                u => u.ID == message.UserID);

            await BoardContext.Current.GetRepository<User>().PromoteAsync(message.UserID);
        }

        // -- update Forum table with last topic/post info
        await BoardContext.Current.GetRepository<Forum>().UpdateOnlyAsync(
            () => new Forum
            {
                LastPosted = message.Posted,
                LastTopicID = message.TopicID,
                LastMessageID = message.ID,
                LastUserID = message.UserID,
                LastUserName = message.UserName,
                LastUserDisplayName = message.UserDisplayName
            },
            x => x.ID == message.Topic.ForumID);

        var numPostsCount = (await repository.CountAsync(m => m.TopicID == message.TopicID && (m.Flags & 8) != 8))
            .ToType<int>();

        await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
            () => new Topic { NumPosts = numPostsCount },
            x => x.ID == message.TopicID);

        // -- the last post of the topic: the approved post only if no newer post was approved before (an older post
        // that waited for the approval became the last post although newer posts were shown)
        await BoardContext.Current.GetRepository<Topic>().UpdateLastPostAsync(message.TopicID);

        // the search index has the flags of the post (not approved posts are only found by moderators)
        await this.UpdateSearchIndexAsync(message, forumId, flags.BitValue);

        BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(forumId));

        // the post is visible now (saved approved or approved by a moderator): real-time update of the pages
        BoardContext.Current.Get<IRaiseEvent>().Raise(
            new PostPublishedEvent(message.Topic.ForumID, message.TopicID, message.ID, message.Position == 0));
    }

    /// <inheritdoc />
    public Task UpdateFlagsAsync(int messageId, int flags)
    {
        return repository.UpdateOnlyAsync(() => new Message { Flags = flags }, u => u.ID == messageId);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(int forumId, int topicId, Message message, bool isModeratorChanged, string deleteReason, bool deleteLinked, bool eraseMessage, bool isTopicDeleteAction = false)
    {
        var forum = await BoardContext.Current.GetRepository<Forum>().GetByIdAsync(forumId);

        await this.DeleteRecursivelyAsync(
            forum,
            topicId,
            message,
            isModeratorChanged,
            deleteReason,
            deleteLinked,
            eraseMessage,
            isTopicDeleteAction);

        await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(new UpdateTopicLastPostEvent(forumId, topicId));

        BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(forumId));
    }

    /// <inheritdoc />
    public async Task RestoreAsync(int forumId, int topicId, Message message, bool restoreLinked = true)
    {
        await this.RestoreRecursivelyAsync(
            forumId,
            topicId,
            message,
            restoreLinked);

        await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(new UpdateTopicLastPostEvent(forumId, topicId));

        BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(forumId));
    }

    /// <inheritdoc />
    public async Task MoveAsync(Topic oldTopic, Message message, int moveToTopicId, bool moveAll)
    {
        await this.MoveAsync(message, moveToTopicId);

        if (moveAll)
        {
            // moveAll=true anyway
            // it's in charge of moving answers of moved post
            var replies = await repository.GetAsync(m => m.ReplyTo == message.ID);

            foreach (var reply in replies)
            {
                await this.MoveRecursivelyAsync(reply, moveToTopicId);
            }
        }

        // the answer of the old topic was moved: the old topic has no answer anymore, the message is no
        // answer in the new topic
        if (oldTopic.AnswerMessageId is { } answerId
            && await repository.ExistsAsync(m => m.ID == answerId && m.TopicID != oldTopic.ID))
        {
            await BoardContext.Current.GetRepository<Topic>().RemoveAnswerMessageAsync(oldTopic.ID);

            var answer = await repository.GetByIdAsync(answerId);
            var answerFlags = answer.MessageFlags;

            answerFlags.IsAnswer = false;

            await repository.UpdateFlagsAsync(answerId, answerFlags.BitValue);
        }

        // the moved posts are in the other topic (and maybe forum) now
        await repository.UpdateSearchIndexOfTopicAsync(moveToTopicId);

        var topic = await BoardContext.Current.GetRepository<Topic>().GetByIdAsync(moveToTopicId);

        var newForumId = topic.ForumID;

        await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(new UpdateTopicLastPostEvent(newForumId, moveToTopicId));
        await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(new UpdateTopicLastPostEvent(oldTopic.ForumID, oldTopic.ID));

        BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(newForumId));
        BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(oldTopic.ForumID));
    }

    /// <inheritdoc />
    public List<Message> Replies(int messageId)
    {
        return repository.DbAccess.Execute(
            db => db.Connection.LoadSelect<Message>(m => (m.Flags & 16) == 16 && m.ReplyTo == messageId));
    }

    /// <inheritdoc />
    public (int MessagePosition, int MessageID) FindUnread(int topicId, int? messageId, DateTime lastRead, bool showDeleted)
    {
        var minDateTime = DateTimeHelper.SqlDbMinTime().AddYears(-1);

        // the position of the message among the posts the user sees (the pages list only these), the stored
        // position also counts the deleted and not approved posts: the page of the message was wrong
        (int MessagePosition, int MessageID) VisiblePosition((int MessagePosition, int MessageID) found)
        {
            if (found.MessageID <= 0)
            {
                return found;
            }

            var posted = repository.GetById(found.MessageID).Posted;
            var id = found.MessageID;

            // the posts are listed by date and id (posts of the same second, MySQL saves whole seconds)
            var position = showDeleted
                               ? repository.Count(
                                   m => m.TopicID == topicId && (m.Flags & 16) == 16
                                        && (m.Posted < posted || m.Posted == posted && m.ID < id))
                               : repository.Count(
                                   m => m.TopicID == topicId && (m.Flags & 16) == 16 && (m.Flags & 8) != 8
                                        && (m.Posted < posted || m.Posted == posted && m.ID < id));

            return ((int)position, found.MessageID);
        }

        (int MessagePosition, int MessageID) message;

        if (messageId.HasValue)
        {
            message = repository.DbAccess.Execute(
                db =>
                {
                    var expression = db.Connection.From<Message>();

                    if (showDeleted)
                    {
                        expression.Where<Message>(
                            m => m.ID == messageId && m.TopicID == topicId && (m.Flags & 16) == 16);
                    }
                    else
                    {
                        expression.Where<Message>(
                            m => m.ID == messageId && m.TopicID == topicId && (m.Flags & 16) == 16 &&
                                 (m.Flags & 8) != 8);
                    }

                    expression.OrderBy(m => m.Posted);

                    expression.Limit(1);

                    expression.Select(m => new { MessagePosition = m.Position, MessageID = m.ID });

                    return db.Connection.Single<(int MessagePosition, int MessageID)>(expression);
                });

            if (message.MessageID > 0)
            {
                return VisiblePosition(message);
            }
        }

        // -- if value > yaf db min value (1-1-1903) we are looking for first unread
        if (lastRead > minDateTime)
        {
            // -- a message with the id was not found, or we are looking for first unread or last post
            message = repository.DbAccess.Execute(
                db =>
                {
                    var expression = db.Connection.From<Message>();

                    if (showDeleted)
                    {
                        expression.Where<Message>(
                            m => m.TopicID == topicId && (m.Flags & 16) == 16 && m.Posted > lastRead);
                    }
                    else
                    {
                        expression.Where<Message>(
                            m => m.TopicID == topicId && (m.Flags & 16) == 16 && (m.Flags & 8) != 8 &&
                                 m.Posted > lastRead);
                    }

                    expression.OrderBy(m => m.Posted);

                    expression.Limit(1);

                    expression.Select(m => new { MessagePosition = m.Position, MessageID = m.ID });

                    return db.Connection.Single<(int MessagePosition, int MessageID)>(expression);
                });

            if (message.MessageID > 0)
            {
                return VisiblePosition(message);
            }
        }

        // -- if first unread was not found, or we're looking for last posted
        message = repository.DbAccess.Execute(
            db =>
            {
                var expression = db.Connection.From<Message>();

                if (showDeleted)
                {
                    expression.Where<Message>(m => m.TopicID == topicId && (m.Flags & 16) == 16);
                }
                else
                {
                    expression.Where<Message>(
                        m => m.TopicID == topicId && (m.Flags & 16) == 16 && (m.Flags & 8) != 8);
                }

                if (lastRead > minDateTime)
                {
                    expression.OrderByDescending(m => m.Posted);
                }
                else
                {
                    expression.OrderBy(m => m.Posted);
                }

                expression.Limit(1);

                expression.Select(m => new { MessagePosition = m.Position, MessageID = m.ID });

                return db.Connection.Single<(int MessagePosition, int MessageID)>(expression);
            });

        return VisiblePosition(message);
    }

    /// <inheritdoc />
    public async Task ReportResolveAsync(int messageId, int userId)
    {
        await BoardContext.Current.GetRepository<MessageReported>().UpdateOnlyAsync(
            () => new MessageReported { Resolved = true, ResolvedBy = userId, ResolvedDate = DateTime.UtcNow },
            m => m.ID == messageId);

        var flags = new MessageFlags(
            await repository.DbAccess.ExecuteAsync(
                db => db.ScalarAsync<Message, int>(m => m.Flags, m => m.ID == messageId)))
        {
            IsReported = false
        };

        await repository.UpdateFlagsAsync(messageId, flags.BitValue);

        BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));
    }

    /// <inheritdoc />
    public async Task<Message> SaveNewAsync(Forum forum, Topic topic, User user, string message, string guestUserName, string ipAddress, DateTime posted, int? replyTo, MessageFlags flags)
    {
        int position;

        var maxPosition = repository.DbAccess.Execute(
            db => db.Connection.Scalar<Message, int?>(m => Sql.Max(m.Position), m => m.TopicID == topic.ID));

        if (maxPosition.HasValue)
        {
            // Normal Reply
            position = maxPosition.Value + 1;
        }
        else
        {
            // New Topic
            position = 0;
        }

        // Add points to Users total reputation points
        if (!BoardContext.Current.IsGuest)
        {
            await BoardContext.Current.GetRepository<User>().UpdateAddAsync(
                () => new User { Points = 3 },
                u => u.ID == user.ID);
        }

        var replaceName = BoardContext.Current.IsGuest ? guestUserName : BoardContext.Current.PageUser.DisplayName;

        var newMessage = new Message
        {
            UserID = user.ID,
            MessageText = message,
            TopicID = topic.ID,
            Posted = posted,
            UserName = guestUserName,
            UserDisplayName = replaceName,
            IP = ipAddress,
            ReplyTo = replyTo,
            Position = position,
            Indent = 0,
            Flags = flags.BitValue,
            ExternalMessageId = null
        };

        var newMessageId = await repository.InsertAsync(
            newMessage);

        newMessage.ID = newMessageId;

        // Add to search index (a reply gets the tags and the description of the topic, the tags of a new topic are
        // added to its index entries when they are saved)
        var newSearchMessage = new SearchMessage
        {
            MessageId = newMessageId,
            Message = message,
            Flags = flags.BitValue,
            Posted = posted.ToString(CultureInfo.InvariantCulture),
            UserName = user.Name,
            UserDisplayName = user.DisplayName,
            UserStyle = user.UserStyle,
            UserId = user.ID,
            TopicId = topic.ID,
            Topic = topic.TopicName,
            ForumId = forum.ID,
            TopicTags = BoardContext.Current.GetRepository<TopicTag>().ListAsDelimitedString(topic.ID),
            ForumName = forum.Name,
            Description = topic.Description
        };

        try
        {
            BoardContext.Current.Get<ISearch>().AddSearchIndexItem(newSearchMessage);
        }
        catch (Exception ex)
        {
            BoardContext.Current.Get<ILogger<IRepository<Message>>>().Error(ex, ex.Message);
        }

        if (flags.IsApproved)
        {
            await repository.ApproveAsync(newMessageId, forum.ID);
            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(forum.ID));
        }

        return newMessage;
    }

    /// <inheritdoc />
    public Task<List<Tuple<Topic, Message, User>>> UnapprovedAsync(int forumId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Topic>();

        expression.Join<Message>((topic, message) => message.TopicID == topic.ID)
            .Join<Message, User>((message, user) => message.UserID == user.ID).Where<Topic, Message>(
                (topic, message) => topic.ForumID == forumId && (message.Flags & 16) != 16 &&
                                    (topic.Flags & 8) != 8 && (message.Flags & 8) != 8);

        return repository.DbAccess.ExecuteAsync(db => db.SelectMultiAsync<Topic, Message, User>(expression));
    }

    /// <inheritdoc />
    public async Task UpdateAsync(short? priority, string message, string description, string status, string styles, string subject, string reasonOfEdit, bool isModeratorChanged, bool overrideApproval, Topic topic, Message originalMessage, Forum forum, User originalMessageUser, int editedBy, bool isPossibleSpam = false)
    {
        // MessageFlags returns a new instance on every get, so keep a local copy to modify
        var flags = originalMessage.MessageFlags;

        if (isPossibleSpam)
        {
            // an edit that is found as spam is hidden until a moderator approves it,
            // the approval counts the post of the user again
            if (flags.IsApproved && !forum.ForumFlags.IsTest)
            {
                await BoardContext.Current.GetRepository<User>().UpdateAddAsync(
                    () => new User { NumPosts = -1 },
                    u => u.ID == originalMessage.UserID);
            }

            flags.IsApproved = false;
        }
        else if (overrideApproval || !forum.ForumFlags.IsModerated)
        {
            flags.IsApproved = true;
        }

        // -- the newest version in the history (the key of a version is the message and the time of the edit)
        var lastEdited = BoardContext.Current.GetRepository<MessageHistory>().DbAccess.Execute(
            db => db.Connection.Scalar<MessageHistory, DateTime?>(
                m => Sql.Max(m.Edited),
                m => m.MessageID == originalMessage.ID));

        if (lastEdited.HasValue)
        {
            // -- MySQL saves whole seconds: an edit in the same second as the newest version gets the next second
            var edited = DateTime.UtcNow;

            if (edited < lastEdited.Value.AddSeconds(1))
            {
                edited = lastEdited.Value.AddSeconds(1);
            }

            // -- insert current message variant - use OriginalMessage in future
            await BoardContext.Current.GetRepository<MessageHistory>().InsertAsync(
                new MessageHistory
                {
                    MessageID = originalMessage.ID,
                    Message = originalMessage.MessageText,
                    IP = originalMessage.IP,
                    Edited = edited,
                    EditedBy = editedBy,
                    EditReason = reasonOfEdit,
                    IsModeratorChanged = originalMessage.IsModeratorChanged.Value,
                    Flags = originalMessage.Flags
                });
        }
        else
        {
            // -- save original message in the history if this is the first edit
            await BoardContext.Current.GetRepository<MessageHistory>().InsertAsync(
                new MessageHistory
                {
                    MessageID = originalMessage.ID,
                    Message = originalMessage.MessageText,
                    IP = originalMessage.IP,
                    Edited = originalMessage.Posted,
                    EditedBy = originalMessage.UserID,
                    EditReason = null,
                    IsModeratorChanged = originalMessage.IsModeratorChanged.Value,
                    Flags = originalMessage.Flags
                });
        }

        await repository.UpdateOnlyAsync(
            () => new Message
            {
                MessageText = message,
                Edited = DateTime.UtcNow,
                EditedBy = editedBy,
                Flags = flags.BitValue,
                IsModeratorChanged = isModeratorChanged,
                EditReason = reasonOfEdit
            },
            m => m.ID == originalMessage.ID);

        if (priority.HasValue)
        {
            await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
                () => new Topic { Priority = priority.Value },
                t => t.ID == originalMessage.TopicID);
        }

        if (subject.IsSet())
        {
            await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
                () => new Topic
                {
                    TopicName = subject, Description = description, Status = status, Styles = styles
                },
                t => t.ID == originalMessage.TopicID);
        }

        // Update Search index Item
        var updateMessage = new SearchMessage
        {
            MessageId = originalMessage.ID,
            Message = message,
            Flags = flags.BitValue,
            Posted = originalMessage.Posted.ToString(CultureInfo.InvariantCulture),
            UserName = originalMessageUser.Name,
            UserDisplayName = originalMessageUser.DisplayName,
            UserStyle = originalMessageUser.UserStyle,
            UserId = originalMessage.UserID,
            TopicId = originalMessage.TopicID,
            Topic = subject.IsSet() ? subject  : topic.TopicName,
            ForumId = forum.ID,
            ForumName = forum.Name,
            Description = description,
            TopicTags = BoardContext.Current.GetRepository<TopicTag>().ListAsDelimitedString(originalMessage.TopicID)
        };

        BoardContext.Current.Get<ISearch>().UpdateSearchIndexItem(updateMessage, true);

        if (forum.ForumFlags.IsModerated)
        {
            // If forum is moderated, make sure last post pointers are correct
            await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(
                new UpdateTopicLastPostEvent(forum.ID, originalMessage.TopicID));
        }
    }

    /// <inheritdoc />
    public DateTime? GetUserLastPosted(int userId, string ip = null)
    {
        // No try/catch here: a genuine DB failure must propagate rather than being treated as
        // "user has no post history", which callers use to skip the anti-flood posting delay.
        var lastPostedExpression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

        lastPostedExpression.Where(a => a.UserID == userId);

        if (ip is not null)
        {
            lastPostedExpression.And(a => a.IP == ip);
        }

        lastPostedExpression.Select(x => x.Posted).OrderByDescending(x => x.Posted)
            .Take(1)
            .ToMergedParamsSelectStatement();

        return repository.DbAccess
            .Execute(db => db.Connection.Column<DateTime?>(lastPostedExpression))
            .FirstOrDefault();
    }

    /// <summary>
    /// Delete all messages recursively.
    /// </summary>
    /// <param name="forum">
    /// The forum.
    /// </param>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="isModeratorChanged">
    /// The is moderator changed.
    /// </param>
    /// <param name="deleteReason">
    /// The delete reason.
    /// </param>
    /// <param name="deleteLinked">
    /// The delete linked.
    /// </param>
    /// <param name="eraseMessages">
    /// Delete Message from Db, only set IsDeleted flag
    /// </param>
    /// <param name="isTopicDeleteAction">
    /// Indicator if we delete the entire topic
    /// </param>
    private async Task DeleteRecursivelyAsync(Forum forum, int topicId, Message message, bool isModeratorChanged, string deleteReason, bool deleteLinked, bool eraseMessages, bool isTopicDeleteAction)
    {
        if (deleteLinked)
        {
            // Delete replies
            var replies = await repository.GetAsync(m => m.ReplyTo == message.ID);

            if (replies.HasItems())
            {
                foreach (var reply in replies)
                {
                    await this.DeleteRecursivelyAsync(
                        forum,
                        topicId,
                        reply,
                        isModeratorChanged,
                        deleteReason,
                        true,
                        eraseMessages,
                        isTopicDeleteAction);
                }
            }
        }

        // Ederon : erase message for good
        if (eraseMessages && BoardContext.Current.CurrentForumPage != null)
        {
            BoardContext.Current.Get<ILogger<IRepository<Message>>>().Log(
                BoardContext.Current.PageUserID,
                "YAF",
                BoardContext.Current.Get<ILocalization>().GetTextFormatted("DELETED_MESSAGE", message.ID),
                EventLogTypes.Information);
        }

        await this.DeleteInternalAsync(
            forum,
            topicId,
            message,
            isModeratorChanged,
            deleteReason,
            eraseMessages,
            isTopicDeleteAction);

        // Delete Message from Search Index
        BoardContext.Current.Get<ISearch>().DeleteSearchIndexRecordByMessageId(message.ID);
    }

    /// <summary>
    /// Restore all messages recursively.
    /// </summary>
    /// <param name="forumId">
    /// The forum Id.
    /// </param>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    /// <param name="message">
    /// The message.
    /// </param>
    private async Task RestoreRecursivelyAsync(int forumId, int topicId, Message message, bool restoreLinked)
    {
        // Restore replies
        var replies = restoreLinked ? (await repository.GetAsync(m => m.ReplyTo == message.ID)).ToList() : [];

        if (replies.HasItems())
        {
            foreach (var reply in replies)
            {
                await this.RestoreRecursivelyAsync(forumId, topicId, reply, true);
            }
        }

        await this.RestoreInternalAsync(forumId,
            topicId,
            message);

        // deleted posts are removed from the search index, the restored post is added again
        var restored = await repository.GetByIdAsync(message.ID);

        if (restored != null)
        {
            await this.UpdateSearchIndexAsync(restored, forumId, restored.Flags);
        }
    }

    /// <inheritdoc />
    public async Task UpdateUserPostCountAsync(int userId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

        expression.Join<Topic>((m, t) => t.ID == m.TopicID);
        expression.Join<Topic, Forum>((t, f) => f.ID == t.ForumID);

        expression.Where<Message, Topic, Forum>(
            (m, t, f) => m.UserID == userId && (m.Flags & 8) != 8 && (m.Flags & 16) == 16
                         && (f.Flags & 4) != 4);

        var postCount = repository.DbAccess.Execute(db => db.Connection.Count(expression)).ToType<int>();

        await BoardContext.Current.GetRepository<User>().UpdateOnlyAsync(
            () => new User { NumPosts = postCount },
            u => u.ID == userId);
    }

    /// <inheritdoc />
    public async Task UpdateSearchIndexOfTopicAsync(int topicId)
    {
        var topic = await BoardContext.Current.GetRepository<Topic>().GetByIdAsync(topicId);

        if (topic is null)
        {
            return;
        }

        // deleted posts are removed from the index
        var messages = await repository.GetAsync(m => m.TopicID == topicId && (m.Flags & 8) != 8);

        foreach (var message in messages)
        {
            await this.UpdateSearchIndexAsync(message, topic.ForumID, message.Flags);
        }
    }

    /// <summary>
    /// Adds or updates the message in the search index.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="forumId">The forum identifier.</param>
    /// <param name="flags">The current flags of the message.</param>
    private async Task UpdateSearchIndexAsync(Message message, int forumId, int flags)
    {
        var topic = await BoardContext.Current.GetRepository<Topic>().GetByIdAsync(message.TopicID);
        var forum = await BoardContext.Current.GetRepository<Forum>().GetByIdAsync(forumId);
        var user = await BoardContext.Current.GetRepository<User>().GetByIdAsync(message.UserID);

        if (topic is null || forum is null || user is null)
        {
            return;
        }

        try
        {
            BoardContext.Current.Get<ISearch>().UpdateSearchIndexItem(
                new SearchMessage
                {
                    MessageId = message.ID,
                    Message = message.MessageText,
                    Flags = flags,
                    Posted = message.Posted.ToString(CultureInfo.InvariantCulture),
                    UserName = user.Name,
                    UserDisplayName = user.DisplayName,
                    UserStyle = user.UserStyle,
                    UserId = message.UserID,
                    TopicId = message.TopicID,
                    Topic = topic.TopicName,
                    ForumId = forum.ID,
                    ForumName = forum.Name,
                    Description = topic.Description,
                    TopicTags = BoardContext.Current.GetRepository<TopicTag>().ListAsDelimitedString(message.TopicID)
                },
                true);
        }
        catch (Exception ex)
        {
            BoardContext.Current.Get<ILogger<IRepository<Message>>>().Error(ex, ex.Message);
        }
    }

    /// <summary>
    /// moves answers of moved post
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="moveToTopicId">
    /// The move to topic.
    /// </param>
    private async Task MoveRecursivelyAsync(Message message, int moveToTopicId)
    {
        var replies = await repository.GetAsync(m => m.ReplyTo == message.ID);

        foreach (var reply in replies)
        {
            await this.MoveRecursivelyAsync(reply, moveToTopicId);
        }

        await this.MoveAsync(message, moveToTopicId);
    }

    /// <summary>
    /// Execute the actual message delete.
    /// </summary>
    /// <param name="forum">
    /// The forum Id.
    /// </param>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="isModeratorChanged">
    /// The is Moderator Changed.
    /// </param>
    /// <param name="deleteReason">
    /// The delete Reason.
    /// </param>
    /// <param name="eraseMessage">
    /// Delete Message from Db, only set IsDeleted flag
    /// </param>
    /// <param name="isTopicDeleteAction">
    /// Indicator if we delete the entire topic
    /// </param>
    private async Task DeleteInternalAsync(Forum forum, int topicId, Message message, bool isModeratorChanged, string deleteReason, bool eraseMessage, bool isTopicDeleteAction)
    {
        // -- Update LastMessageID in Topic
        await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
            () => new Topic
            {
                LastPosted = null,
                LastMessageID = null,
                LastUserID = null,
                LastUserName = null,
                LastUserDisplayName = null,
                LastMessageFlags = null
            },
            x => x.LastMessageID == message.ID);

        // -- Update LastMessageID in Forum
        await BoardContext.Current.GetRepository<Forum>().UpdateOnlyAsync(
            () => new Forum
            {
                LastPosted = null,
                LastMessageID = null,
                LastUserID = null,
                LastUserName = null,
                LastUserDisplayName = null
            },
            x => x.LastMessageID == message.ID);

        // -- should it be physically deleter or not?
        if (eraseMessage)
        {
            await BoardContext.Current.GetRepository<Attachment>().DeleteWithFilesAsync(x => x.MessageID == message.ID);
            await BoardContext.Current.GetRepository<Activity>().DeleteAsync(x => x.MessageID == message.ID);
            await BoardContext.Current.GetRepository<MessageReportedAudit>().DeleteAsync(x => x.MessageID == message.ID);
            await BoardContext.Current.GetRepository<MessageReported>().DeleteAsync(x => x.ID == message.ID);
            await BoardContext.Current.GetRepository<Thanks>().DeleteAsync(x => x.MessageID == message.ID);
            await BoardContext.Current.GetRepository<MessageHistory>().DeleteAsync(x => x.MessageID == message.ID);

            // -- update message positions inside the topic
            if (!isTopicDeleteAction)
            {
                try
                {
                    await repository.UpdateAddAsync(
                        () => new Message { Position = -1 },
                        x => x.TopicID == topicId && x.Posted > message.Posted && x.ID != message.ID);
                }
                catch (Exception ex)
                {
                    // the post is erased anyway
                    BoardContext.Current.Get<ILogger<IRepository<Message>>>().Log(
                        $"The positions of the posts of the topic {topicId} could not be updated",
                        EventLogTypes.Warning,
                        exception: ex);
                }
            }

            // -- update ReplyTo: the replies of the erased message become replies of the first message
            var replyMessage = await repository.GetSingleAsync(
                x => x.TopicID == topicId && x.Position == 0 && x.ID != message.ID);

            if (replyMessage != null)
            {
                await repository.UpdateOnlyAsync(
                    () => new Message { ReplyTo = replyMessage.ID },
                    x => x.TopicID == topicId && x.ReplyTo == message.ID);

                // -- fix Reply To if equal with MessageID
                await repository.UpdateOnlyAsync(
                    () => new Message { ReplyTo = null },
                    x => x.TopicID == topicId && x.ID == replyMessage.ID);
            }

            // -- the topic has no answer anymore (the link to the answer showed an error)
            await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
                () => new Topic { AnswerMessageId = null },
                x => x.ID == topicId && x.AnswerMessageId == message.ID);

            // -- finally delete the message we want to delete
            await repository.DeleteByIdAsync(message.ID);

            // (the topic is already being deleted when its posts are erased with it)
            if (!isTopicDeleteAction
                && await repository.CountAsync(x => x.TopicID == topicId && (x.Flags & 8) != 8) == 0)
            {
                await BoardContext.Current.GetRepository<Topic>().DeleteAsync(
                    forum.ID,
                    topicId,
                    true);
            }
        }
        else
        {
            var flags = message.MessageFlags;

            flags.IsDeleted = true;

            // -- "Delete" it only by setting deleted flag message
            await repository.UpdateOnlyAsync(
                () => new Message
                {
                    IsModeratorChanged = isModeratorChanged, DeleteReason = deleteReason, Flags = flags.BitValue
                },
                x => x.TopicID == topicId && x.ID == message.ID);
        }

        // -- update user post count
        if (!forum.ForumFlags.IsTest)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

            expression.Join<Topic>((m, t) => t.ID == m.TopicID);
            expression.Join<Topic, Forum>((t, f) => f.ID == t.ForumID);

            expression.Where<Message, Topic, Forum>(
                (m, t, f) => m.UserID == message.UserID && (m.Flags & 8) != 8 && (m.Flags & 16) == 16
                             && (f.Flags & 4) != 4);

            var postCount = repository.DbAccess.Execute(db => db.Connection.Count(expression)).ToType<int>();

            await BoardContext.Current.GetRepository<User>().UpdateOnlyAsync(
                () => new User { NumPosts = postCount },
                u => u.ID == message.UserID);
        }

        try
        {
            // -- update topic Post Count
            if (!isTopicDeleteAction)
            {
                await this.UpdateTopicPostCountAsync(topicId);
            }
        }
        catch (Exception ex)
        {
            // the post is deleted or restored anyway
            BoardContext.Current.Get<ILogger<IRepository<Message>>>().Log(
                $"The number of posts of the topic {topicId} could not be updated",
                EventLogTypes.Warning,
                exception: ex);
        }
    }

    /// <summary>
    /// Execute the actual message delete.
    /// </summary>
    /// <param name="forumId">
    /// The forum Id.
    /// </param>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    /// <param name="message">
    /// The message.
    /// </param>
    private async Task RestoreInternalAsync(int forumId, int topicId, Message message)
    {
        var flags = message.MessageFlags;

        flags.IsDeleted = false;

        // -- "Delete" it only by setting deleted flag message
        await repository.UpdateOnlyAsync(
            () => new Message
            {
                IsModeratorChanged = false, DeleteReason = null, Flags = flags.BitValue
            },
            x => x.TopicID == topicId && x.ID == message.ID);

        // -- update user post count
        if (!await BoardContext.Current.GetRepository<Forum>()
                .ExistsAsync(f => f.ID == forumId && (f.Flags & 4) == 4))
        {
            // the same count as after a delete (the posts of test forums are not counted)
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

            expression.Join<Topic>((m, t) => t.ID == m.TopicID);
            expression.Join<Topic, Forum>((t, f) => f.ID == t.ForumID);

            expression.Where<Message, Topic, Forum>(
                (m, t, f) => m.UserID == message.UserID && (m.Flags & 8) != 8 && (m.Flags & 16) == 16
                             && (f.Flags & 4) != 4);

            var postCount = repository.DbAccess.Execute(db => db.Connection.Count(expression)).ToType<int>();

            await BoardContext.Current.GetRepository<User>().UpdateOnlyAsync(
                () => new User { NumPosts = postCount },
                u => u.ID == message.UserID);
        }

        try
        {
            // -- update topic Post Count
            await this.UpdateTopicPostCountAsync(topicId);
        }
        catch (Exception ex)
        {
            // the post is deleted or restored anyway
            BoardContext.Current.Get<ILogger<IRepository<Message>>>().Log(
                $"The number of posts of the topic {topicId} could not be updated",
                EventLogTypes.Warning,
                exception: ex);
        }
    }

    /// <summary>
    /// Execute the actual message move.
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="moveToTopicId">
    /// The move To Topic Id.
    /// </param>
    private async Task MoveAsync(Message message, int moveToTopicId)
    {
        // the old topic is erased with its last visible post, also the deleted posts that are not moved yet
        if (!await repository.ExistsAsync(x => x.ID == message.ID))
        {
            return;
        }

        var moveToMessage = await repository.GetSingleAsync(x => x.Position == 0 && x.TopicID == moveToTopicId);

        var replyToId = moveToMessage?.ID;

        int position;

        try
        {
            position = await repository.DbAccess.ExecuteAsync(
                db => db.ScalarAsync<Message, int>(
                    x => Sql.Max(x.Position) + 1,
                    x => x.TopicID == moveToTopicId && x.Posted < message.Posted));
        }
        catch (Exception)
        {
            position = 0;
        }

        await repository.UpdateAddAsync(
            () => new Message { Position = 1 },
            x => x.TopicID == moveToTopicId && x.Posted > message.Posted);

        await repository.UpdateAddAsync(
            () => new Message { Position = -1 },
            x => x.TopicID == message.TopicID && x.Posted > message.Posted);

        // -- Update LastMessageID in Topic & Forum
        await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
            () => new Topic
            {
                LastPosted = null,
                LastMessageID = null,
                LastUserID = null,
                LastUserName = null,
                LastUserDisplayName = null,
                LastMessageFlags = null
            },
            x => x.LastMessageID == message.ID);

        await BoardContext.Current.GetRepository<Forum>().UpdateOnlyAsync(
            () => new Forum
            {
                LastPosted = null,
                LastMessageID = null,
                LastUserID = null,
                LastUserName = null,
                LastUserDisplayName = null
            },
            x => x.LastMessageID == message.ID);

        if (position == 0)
        {
            await repository.UpdateOnlyAsync(
                () => new Message { ReplyTo = message.ID },
                x => x.TopicID == moveToTopicId && x.ReplyTo == null);

            replyToId = null;
        }

        await repository.UpdateOnlyAsync(
            () => new Message { TopicID = moveToTopicId, ReplyTo = replyToId, Position = position },
            x => x.ID == message.ID);

        // -- Delete topic if there are no more messages
        if (await repository.CountAsync(x => x.TopicID == message.TopicID && (x.Flags & 8) != 8) == 0)
        {
            var topic = await BoardContext.Current.GetRepository<Topic>().GetByIdAsync(message.TopicID);
            var forumId = topic.ForumID;

            await BoardContext.Current.GetRepository<Topic>().DeleteAsync(forumId, message.TopicID, true);
        }

        // -- update topic Post Count
        await this.UpdateTopicPostCountAsync(message.TopicID);
        await this.UpdateTopicPostCountAsync(moveToTopicId);
    }

    /// <summary>
    /// Updates the post count of the topic: the posts that are not deleted (like after approving a post).
    /// Counting up and down got wrong numbers when a deleted post was deleted again, erased later,
    /// moved or restored with its replies (a topic with 0 posts is not listed anymore).
    /// </summary>
    /// <param name="topicId">The topic identifier.</param>
    private async Task UpdateTopicPostCountAsync(int topicId)
    {
        var numPosts = (await repository.CountAsync(m => m.TopicID == topicId && (m.Flags & 8) != 8)).ToType<int>();

        await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
            () => new Topic { NumPosts = numPosts },
            x => x.ID == topicId);
    }

    /// <inheritdoc />
    public Task<DateTime?> GetPostedTimeAsync(int topicId, DateTime? before)
    {
        return before is { } time
                   ? repository.DbAccess.ExecuteAsync(
                       db => db.ScalarAsync<Message, DateTime?>(x => Sql.Max(x.Posted), x => x.TopicID == topicId && x.Posted < time))
                   : repository.DbAccess.ExecuteAsync(
                       db => db.ScalarAsync<Message, DateTime?>(x => Sql.Min(x.Posted), x => x.TopicID == topicId));
    }

    /// <inheritdoc />
    public async Task<List<(DateTime Posted, int ForumId, bool IsFirst)>> GetPostActivityAsync(int boardId, DateTime since)
    {
        var posts = await repository.DbAccess.ExecuteAsync(
                        db =>
                        {
                            var expression = db.From<Message>()
                                .Join<Topic>((m, t) => t.ID == m.TopicID)
                                .Join<Topic, Forum>((t, f) => f.ID == t.ForumID)
                                .Join<Forum, Category>((f, c) => c.ID == f.CategoryID)
                                .Where<Message, Category>(
                                    (m, c) => c.BoardID == boardId && m.Posted >= since && (m.Flags & 16) == 16 &&
                                              (m.Flags & 8) != 8);

                            return db.SelectMultiAsync<Message, Topic>(expression);
                        });

        return [.. posts.Select(p => (p.Item1.Posted, p.Item2.ForumID, p.Item1.Position == 0))];
    }
}
