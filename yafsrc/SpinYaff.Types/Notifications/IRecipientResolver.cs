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

namespace SpinYaff.Types.Notifications;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Resolves the recipients of a spec: the forum's resolvers handle the kinds of <see cref="RecipientSpec"/>, an
/// extension's resolver handles <see cref="RecipientSpec.Custom"/> specs with its <see cref="Key"/> (e.g. "the
/// submitter of the content 42"). The resolvers are services.
/// </summary>
public interface IRecipientResolver
{
    /// <summary>
    /// Gets the key: the <c>ResolverKey</c> of the custom specs, or the name of the spec type for the resolvers of the
    /// forum (e.g. <c>UsersSpec</c>).
    /// </summary>
    string Key { get; }

    /// <summary>
    /// Resolves the users of a spec.
    /// </summary>
    /// <param name="spec">The spec.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The user ids.</returns>
    Task<IReadOnlyCollection<int>> ResolveAsync(RecipientSpec spec, CancellationToken ct);
}
