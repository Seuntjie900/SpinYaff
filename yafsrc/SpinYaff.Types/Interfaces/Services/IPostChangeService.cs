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


namespace SpinYaff.Types.Interfaces.Services;

using System;
using System.Collections.Generic;

using SpinYaff.Types.Objects;

/// <summary>
/// The changes of posts since they were read or quoted (upstream YAF.NET f0aac3b15c).
/// </summary>
public interface IPostChangeService
{
    /// <summary>
    /// Gets the quoted posts of a post that were edited after the quote (by anyone, the quote shows the old text).
    /// </summary>
    /// <param name="text">The BBCode of the quoting post.</param>
    /// <param name="quoted">The time of the quoting post.</param>
    /// <returns>The changed quoted posts, in the order of the quotes.</returns>
    IReadOnlyList<ChangedQuote> GetChangedQuotes(string text, DateTime quoted);
}
