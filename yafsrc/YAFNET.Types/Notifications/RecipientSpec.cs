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

namespace YAF.Types.Notifications;

using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Who gets a notification. The kinds of the forum are resolved by the notification service; a
/// <see cref="Custom"/> spec is resolved by the <see cref="IRecipientResolver"/> of an extension.
/// </summary>
public abstract record RecipientSpec
{
    /// <summary>
    /// A user.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns>The spec.</returns>
    public static RecipientSpec User(int userId) => new UsersSpec([userId]);

    /// <summary>
    /// Users.
    /// </summary>
    /// <param name="userIds">The user ids.</param>
    /// <returns>The spec.</returns>
    public static RecipientSpec Users(IEnumerable<int> userIds) => new UsersSpec([.. userIds]);

    /// <summary>
    /// An e-mail address without a forum user (e.g. an account that is not created yet, or the addresses of a board
    /// setting). It only gets the e-mail.
    /// </summary>
    /// <param name="address">The address.</param>
    /// <param name="name">The name.</param>
    /// <param name="languageFile">The language of the mail; null for the language of the request.</param>
    /// <returns>The spec.</returns>
    public static RecipientSpec Email(string address, string name = null, string languageFile = null) =>
        new EmailSpec(address, name, languageFile);

    /// <summary>
    /// The recipients of an extension's <see cref="IRecipientResolver"/>.
    /// </summary>
    /// <param name="resolverKey">The key of the resolver.</param>
    /// <param name="args">The arguments for the resolver.</param>
    /// <returns>The spec.</returns>
    public static RecipientSpec Custom(string resolverKey, object args = null) => new CustomSpec(resolverKey, args);

    /// <summary>
    /// The recipients of all specs (each user once).
    /// </summary>
    /// <param name="specs">The specs.</param>
    /// <returns>The spec.</returns>
    public static RecipientSpec Union(params RecipientSpec[] specs) => new UnionSpec([.. specs.Where(s => s is not null)]);

    /// <summary>
    /// Users.
    /// </summary>
    /// <param name="UserIds">The user ids.</param>
    public sealed record UsersSpec(IReadOnlyList<int> UserIds) : RecipientSpec;

    /// <summary>
    /// An e-mail address.
    /// </summary>
    /// <param name="Address">The address.</param>
    /// <param name="Name">The name.</param>
    /// <param name="LanguageFile">The language file.</param>
    public sealed record EmailSpec(string Address, string Name, string LanguageFile) : RecipientSpec;

    /// <summary>
    /// The recipients of an extension.
    /// </summary>
    /// <param name="ResolverKey">The key of the resolver.</param>
    /// <param name="Args">The arguments.</param>
    public sealed record CustomSpec(string ResolverKey, object Args) : RecipientSpec;

    /// <summary>
    /// The recipients of several specs.
    /// </summary>
    /// <param name="Specs">The specs.</param>
    public sealed record UnionSpec(IReadOnlyList<RecipientSpec> Specs) : RecipientSpec;
}
