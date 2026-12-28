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

namespace SpinYaff.Pages.Admin.EditUser;

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Core.Context;
using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;

/// <summary>
/// Class UsersProfileModel.
/// Implements the <see cref="SpinYaff.Core.BasePages.AdminPage" />
/// </summary>
/// <seealso cref="SpinYaff.Core.BasePages.AdminPage" />
public class UsersProfileModel : AdminPage
{
    /// <summary>
    /// Gets or sets the User Data.
    /// </summary>
    public Tuple<User, AspNetUsers, Rank, VAccess> EditUser { get; set; }

    /// <summary>
    /// Gets or sets the genders.
    /// </summary>
    [BindProperty]
    public List<SelectListItem> Genders { get; set; }

    /// <summary>
    /// Gets or sets the countries.
    /// </summary>
    public List<SelectListItem> Countries { get; set; }

    /// <summary>
    /// Gets or sets the regions.
    /// </summary>
    public List<SelectListItem> Regions { get; set; }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public UsersProfileInputModel Input { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="UsersProfileModel"/> class.
    /// </summary>
    public UsersProfileModel()
        : base("ADMIN_EDITUSER", ForumPages.Admin_EditUser)
    {
    }

    /// <summary>
    /// Called when [get].
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnGetAsync(int userId)
    {
        if (!BoardContext.Current.IsAdmin)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        this.Input = new UsersProfileInputModel
        {
                         UserId = userId
                     };

        return await this.BindDataAsync(userId);
    }

    /// <summary>
    /// Updates the User Info
    /// </summary>
    public async Task<IActionResult> OnPostSaveAsync(int userId)
    {
        var admin = this.Get<ICurrentForumUser>();

        if (this.Get<IUserAdminService>().GetOpenedUser(admin, this.Input.UserId) is null)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Admin_EditUser,
                new {
                    u = this.Input.UserId
                });
        }

        // the checks of the own profile (the admin doesn't have to fill the required fields of the user)
        var result = await this.Get<IUserAdminService>().UpdateProfileAsync(
            admin,
            this.Input.UserId,
            new EditProfileInputModel
            {
                DisplayName = this.Input.DisplayName,
                RealName = this.Input.RealName,
                Birthday = this.Input.Birthday,
                Occupation = this.Input.Occupation,
                Interests = this.Input.Interests,
                Gender = this.Input.Gender,
                Location = this.Input.Location,
                Country = this.Input.Country,
                Region = this.Input.Region,
                City = this.Input.City,
                HomePage = this.Input.HomePage,
                Blog = this.Input.Blog,
                CustomProfile = this.Input.CustomProfile
            });

        switch (result.Failure)
        {
            case ServiceFailure.AccessDenied:
                return this.Get<ILinkBuilder>().Redirect(
                    ForumPages.Admin_EditUser,
                    new {
                        u = this.Input.UserId
                    });
            case ServiceFailure.NotFound:
                return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        if (!result.Succeeded)
        {
            this.PageBoardContext.SessionNotify(this.Localization.GetErrorText(result.Error), result.Severity);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View3" });
    }

    /// <summary>
    /// Get Location via IP Address: the form is shown again with the posted values and the found country and city.
    /// </summary>
    public async Task<IActionResult> OnPostGetLocationAsync()
    {
        var admin = this.Get<ICurrentForumUser>();

        var user = this.Get<IUserAdminService>().GetOpenedUser(admin, this.Input.UserId);

        if (user is null)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId });
        }

        this.EditUser = user;

        // the last address of the user, not the one of the admin
        var userIpLocator = await this.Get<IIpInfoService>().GetUserIpLocatorAsync(this.EditUser.Item1.IP);

        if (userIpLocator is not null)
        {
            if (userIpLocator.CountryCode.IsSet() && !userIpLocator.CountryCode.Equals("-"))
            {
                this.Input.Country = userIpLocator.CountryCode;

                // the form shows the found value, not the posted one
                this.ModelState.Remove("Input.Country");
            }

            if (userIpLocator.CityName.IsSet() && !userIpLocator.CityName.Equals("-"))
            {
                this.Input.City = userIpLocator.CityName;
                this.ModelState.Remove("Input.City");
            }
        }

        // the custom fields are posted without their definitions (name, type, required)
        this.Input.CustomProfile = await this.Get<IUserProfileService>().GetCustomProfileAsync(
            admin,
            this.Input.UserId,
            [
                .. (this.Input.CustomProfile ?? []).Where(p => p.Value.IsSet())
                    .Select(p => new ProfileCustom { ProfileDefinitionID = p.ID, Value = p.Value })
            ]);

        this.LoadCountriesAndRegions(this.Input.Country);

        this.LoadGenders(Math.Max(0, StaticDataHelper.Gender().ToList().FindIndex(g => g.Value == this.Input.Gender)));

        return userIpLocator is null
                   ? this.PageBoardContext.Notify(this.GetText("EDIT_PROFILE", "LOCATION_NOT_FOUND"), MessageTypes.warning)
                   : this.Page();
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private async Task<IActionResult> BindDataAsync(int userId)
    {
        var admin = this.Get<ICurrentForumUser>();

        var user = this.Get<IUserAdminService>().GetOpenedUser(admin, userId);

        if (user is null)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Admin_EditUser,
                new {
                    u = userId
                });
        }

        this.EditUser =
            user;

        this.Input.Birthday =
            this.EditUser.Item2.Profile_Birthday.HasValue && this.EditUser.Item2.Profile_Birthday.Value >
            DateTimeHelper.SqlDbMinTime()
                ? this.EditUser.Item2.Profile_Birthday.Value.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : string.Empty;

        this.Input.DisplayName = this.EditUser.Item1.DisplayName;
        this.Input.City = this.EditUser.Item2.Profile_City;
        this.Input.Location = this.EditUser.Item2.Profile_Location;
        this.Input.HomePage = this.EditUser.Item2.Profile_Homepage;
        this.Input.RealName = this.EditUser.Item2.Profile_RealName;
        this.Input.Occupation = this.EditUser.Item2.Profile_Occupation;
        this.Input.Interests = this.EditUser.Item2.Profile_Interests;
        this.Input.Blog = this.EditUser.Item2.Profile_Blog;

        this.LoadCountriesAndRegions(this.EditUser.Item2.Profile_Country);

        this.LoadGenders(this.EditUser.Item2.Profile_Gender);

        // the fields of the board with the values of the user (or the default values)
        this.Input.CustomProfile = await this.Get<IUserProfileService>().GetCustomProfileAsync(admin, userId);

        return this.Page();
    }

    /// <summary>
    /// The load genders.
    /// </summary>
    /// <param name="genderSelectedItem">
    /// The gender selected item.
    /// </param>
    private void LoadGenders(int genderSelectedItem)
    {
        var genders = StaticDataHelper.Gender().ToList();

        try
        {
            genders[genderSelectedItem].Selected = true;
        }
        catch (Exception)
        {
            genders[0].Selected = true;
        }

        this.Genders = genders;
    }

    /// <summary>
    /// The load countries and regions.
    /// </summary>
    /// <param name="countryCode">
    /// The country code.
    /// </param>
    private void LoadCountriesAndRegions(string countryCode)
    {
        var countries = StaticDataHelper.Countries().ToList();

        if (countryCode.IsSet())
        {
            countries.ForEach(
                country =>
                {
                    if (country.Value == countryCode)
                    {
                        country.Selected = true;
                    }
                });

            var regions = LookForNewRegionsBind(countryCode);

            if (this.EditUser.Item2.Profile_Region.IsSet())
            {
                regions.ForEach(
                    region =>
                    {
                        if (region.Value == this.EditUser.Item2.Profile_Region.Trim())
                        {
                            region.Selected = true;
                        }
                    });
            }

            this.Regions = regions;
        }
        else
        {
            this.Regions = [];
        }

        this.Countries = countries;
    }

    /// <summary>
    /// Looks for new regions bind.
    /// </summary>
    /// <param name="country">
    /// The country.
    /// </param>
    private static List<SelectListItem> LookForNewRegionsBind(string country)
    {
        return [.. StaticDataHelper.Regions(country)];
    }
}
