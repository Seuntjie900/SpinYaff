/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bj�rnar Henden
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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace SpinYaff.Pages.Profile;

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Rendering;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Model;
using SpinYaff.Types.Extensions;
using SpinYaff.Types.Models;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Profiles;

/// <summary>
/// The edit profile page
/// </summary>
public class EditProfileModel : ProfilePage
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "EditProfileModel" /> class.
    /// </summary>
    public EditProfileModel()
        : base("EDIT_PROFILE", ForumPages.Profile_EditProfile)
    {
    }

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
    /// Gets or sets the user profile custom.
    /// </summary>
    [BindProperty]
    public IEnumerable<ProfileCustom> UserProfileCustom { get; set; }

    /// <summary>
    /// Gets a value indicating whether this instance is farsi culture.
    /// </summary>
    /// <value><c>true</c> if this instance is farsi culture; otherwise, <c>false</c>.</value>
    public bool IsFarsiCulture => this.CurrentCultureInfo.IsFarsiCulture();

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public EditProfileInputModel Input { get; set; }

    /// <summary>
    /// Gets the current Culture information.
    /// </summary>
    /// <value>
    /// The current Culture information.
    /// </value>
    private CultureInfo CurrentCultureInfo {
        get {
            if (field != null)
            {
                return field;
            }

            field = CultureInfoHelper.GetCultureByUser(
                this.PageBoardContext.BoardSettings,
                this.PageBoardContext.PageUser);

            return field;
        }
    }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(this.PageBoardContext.PageUser.DisplayOrUserName(), this.Get<ILinkBuilder>().GetLink(ForumPages.MyAccount));
        this.PageBoardContext.PageLinks.AddLink(this.GetText("EDIT_PROFILE", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Page Load
    /// </summary>
    public async Task<IActionResult> OnGetAsync()
    {
        this.Input = new EditProfileInputModel();

        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// Update Country
    /// </summary>
    public void OnPost()
    {
        this.LoadCountriesAndRegions(this.Input.Country);
    }

    /// <summary>
    /// Save the Profile
    /// </summary>
    public async Task<IActionResult> OnPostUpdateProfileAsync()
    {
        var result = await this.Get<IUserProfileService>().UpdateProfileAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageUserID,
            this.Input);

        if (!result.Succeeded)
        {
            return result.Failure == ServiceFailure.Validation
                       ? await this.ShowInvalidAsync(this.Localization.GetErrorText(result.Error))
                       : this.FailureResult(result);
        }

        if (result.Value == ProfileSaveState.UserBanned)
        {
            // the user is deleted and logged out, nothing is saved
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
        }

        // the page stays open (it went to the account without a message)
        return this.PageBoardContext.SessionNotify(
            this.GetText("EDIT_PROFILE", "PROFILE_SAVED"),
            MessageTypes.success,
            ForumPages.Profile_EditProfile);
    }

    /// <summary>
    /// Get Location via IP Address: the form is shown again with the posted values and the found country and city.
    /// </summary>
    public async Task<IActionResult> OnPostGetLocationAsync()
    {
        var userIpLocator = await this.Get<IIpInfoService>().GetUserIpLocatorAsync(this.Request.GetUserRealIPAddress());

        if (userIpLocator is null)
        {
            return await this.ShowInvalidAsync(this.GetText("EDIT_PROFILE", "LOCATION_NOT_FOUND"));
        }

        if (userIpLocator.CountryCode.IsSet() && !userIpLocator.CountryCode.Equals("-"))
        {
            this.Input.Country = userIpLocator.CountryCode;

            // the form shows the found value, not the posted one
            this.ModelState.Remove("Input.Country");
        }

        if (userIpLocator.CityName.IsSet() && !userIpLocator.CityName.Equals("-"))
        {
            this.Input.City = userIpLocator.CityName;

            // the form shows the found value, not the posted one
            this.ModelState.Remove("Input.City");
        }

        await this.ShowPostedFormAsync();

        return this.Page();
    }

    /// <summary>
    /// Shows the form again with the posted values and the message (a redirect to the page lost all changes).
    /// </summary>
    /// <param name="message">The message.</param>
    /// <returns>The page.</returns>
    private async Task<IActionResult> ShowInvalidAsync(string message)
    {
        await this.ShowPostedFormAsync();

        return this.PageBoardContext.Notify(message, MessageTypes.warning);
    }

    /// <summary>
    /// Loads the lists and the custom fields of the form for the posted values.
    /// </summary>
    private async Task ShowPostedFormAsync()
    {
        // the custom fields are posted without their definitions (name, type, required)
        this.UserProfileCustom =
        [
            .. (this.Input.CustomProfile ?? []).Where(p => p.Value.IsSet())
                .Select(p => new ProfileCustom { ProfileDefinitionID = p.ID, Value = p.Value })
        ];

        await this.LoadCustomProfileAsync();

        this.LoadCountriesAndRegions(this.Input.Country);

        this.LoadGenders(Math.Max(0, StaticDataHelper.Gender().ToList().FindIndex(g => g.Value == this.Input.Gender)));
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private Task BindDataAsync()
    {
        this.Input.Birthday =
            this.PageBoardContext.MembershipUser.Profile_Birthday.HasValue && this.PageBoardContext.MembershipUser.Profile_Birthday.Value >
            DateTimeHelper.SqlDbMinTime()
                ? this.PageBoardContext.MembershipUser.Profile_Birthday.Value.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : string.Empty;

        this.Input.DisplayName = this.PageBoardContext.PageUser.DisplayName;
        this.Input.City = this.PageBoardContext.MembershipUser.Profile_City;
        this.Input.Location = this.PageBoardContext.MembershipUser.Profile_Location;
        this.Input.HomePage = this.PageBoardContext.MembershipUser.Profile_Homepage;
        this.Input.RealName = this.PageBoardContext.MembershipUser.Profile_RealName;
        this.Input.Occupation = this.PageBoardContext.MembershipUser.Profile_Occupation;
        this.Input.Interests = this.PageBoardContext.MembershipUser.Profile_Interests;
        this.Input.Blog = this.PageBoardContext.MembershipUser.Profile_Blog;

        this.LoadCountriesAndRegions(this.PageBoardContext.MembershipUser.Profile_Country);

        this.LoadGenders(this.PageBoardContext.MembershipUser.Profile_Gender);

        return this.LoadCustomProfileAsync();
    }

    /// <summary>
    /// Load the custom profile.
    /// </summary>
    private async Task LoadCustomProfileAsync()
    {
        this.Input.CustomProfile = await this.Get<IUserProfileService>().GetCustomProfileAsync(
            this.Get<ICurrentForumUser>(),
            this.PageBoardContext.PageUserID,
            this.UserProfileCustom);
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

            if (this.PageBoardContext.MembershipUser.Profile_Region.IsSet())
            {
                regions.ForEach(
                    region =>
                    {
                        if (region.Value == this.PageBoardContext.MembershipUser.Profile_Region.Trim())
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
