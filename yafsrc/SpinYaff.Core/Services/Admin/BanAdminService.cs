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

namespace SpinYaff.Core.Services.Admin;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;

/// <summary>
/// The ban lists of the board (moved from the Banned* pages).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
internal class BanAdminService : IBanAdminService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BanAdminService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public BanAdminService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <inheritdoc />
    public PagedItems<T> GetPaged<T>(IForumActor admin, string search, int pageIndex, int pageSize)
        where T : class, IEntity, IHaveID, IHaveBoardID, new()
    {
        ArgumentNullException.ThrowIfNull(admin);

        // the search finds the entries that contain the text, the pager counts them
        var criteria = Filter<T>(admin.BoardId, search);

        var repository = this.GetRepository<T>();

        return new PagedItems<T>(repository.GetPaged(criteria, pageIndex, pageSize), repository.Count(criteria).ToType<int>());
    }

    /// <inheritdoc />
    public T Get<T>(IForumActor admin, int id)
        where T : class, IEntity, IHaveID, IHaveBoardID, new()
    {
        ArgumentNullException.ThrowIfNull(admin);

        return this.GetRepository<T>().GetSingle(x => x.ID == id && x.BoardID == admin.BoardId);
    }

    /// <inheritdoc />
    public List<string> Test<T>(IForumActor admin, string value)
        where T : class, IEntity, IHaveID, IHaveBoardID, new()
    {
        ArgumentNullException.ThrowIfNull(admin);

        var mask = MaskOf<T>().Compile();

        bool Matches(string m) =>
            typeof(T) == typeof(BannedIP) ? IPHelper.IsBanned(m, value) : ValidationHelper.IsBanMatch(value, m);

        return
        [
            .. this.GetRepository<T>().Get(x => x.BoardID == admin.BoardId).Select(mask)
                .Where(m => m.IsSet() && Matches(m))
        ];
    }

    /// <inheritdoc />
    public async Task<byte[]> ExportAsync<T>(IForumActor admin)
        where T : class, IEntity, IHaveID, IHaveBoardID, new()
    {
        ArgumentNullException.ThrowIfNull(admin);

        var mask = MaskOf<T>().Compile();

        var bans = await this.GetRepository<T>().GetAsync(x => x.BoardID == admin.BoardId);

        var stream = new MemoryStream();
        var streamWriter = new StreamWriter(stream);

        bans.ForEach(
            ban =>
            {
                streamWriter.Write(mask(ban));
                streamWriter.Write(streamWriter.NewLine);
            });

        streamWriter.Close();

        return stream.ToArray();
    }

    /// <inheritdoc />
    public async Task<string> DeleteAsync<T>(IForumActor admin, int id)
        where T : class, IEntity, IHaveID, IHaveBoardID, new()
    {
        ArgumentNullException.ThrowIfNull(admin);

        // only bans of the board
        var ban = await this.GetRepository<T>().GetSingleAsync(x => x.ID == id && x.BoardID == admin.BoardId);

        if (ban is null)
        {
            return null;
        }

        await this.GetRepository<T>().DeleteAsync(x => x.ID == id && x.BoardID == admin.BoardId);

        var mask = MaskOf<T>().Compile()(ban);

        if (typeof(T) == typeof(BannedIP) && this.Get<BoardSettings>().LogBannedIP)
        {
            this.Get<ILogger<BanAdminService>>().Log(
                admin.UserId,
                " SpinYaff.Pages.Admin.bannedip",
                $"IP or mask {mask} was deleted by {admin.User.DisplayOrUserName()}.",
                EventLogTypes.IpBanLifted);
        }

        return mask;
    }

    /// <inheritdoc />
    public async Task<ServiceResult<int>> ImportAbuseIpDbBlackListAsync(IForumActor admin)
    {
        ArgumentNullException.ThrowIfNull(admin);

        AbuseIpDbBlackList blackList;

        try
        {
            blackList = await this.Get<IIpInfoService>()
                .GetAbuseIpDbBlackListAsync(this.Get<BoardSettings>().AbuseIpDbApiKey, 55, 10000);
        }
        catch (Exception x)
        {
            // e.g. an invalid api key or no connection (the page stopped with an error)
            this.Get<ILogger<BanAdminService>>().Error(x, "The blacklist of AbuseIPDB could not be loaded");

            return ServiceResult<int>.From(
                ServiceResult.Fail(new ServiceError("ADMIN_BANNEDIP", "MSG_BLACKLIST_FAILED", [x.Message]), MessageTypes.danger));
        }

        return ServiceResult.Ok(
            await this.Get<IDataImporter>().BannedIpAddressesImportAsync(admin.BoardId, admin.UserId, blackList.Data));
    }

    /// <summary>
    /// Gets the mask of a ban.
    /// </summary>
    /// <typeparam name="T">The type of the ban.</typeparam>
    /// <returns>The expression of the mask.</returns>
    private static Expression<Func<T, string>> MaskOf<T>()
    {
        LambdaExpression mask = typeof(T).Name switch
        {
            nameof(BannedIP) => (Expression<Func<BannedIP, string>>)(x => x.Mask),
            nameof(BannedName) => (Expression<Func<BannedName, string>>)(x => x.Mask),
            nameof(BannedEmail) => (Expression<Func<BannedEmail, string>>)(x => x.Mask),
            nameof(BannedUserAgent) => (Expression<Func<BannedUserAgent, string>>)(x => x.UserAgent),
            nameof(BannedCountry) => (Expression<Func<BannedCountry, string>>)(x => x.Country),
            _ => throw new NotSupportedException($"{typeof(T).Name} is no ban list")
        };

        return (Expression<Func<T, string>>)mask;
    }

    /// <summary>
    /// Gets the filter of the bans of a board, with the search text.
    /// </summary>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="boardId">The board.</param>
    /// <param name="search">The text the mask contains, or null.</param>
    /// <returns>The filter.</returns>
    private static Expression<Func<T, bool>> Filter<T>(int boardId, string search)
        where T : IHaveBoardID
    {
        var mask = MaskOf<T>();
        var parameter = mask.Parameters[0];

        Expression body = Expression.Equal(
            Expression.Property(parameter, nameof(IHaveBoardID.BoardID)),
            Expression.Constant(boardId));

        if (search.IsSet())
        {
            body = Expression.AndAlso(
                body,
                Expression.Call(
                    mask.Body,
                    typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!,
                    Expression.Constant(search)));
        }

        return Expression.Lambda<Func<T, bool>>(body, parameter);
    }

    /// <inheritdoc />
    public bool Save<T>(IForumActor admin, int? id, string mask, string reason)
        where T : class, IEntity, IHaveID, IHaveBoardID, new()
    {
        ArgumentNullException.ThrowIfNull(admin);

        if (typeof(T) == typeof(BannedIP))
        {
            if (!this.GetRepository<BannedIP>().Save(id, mask, reason, admin.UserId))
            {
                return false;
            }

            if (this.Get<BoardSettings>().LogBannedIP)
            {
                this.Get<ILogger<BanAdminService>>().Log(
                    $"IP or mask {mask} was saved by {admin.User.DisplayOrUserName()}.",
                    EventLogTypes.IpBanSet);
            }

            return true;
        }

        if (typeof(T) == typeof(BannedEmail))
        {
            return this.GetRepository<BannedEmail>().Save(id, mask, reason);
        }

        if (typeof(T) == typeof(BannedName))
        {
            return this.GetRepository<BannedName>().Save(id, mask, reason);
        }

        if (typeof(T) == typeof(BannedUserAgent))
        {
            return this.GetRepository<BannedUserAgent>().Save(id, mask);
        }

        if (typeof(T) == typeof(BannedCountry))
        {
            return this.GetRepository<BannedCountry>().Save(id, mask);
        }

        throw new NotSupportedException($"{typeof(T).Name} is no ban.");
    }
}
