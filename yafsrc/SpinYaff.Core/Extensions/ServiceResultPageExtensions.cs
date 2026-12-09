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

namespace SpinYaff.Core.Extensions;

using System;

using SpinYaff.Core.BasePages;
using SpinYaff.Types.Objects;

/// <summary>
/// Turns a <see cref="ServiceResult"/> into the UI feedback of a forum page.
/// </summary>
public static class ServiceResultPageExtensions
{
    /// <param name="page">The page.</param>
    extension(ForumPage page)
    {
        /// <summary>
        /// Shows the first error of a failed result (like pages notify one message at a time).
        /// </summary>
        /// <param name="result">The result.</param>
        /// <returns>Returns <c>true</c> when the result failed.</returns>
        public bool NotifyIfFailed(ServiceResult result)
        {
            ArgumentNullException.ThrowIfNull(result);

            if (result.Succeeded)
            {
                return false;
            }

            page.PageBoardContext.Notify(page.Localization.GetErrorText(result.Error), result.Severity);

            return true;
        }

        /// <summary>
        /// The page result of a failed call: the info page for <see cref="ServiceFailure.NotFound"/>,
        /// the access denied page for <see cref="ServiceFailure.AccessDenied"/>, otherwise the page
        /// with the first error.
        /// </summary>
        /// <param name="result">The failed result.</param>
        /// <returns>The page result.</returns>
        public IActionResult FailureResult(ServiceResult result)
        {
            ArgumentNullException.ThrowIfNull(result);

            return result.Failure switch
                {
                    ServiceFailure.NotFound => page.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid),
                    ServiceFailure.AccessDenied => page.Get<ILinkBuilder>().AccessDenied(),
                    _ => page.PageBoardContext.Notify(page.Localization.GetErrorText(result.Error), result.Severity)
                };
        }
    }
}
