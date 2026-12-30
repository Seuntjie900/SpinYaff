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
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using Microsoft.EntityFrameworkCore;

using SpinYaff.Core.Model;
using SpinYaff.Types.Constants;
using SpinYaff.Data.EF.Infrastructure;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Model;

/// <summary>
/// The EF implementation of <see cref="IMessageStore"/> (50-08).
/// </summary>
/// <param name="repository">The repository.</param>
/// <param name="factory">The context factory.</param>
internal class EfMessageStore(IRepository<Message> repository, IYafDbContextFactory factory) : IMessageStore
{
    /// <inheritdoc />
    public bool RepliedTopic(int topicId, int userId)
    {
        return repository.Count(m => m.TopicID == topicId && m.UserID == userId) > 0;
    }

    /// <inheritdoc />
    public Message GetMessage(int messageId)
    {
        // OrmLite's LoadSingleById: with the references
        return repository.GetById(messageId, true);
    }

    /// <inheritdoc />
    public Tuple<Topic, Message, User, Forum> GetMessageAsTuple(int messageId)
    {
        using var context = factory.CreateDbContext();

        var row = (from t in context.Set<Topic>()
                   join m in context.Set<Message>() on t.ID equals m.TopicID
                   join u in context.Set<User>() on m.UserID equals u.ID
                   join f in context.Set<Forum>() on t.ForumID equals f.ID
                   where m.ID == messageId
                   select new { t, m, u, f }).FirstOrDefault();

        return row == null ? null : Tuple.Create(row.t, row.m, row.u, row.f);
    }

    /// <inheritdoc />
    public Tuple<Topic, Message, User, Forum> GetMessageWithAccess(int messageId, int userId)
    {
        using var context = factory.CreateDbContext();

        var row = (from t in context.Set<Topic>()
                   join m in context.Set<Message>() on t.ID equals m.TopicID
                   join u in context.Set<User>() on m.UserID equals u.ID
                   join f in context.Set<Forum>() on t.ForumID equals f.ID
                   join x in context.Set<ActiveAccess>() on t.ForumID equals x.ForumID
                   where m.ID == messageId && x.UserID == userId && x.ReadAccess
                   select new { t, m, u, f }).FirstOrDefault();

        return row == null ? null : Tuple.Create(row.t, row.m, row.u, row.f);
    }

    /// <inheritdoc />
    public List<Tuple<Forum, Topic, Message>> GetDeletedMessages(int boardId)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. (from forum in context.Set<Forum>()
                join category in context.Set<Category>() on forum.CategoryID equals category.ID
                join t in context.Set<Topic>() on forum.ID equals t.ForumID
                join m in context.Set<Message>() on t.ID equals m.TopicID
                where category.BoardID == boardId && (m.Flags & 8) == 8 && (category.Flags & 1) == 1
                select new { forum, t, m }).AsEnumerable().Select(r => Tuple.Create(r.forum, r.t, r.m))
        ];
    }

    /// <inheritdoc />
    public List<PagedMessage> GetDeletedMessagesPaged(int boardId, int pageIndex, int pageSize)
    {
        using var context = factory.CreateDbContext();

        var query = from g in context.Set<Forum>()
                    join category in context.Set<Category>() on g.CategoryID equals category.ID
                    join d in context.Set<Topic>() on g.ID equals d.ForumID
                    join m in context.Set<Message>() on d.ID equals m.TopicID
                    join u in context.Set<User>() on m.UserID equals u.ID
                    where category.BoardID == boardId && (m.Flags & 8) == 8 && (category.Flags & 1) == 1
                    select new { g, d, m, u };

        // -- count total
        var total = query;

        // unordered, as the OrmLite version
        return
        [
            .. query.OrmLitePage(pageIndex, pageSize).Select(
                q => new PagedMessage
                {
                    UserID = q.m.UserID,
                    UserName = q.u.Name,
                    DisplayName = q.u.DisplayName,
                    Suspended = q.u.Suspended,
                    TopicID = q.d.ID,
                    Topic = q.d.TopicName,
                    Priority = q.d.Priority,
                    Description = q.d.Description,
                    Status = q.d.Status,
                    Styles = q.d.Styles,
                    PollID = q.d.PollID,
                    TopicOwnerID = q.d.UserID,
                    AnswerMessageId = q.d.AnswerMessageId,
                    TopicFlags = q.d.Flags,
                    ForumFlags = q.g.Flags,
                    ForumName = q.g.Name,
                    MessageID = q.m.ID,
                    Posted = q.m.Posted,
                    Message = q.m.MessageText,
                    IP = q.m.IP,
                    Flags = q.m.Flags,
                    EditReason = q.m.EditReason,
                    IsModeratorChanged = q.m.IsModeratorChanged ?? false,
                    EditedBy = q.m.EditedBy,
                    IsDeleted = (q.m.Flags & 8) == 8,
                    Position = q.m.Position,
                    DeleteReason = q.m.DeleteReason,
                    ExternalMessageId = q.m.ExternalMessageId,
                    Views = q.d.Views,
                    ForumID = q.d.ForumID,
                    Edited = q.m.Edited ?? q.m.Posted,
                    TotalRows = total.Count()
                })
        ];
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

        using var context = factory.CreateDbContext();

        var messages = context.Set<Message>().Where(
            m => m.TopicID == topicId && (m.Flags & 16) == 16 && m.Posted >= sincePostedDate &&
                 m.Posted <= toPostedDate);

        if (!showDeleted)
        {
            messages = messages.Where(m => (m.Flags & 8) != 8);
        }

        // Get Total Rows
        var totalRows = messages.Count();

        // the (0-based) page that is queried
        var queryPageIndex = pageIndex;

        if (messagePosition > 0)
        {
            // Change index to the page containing the message
            queryPageIndex = messagePosition / pageSize;

            // the returned PageIndex is used as the (1-based) page number in the url, 0 is the first page
            pageIndex = queryPageIndex > 0 ? queryPageIndex + 1 : 0;
        }

        var pageIndexCheck = queryPageIndex + 1;
        var totalPages = IPagerExtensions.PageCount(totalRows, pageSize);

        if (totalPages == 0)
        {
            totalPages = 1;
        }

        // Fix if position is wrong: the last page
        var page = pageIndexCheck > totalPages ? totalPages - 1 : queryPageIndex;

        // posts of the same second (MySQL saves whole seconds) in the order they were posted
        var rows = (from m in messages
                    join b in context.Set<User>() on m.UserID equals b.ID
                    join d in context.Set<Topic>() on m.TopicID equals d.ID
                    join g in context.Set<Forum>() on d.ForumID equals g.ID
                    join h in context.Set<Category>() on g.CategoryID equals h.ID
                    join c in context.Set<Rank>() on b.RankID equals c.ID
                    orderby m.Posted, m.ID
                    select new
                    {
                        Row = new PagedMessage
                        {
                            TopicID = d.ID,
                            Topic = d.TopicName,
                            Priority = d.Priority,
                            Description = d.Description,
                            Status = d.Status,
                            Styles = d.Styles,
                            PollID = d.PollID,
                            TopicOwnerID = d.UserID,
                            AnswerMessageId = d.AnswerMessageId,
                            TopicFlags = d.Flags,
                            ForumFlags = g.Flags,
                            ForumName = g.Name,
                            MessageID = m.ID,
                            Posted = m.Posted,
                            Message = m.MessageText,
                            UserID = b.ID,
                            IP = m.IP,
                            Flags = m.Flags,
                            EditReason = m.EditReason,
                            IsModeratorChanged = m.IsModeratorChanged ?? false,
                            EditedBy = m.EditedBy,
                            IsDeleted = (m.Flags & 8) == 8,
                            Position = m.Position,
                            DeleteReason = m.DeleteReason,
                            ExternalMessageId = m.ExternalMessageId,
                            UserName = m.UserName ?? b.Name,
                            DisplayName = m.UserDisplayName ?? b.DisplayName,
                            BlockFlags = b.BlockFlags,
                            Suspended = b.Suspended,
                            Joined = b.Joined,
                            Avatar = b.Avatar,
                            Signature = b.Signature,
                            Posts = b.NumPosts,
                            Points = b.Points,
                            IsGuest = (b.Flags & 4) == 4,
                            Views = d.Views,
                            ForumID = d.ForumID,
                            RankName = c.Name,
                            RankStyle = c.Style,
                            Style = b.UserStyle,
                            Edited = m.Edited ?? m.Posted,
                            HasAvatarImage = b.AvatarImage != null,
                            IsThankedByUser =
                                context.Set<Thanks>().Any(ta => ta.ThanksFromUserID == userId && ta.MessageID == m.ID),
                            ThanksNumber = context.Set<Thanks>().Count(ta => ta.MessageID == m.ID),
                            PageIndex = pageIndex,
                            TotalRows = totalRows
                        },
                        ReputationVoteDate = context.Set<ReputationVote>()
                            .Where(x => x.ReputationToUserID == b.ID && x.ReputationFromUserID == userId)
                            .Select(x => (DateTime?)x.VoteDate).FirstOrDefault()
                    }).OrmLitePage(page, pageSize).ToList();

        // no vote is the default date (OrmLite reads the null as the default of the type)
        return rows.ConvertAll(
            r =>
            {
                r.Row.ReputationVoteDate = r.ReputationVoteDate ?? default;
                return r.Row;
            });
    }

    /// <inheritdoc />
    public List<Tuple<Message, User>> LastPosts(int topicId)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. (from m in context.Set<Message>()
                join u in context.Set<User>() on m.UserID equals u.ID
                where m.TopicID == topicId && (m.Flags & 24) == 16
                orderby m.Posted descending
                select new { m, u }).Take(10).AsEnumerable().Select(r => Tuple.Create(r.m, r.u))
        ];
    }

    /// <inheritdoc />
    public IOrderedEnumerable<Message> GetAllUserMessages(int userId)
    {
        using var context = factory.CreateDbContext();

        // OrmLite's LoadSelect: with the references
        return context.Set<Message>().Include(m => m.Topic).Include(m => m.User).Where(m => m.UserID == userId).ToList()
            .OrderByDescending(m => m.Posted);
    }

    /// <inheritdoc />
    public List<Tuple<Message, Topic, User>> GetAllUserMessagesWithAccess(int boardId, int userId, int pageUserId, int count)
    {
        using var context = factory.CreateDbContext();

        return
        [
            .. (from a in context.Set<Message>()
                join b in context.Set<User>() on a.UserID equals b.ID
                join c in context.Set<Topic>() on a.TopicID equals c.ID
                join d in context.Set<Forum>() on c.ForumID equals d.ID
                join e in context.Set<Category>() on d.CategoryID equals e.ID
                join x in context.Set<ActiveAccess>() on d.ID equals x.ForumID
                where a.UserID == userId && x.UserID == pageUserId && x.ReadAccess && e.BoardID == boardId &&
                      (e.Flags & 1) == 1 && (c.Flags & 8) != 8 && (a.Flags & 8) != 8 && (a.Flags & 16) == 16
                orderby a.Posted descending
                select new { a, c, b }).Take(count).AsEnumerable().Select(r => Tuple.Create(r.a, r.c, r.b))
        ];
    }

    /// <inheritdoc />
    public IEnumerable<SearchMessage> GetAllSearchMessagesByForum(int forumId, List<Tag> topicTags, DateTime? changedSince = null)
    {
        using var context = factory.CreateDbContext();

        var query = from forum in context.Set<Forum>()
                    join topic in context.Set<Topic>() on forum.ID equals topic.ForumID
                    join message in context.Set<Message>() on topic.ID equals message.TopicID
                    join user in context.Set<User>() on message.UserID equals user.ID
                    where forum.ID == forumId && (topic.Flags & 8) != 8 && (message.Flags & 8) != 8 &&
                          (message.Flags & 16) == 16 && topic.TopicMovedID == null
                    select new { forum, topic, message, user };

        if (changedSince.HasValue)
        {
            var since = changedSince.Value;

            query = query.Where(q => q.message.Posted > since || q.message.Edited > since);
        }

        return query.OrderByDescending(q => q.message.Posted).AsEnumerable()
            .Select(q => new SearchMessage(Tuple.Create(q.forum, q.topic, q.message, q.user), topicTags)).ToList();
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
        using var context = factory.CreateDbContext();

        // OrmLite's LoadSelect: with the references
        return
        [
            .. context.Set<Message>().Include(m => m.Topic).Include(m => m.User)
                .Where(m => (m.Flags & 16) == 16 && m.ReplyTo == messageId)
        ];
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

        // the first (or last) post of the criteria, the default when there is none (as OrmLite's Single of a tuple)
        (int MessagePosition, int MessageID) First(Expression<Func<Message, bool>> criteria, bool last)
        {
            using var context = factory.CreateDbContext();

            var messages = context.Set<Message>().Where(criteria);

            if (!showDeleted)
            {
                messages = messages.Where(m => (m.Flags & 8) != 8);
            }

            messages = last ? messages.OrderByDescending(m => m.Posted) : messages.OrderBy(m => m.Posted);

            var found = messages.Select(m => new { m.Position, m.ID }).FirstOrDefault();

            return found == null ? default : (found.Position, found.ID);
        }

        (int MessagePosition, int MessageID) message;

        if (messageId.HasValue)
        {
            message = First(m => m.ID == messageId && m.TopicID == topicId && (m.Flags & 16) == 16, false);

            if (message.MessageID > 0)
            {
                return VisiblePosition(message);
            }
        }

        // -- if value > yaf db min value (1-1-1903) we are looking for first unread
        if (lastRead > minDateTime)
        {
            // -- a message with the id was not found, or we are looking for first unread or last post
            message = First(m => m.TopicID == topicId && (m.Flags & 16) == 16 && m.Posted > lastRead, false);

            if (message.MessageID > 0)
            {
                return VisiblePosition(message);
            }
        }

        // -- if first unread was not found, or we're looking for last posted
        message = First(m => m.TopicID == topicId && (m.Flags & 16) == 16, lastRead > minDateTime);

        return VisiblePosition(message);
    }

    /// <inheritdoc />
    public async Task ReportResolveAsync(int messageId, int userId)
    {
        await BoardContext.Current.GetRepository<MessageReported>().UpdateOnlyAsync(
            () => new MessageReported { Resolved = true, ResolvedBy = userId, ResolvedDate = DateTime.UtcNow },
            m => m.ID == messageId);

        var flags = new MessageFlags(
            await this.FlagsAsync(messageId))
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

        int? maxPosition;

        await using (var context = factory.CreateDbContext())
        {
            maxPosition = await context.Set<Message>().Where(m => m.TopicID == topic.ID).MaxAsync(m => (int?)m.Position);
        }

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

        // Add points to Users total reputation points (the user who posts: also a scheduled topic, the task has no
        // page user; upstream YAF.NET 5f1fe5b0c6)
        if (!user.UserFlags.IsGuest)
        {
            await BoardContext.Current.GetRepository<User>().UpdateAddAsync(
                () => new User { Points = 3 },
                u => u.ID == user.ID);
        }

        var replaceName = user.UserFlags.IsGuest ? guestUserName : user.DisplayName;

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
    public async Task<List<Tuple<Topic, Message, User>>> UnapprovedAsync(int forumId)
    {
        await using var context = factory.CreateDbContext();

        return
        [
            .. (await (from topic in context.Set<Topic>()
                       join message in context.Set<Message>() on topic.ID equals message.TopicID
                       join user in context.Set<User>() on message.UserID equals user.ID
                       where topic.ForumID == forumId && (message.Flags & 16) != 16 && (topic.Flags & 8) != 8 &&
                             (message.Flags & 8) != 8
                       select new { topic, message, user }).ToListAsync()).Select(r => Tuple.Create(r.topic, r.message, r.user))
        ];
    }

    /// <inheritdoc />
    public async Task UpdateAsync(short? priority, string message, string description, string status, string styles, string subject, string reasonOfEdit, bool isModeratorChanged, bool overrideApproval, Topic topic, Message originalMessage, Forum forum, User originalMessageUser, int editedBy, bool isPossibleSpam = false)
    {
        // MessageFlags returns a new instance on every get, so keep a local copy to modify
        var flags = originalMessage.MessageFlags;

        // the edit hides a visible post: the topic and the forum don't show it as their last post anymore
        var hidesPost = isPossibleSpam && flags.IsApproved && !flags.IsDeleted;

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
        DateTime? lastEdited;

        await using (var context = factory.CreateDbContext())
        {
            lastEdited = await context.Set<MessageHistory>().Where(m => m.MessageID == originalMessage.ID)
                             .MaxAsync(m => (DateTime?)m.Edited);
        }

        // -- the replaced version goes into the history with the time it was written (the post or the last edit), the
        // -- user who wrote it and the reason of that edit: a version is valid from its time until the time of the next
        // -- version (the current text from Message.Edited on; upstream YAF.NET f0aac3b15c)
        var versionTime = originalMessage.Edited is { } lastEdit && lastEdit > originalMessage.Posted
                              ? lastEdit
                              : originalMessage.Posted;

        var isOriginal = versionTime == originalMessage.Posted;

        // -- MySQL saves whole seconds: a version in the same second as the newest version gets the next second
        if (lastEdited.HasValue && versionTime < lastEdited.Value.AddSeconds(1))
        {
            versionTime = lastEdited.Value.AddSeconds(1);
        }

        await BoardContext.Current.GetRepository<MessageHistory>().InsertAsync(
            new MessageHistory
            {
                MessageID = originalMessage.ID,
                Message = originalMessage.MessageText,
                IP = originalMessage.IP,
                Edited = versionTime,
                EditedBy = isOriginal ? originalMessage.UserID : originalMessage.EditedBy ?? originalMessage.UserID,
                EditReason = isOriginal ? null : originalMessage.EditReason,
                IsModeratorChanged = originalMessage.IsModeratorChanged ?? false,
                Flags = originalMessage.Flags
            });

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

        if (hidesPost)
        {
            await this.HidePostOfLastPostsAsync(originalMessage, forum.ID);
        }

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
        using var context = factory.CreateDbContext();

        var messages = context.Set<Message>().Where(a => a.UserID == userId);

        if (ip is not null)
        {
            messages = messages.Where(a => a.IP == ip);
        }

        return messages.OrderByDescending(x => x.Posted).Select(x => (DateTime?)x.Posted).FirstOrDefault();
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
        var postCount = await this.CountUserPostsAsync(userId);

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
            await BoardContext.Current.GetRepository<Bookmark>().DeleteAsync(x => x.MessageID == message.ID);

            // the warning stays (its points count), without the post
            await BoardContext.Current.GetRepository<UserWarning>().UpdateOnlyAsync(
                () => new UserWarning { MessageID = null },
                x => x.MessageID == message.ID);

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
            var postCount = await this.CountUserPostsAsync(message.UserID);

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
            var postCount = await this.CountUserPostsAsync(message.UserID);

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
            await using var context = factory.CreateDbContext();

            var maxPosition = await context.Set<Message>()
                                  .Where(x => x.TopicID == moveToTopicId && x.Posted < message.Posted)
                                  .MaxAsync(x => (int?)x.Position);

            // no post before it: OrmLite reads the null as 0
            position = maxPosition.HasValue ? maxPosition.Value + 1 : 0;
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
    /// A visible post was hidden (an edit found as spam waits for the approval of a moderator): the topic and the
    /// forum get their last visible post again. A topic without a visible post is not listed anymore, like a new topic
    /// that waits for the approval (guests and members opened the topic and found no posts).
    /// </summary>
    /// <param name="message">The hidden post.</param>
    /// <param name="forumId">The forum of the post.</param>
    private async Task HidePostOfLastPostsAsync(Message message, int forumId)
    {
        var topics = BoardContext.Current.GetRepository<Topic>();

        if (await repository.CountAsync(m => m.TopicID == message.TopicID && (m.Flags & 24) == 16) == 0)
        {
            await topics.UpdateOnlyAsync(
                () => new Topic
                {
                    LastPosted = null,
                    LastMessageID = null,
                    LastUserID = null,
                    LastUserName = null,
                    LastUserDisplayName = null,
                    LastMessageFlags = null,
                    NumPosts = 0
                },
                t => t.ID == message.TopicID);
        }
        else
        {
            await topics.UpdateLastPostAsync(message.TopicID);
        }

        BoardContext.Current.GetRepository<Forum>().UpdateLastPost(forumId);

        BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(forumId));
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

    /// <summary>
    /// The flags of the message, 0 when there is none (OrmLite's scalar).
    /// </summary>
    /// <param name="messageId">The message id.</param>
    /// <returns>The flags.</returns>
    private async Task<int> FlagsAsync(int messageId)
    {
        await using var context = factory.CreateDbContext();

        return await context.Set<Message>().Where(m => m.ID == messageId).Select(m => m.Flags).FirstOrDefaultAsync();
    }

    /// <summary>
    /// The posts of the user that count: approved, not deleted and not in a test forum.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns>The number of posts.</returns>
    private async Task<int> CountUserPostsAsync(int userId)
    {
        await using var context = factory.CreateDbContext();

        return await (from m in context.Set<Message>()
                      join t in context.Set<Topic>() on m.TopicID equals t.ID
                      join f in context.Set<Forum>() on t.ForumID equals f.ID
                      where m.UserID == userId && (m.Flags & 8) != 8 && (m.Flags & 16) == 16 && (f.Flags & 4) != 4
                      select m.ID).CountAsync();
    }

    /// <inheritdoc />
    public async Task<DateTime?> GetPostedTimeAsync(int topicId, DateTime? before)
    {
        await using var context = factory.CreateDbContext();

        var posts = context.Set<Message>().Where(m => m.TopicID == topicId);

        return before is { } time
                   ? await posts.Where(m => m.Posted < time).MaxAsync(m => (DateTime?)m.Posted)
                   : await posts.MinAsync(m => (DateTime?)m.Posted);
    }

    /// <inheritdoc />
    public async Task<List<(DateTime Posted, int ForumId, bool IsFirst)>> GetPostActivityAsync(int boardId, DateTime since)
    {
        await using var context = factory.CreateDbContext();

        var posts = await (from message in context.Set<Message>()
                           join topic in context.Set<Topic>() on message.TopicID equals topic.ID
                           join forum in context.Set<Forum>() on topic.ForumID equals forum.ID
                           join category in context.Set<Category>() on forum.CategoryID equals category.ID
                           where category.BoardID == boardId && message.Posted >= since && (message.Flags & 16) == 16 &&
                                 (message.Flags & 8) != 8
                           select new { message.Posted, topic.ForumID, message.Position }).ToListAsync();

        return [.. posts.Select(p => (p.Posted, p.ForumID, p.Position == 0))];
    }
}
