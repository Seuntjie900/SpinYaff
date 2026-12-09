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

namespace SpinYaff.Core.Controllers.Modals;

using System.Threading.Tasks;

using SpinYaff.Core.BasePages;
using SpinYaff.Core.Extensions;
using SpinYaff.Core.Filters;
using SpinYaff.Types.Attributes;
using SpinYaff.Types.Modals;
using SpinYaff.Types.Objects;

/// <summary>
/// The Medal controller.
/// </summary>
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
[AdminAuthorization(ForumPages.Admin_EditMedal)]
public class MedalController : ForumBaseController
{
    /// <summary>
    /// Awards a medal to a user, or updates the award.
    /// </summary>
    /// <param name="model">The model.</param>
    /// <returns>The <see cref="IActionResult"/>.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("EditUserMedal")]
    public async Task<IActionResult> EditUserMedalAsync([FromBody] UserMedalEditModal model)
    {
        var result = await this.Get<IMedalAdminService>().SaveUserAwardAsync(this.Get<ICurrentForumUser>(), model);

        if (result.Failure == ServiceFailure.NotFound)
        {
            return this.BadRequest();
        }

        if (!result.Succeeded)
        {
            return this.Ok(new MessageModalNotification(this.Get<ILocalization>().GetErrorText(result.Error), result.Severity));
        }

        return this.Ok();
    }

    /// <summary>
    /// Awards a medal to a role, or updates the award.
    /// </summary>
    /// <param name="model">The model.</param>
    /// <returns>The <see cref="IActionResult"/>.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("EditGroupMedal")]
    public IActionResult EditGroupMedal([FromBody] GroupMedalEditModal model)
    {
        var result = this.Get<IMedalAdminService>().SaveGroupAward(this.Get<ICurrentForumUser>(), model);

        return result.Succeeded ? this.Ok() : this.BadRequest();
    }
}
