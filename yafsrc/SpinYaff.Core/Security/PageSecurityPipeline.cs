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

namespace SpinYaff.Core.Security;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// Runs the page security rules in their order.
/// </summary>
/// <param name="rules">The rules.</param>
internal class PageSecurityPipeline(IEnumerable<IPageSecurityRule> rules) : IPageSecurityPipeline
{
    /// <summary>
    /// The rules in their order.
    /// </summary>
    private readonly List<IPageSecurityRule> rules =
        [.. rules.OrderBy(r => r.Order).ThenBy(r => r.GetType().FullName, StringComparer.Ordinal)];

    /// <summary>
    /// Gets the rules in their order.
    /// </summary>
    public IReadOnlyList<IPageSecurityRule> Rules => this.rules;

    /// <inheritdoc />
    public async Task<IActionResult> EvaluateAsync(PageSecurityContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        foreach (var rule in this.rules)
        {
            var result = await rule.EvaluateAsync(context);

            if (result is not null)
            {
                return result;
            }

            if (context.SkipPageChecks)
            {
                return null;
            }
        }

        return null;
    }
}
