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

namespace SpinYaff.Core.Tasks;

using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Model;
using SpinYaff.Types.Models;

/// <summary>
/// The Update Search Index task.
/// </summary>
internal class UpdateSearchIndexTask : LongBackgroundTask
{
    /// <summary>
    /// The boards whose missing index was created again since the start of the application.
    /// </summary>
    private readonly static ConcurrentDictionary<int, bool> RestoredBoards = new();

    /// <summary>
    /// How long the task waits after an update that failed (e.g. the folder is not writable), before it is done again.
    /// </summary>
    private readonly static TimeSpan RetryDelay = TimeSpan.FromMinutes(10);

    /// <summary>
    /// The time (UTC) of the next update of a board after one that failed (every start of the task is a new instance).
    /// </summary>
    private readonly static ConcurrentDictionary<int, DateTime> RetryAt = new();

    /// <summary>
    ///   Initializes a new instance of the <see cref = "UpdateSearchIndexTask" /> class.
    /// </summary>
    public UpdateSearchIndexTask()
    {
        // set interval values...
        this.StartDelayMs = 30000;
    }

    /// <summary>
    /// Gets the name of the task.
    /// </summary>
    /// <value>
    /// The name of the task.
    /// </value>
    public override string TaskName => nameof(UpdateSearchIndexTask);

    /// <summary>
    /// Gets the task description.
    /// </summary>
    /// <value>
    /// The task description.
    /// </value>
    public override string TaskDescription => "Updates the search index.";

    /// <summary>
    /// Updates the search index if it is time; nothing is done during the installation. A failure is logged, the update
    /// is done again later.
    /// </summary>
    public async override Task RunOnceAsync()
    {
        // restores the state before the update if it fails
        Action failed = null;

        try
        {
            Thread.BeginCriticalRegion();

            // during the installation (the first page starts the task) the board settings are of no board
            if (BoardContext.Current == null || BoardContext.Current.BoardSettings.BoardId == 0)
            {
                return;
            }

            // the database search keeps its index up to date itself (50-11)
            if (!this.Get<ISearch>().HasOwnIndex)
            {
                return;
            }

            var boardId = BoardContext.Current.BoardSettings.BoardId;

            if (RetryAt.TryGetValue(boardId, out var retryAt) && this.TimeProvider.GetUtcNow().UtcDateTime < retryAt)
            {
                return;
            }

            this.ForceUpdateOfOutdatedIndex();

            var forceUpdate = BoardContext.Current.BoardSettings.ForceUpdateSearchIndex;

            var lastUpdate = BoardContext.Current.BoardSettings.LastSearchIndexUpdated;

            var lastSend = GetLastSend();

            if (!this.IsTimeToUpdateSearchIndex(lastSend))
            {
                return;
            }

            // the start of the update saved it as done
            failed = () =>
            {
                RetryAt[boardId] = this.TimeProvider.GetUtcNow().UtcDateTime.Add(RetryDelay);

                RequestUpdateAgain(lastUpdate, forceUpdate);
            };

            // reload all
            if (forceUpdate)
            {
                lastSend = DateTime.MinValue;
            }

            var forums = this.GetRepository<Forum>().ListAll(BoardContext.Current.PageBoardID);

            var topicTags = this.GetRepository<TopicTag>().ListAll();

            // new and edited posts are indexed when they are saved, so only the posts changed since the last
            // update are indexed again (not every post of the forum), all posts only on the first or a forced update
            DateTime? changedSince = lastSend == DateTime.MinValue ? null : lastSend;

            foreach (var messages in from forum in forums.Select(forum => forum.Item2)
                     where forum.LastPosted.HasValue && forum.LastPosted.Value > lastSend
                     select this.GetRepository<Message>().GetAllSearchMessagesByForum(forum.ID, topicTags, changedSince))
            {
                // the error is logged by the search
                if (!await this.Get<ISearch>().AddSearchIndexAsync(messages))
                {
                    failed();
                    return;
                }
            }

            RetryAt.TryRemove(boardId, out _);

            this.Get<ILogger<UpdateSearchIndexTask>>().Info("search index updated");
        }
        catch (Exception x)
        {
            this.Logger.Error(x, $"Error In {this.TaskName} Task");

            this.RestoreState(failed);
        }
        finally
        {
            Thread.EndCriticalRegion();
        }
    }

    /// <summary>
    /// Restores the state before an update that failed with an error (e.g. of the database, saving the state can fail
    /// as well).
    /// </summary>
    /// <param name="failed">Restores the state, null if the update was not started.</param>
    private void RestoreState(Action failed)
    {
        try
        {
            failed?.Invoke();
        }
        catch (Exception x)
        {
            this.Logger.Error(x, $"Error In {this.TaskName} Task");
        }
    }

    /// <summary>
    /// Saves that the update is still to be done.
    /// </summary>
    /// <param name="lastUpdate">The time of the last update that was done.</param>
    /// <param name="forceUpdate">Whether all posts are to be indexed again.</param>
    private static void RequestUpdateAgain(string lastUpdate, bool forceUpdate)
    {
        var boardSettings = BoardContext.Current.BoardSettings;

        boardSettings.LastSearchIndexUpdated = lastUpdate;
        boardSettings.ForceUpdateSearchIndex = forceUpdate || boardSettings.ForceUpdateSearchIndex;

        BoardContext.Current.Get<BoardSettingsService>().SaveBoardValues(
            boardSettings,
            nameof(BoardSettings.LastSearchIndexUpdated),
            nameof(BoardSettings.ForceUpdateSearchIndex));
    }

    /// <summary>
    /// All posts are indexed again when the index is gone (once, it stays empty without posts or write access), or
    /// when it was created by an older version or for another language of the board.
    /// </summary>
    private void ForceUpdateOfOutdatedIndex()
    {
        var boardSettings = BoardContext.Current.BoardSettings;
        var format = SearchAnalyzer.GetFormat(boardSettings.Culture);

        if (boardSettings.SearchIndexFormat != format)
        {
            boardSettings.SearchIndexFormat = format;
            boardSettings.ForceUpdateSearchIndex = true;
        }
        else if (!this.Get<ISearch>().IndexExists && RestoredBoards.TryAdd(boardSettings.BoardId, true))
        {
            boardSettings.ForceUpdateSearchIndex = true;
        }
    }

    /// <summary>
    /// Gets the time of the last search index update from the board settings.
    /// </summary>
    /// <returns>The time of the last update, <see cref="DateTime.MinValue"/> if there was none or it can't be read.</returns>
    private static DateTime GetLastSend()
    {
        var lastSend = DateTime.MinValue;

        var boardSettings = BoardContext.Current.BoardSettings;

        if (!boardSettings.LastSearchIndexUpdated.IsSet())
        {
            return lastSend;
        }

        try
        {
            lastSend = Convert.ToDateTime(boardSettings.LastSearchIndexUpdated, CultureInfo.InvariantCulture);
        }
        catch (Exception)
        {
            lastSend = DateTime.MinValue;
        }

        return lastSend;
    }

    /// <summary>
    /// The is time to update search index.
    /// </summary>
    /// <returns>
    /// The <see cref="bool"/>.
    /// </returns>
    private bool IsTimeToUpdateSearchIndex(DateTime lastSend)
    {
        var boardSettings = BoardContext.Current.BoardSettings;

        var now = this.TimeProvider.GetUtcNow().UtcDateTime;

        var sendEveryXHours = boardSettings.UpdateSearchIndexEveryXHours;

        if (boardSettings.ForceUpdateSearchIndex)
        {
            boardSettings.LastSearchIndexUpdated = now.ToString(CultureInfo.InvariantCulture);
            boardSettings.ForceUpdateSearchIndex = false;

            BoardContext.Current.Get<BoardSettingsService>().SaveBoardValues(
                boardSettings,
                nameof(BoardSettings.LastSearchIndexUpdated),
                nameof(BoardSettings.ForceUpdateSearchIndex));

            return true;
        }

        // the last update is stored in utc like the post times, the update runs at night (server time)
        var updateIndex = lastSend < now.AddHours(-sendEveryXHours)
                          && this.TimeProvider.GetLocalNow().Hour < 6;

        if (!updateIndex)
        {
            return false;
        }

        boardSettings.LastSearchIndexUpdated = now.ToString(CultureInfo.InvariantCulture);

        BoardContext.Current.Get<BoardSettingsService>().SaveBoardValues(boardSettings, nameof(BoardSettings.LastSearchIndexUpdated));

        return true;
    }
}