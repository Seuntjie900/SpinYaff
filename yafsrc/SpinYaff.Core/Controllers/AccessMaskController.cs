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

using System.Threading.Tasks;

namespace SpinYaff.Core.Controllers;

using SpinYaff.Core.BasePages;
using SpinYaff.Core.Filters;
using SpinYaff.Core.Model;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;

/// <summary>
/// The YAF Album controller.
/// </summary>
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
[AdminAuthorization(ForumPages.Admin_EditGroup)]
public class AccessMaskController : ForumBaseController
{
    /// <summary>
    /// Sets the group access mask for the forum
    /// </summary>
    /// <param name="pagedResults">The paged results.</param>
    /// <returns>IActionResult.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("SetGroupMask")]
    public async Task<IActionResult> SetGroupMask([FromBody] PagedResults pagedResults)
    {
        if (!BoardContext.Current.IsAdmin)
        {
            return this.Ok();
        }

        var forumId = pagedResults.UserId;
        var accessMaskId = pagedResults.PageSize;
        var roleId = pagedResults.PageNumber;

        // role, access mask and forum must belong to the board (the ids are sent by the client)
        if (!await this.Get<IGroupAdminService>().SetForumAccessAsync(this.Get<ICurrentForumUser>(), roleId, forumId, accessMaskId))
        {
            return this.BadRequest();
        }

        return this.Ok();
    }
}