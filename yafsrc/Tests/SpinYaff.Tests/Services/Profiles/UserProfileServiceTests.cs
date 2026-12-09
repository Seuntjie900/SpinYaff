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

namespace SpinYaff.Tests.Services.Profiles;

using System.IO;
using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;


using SpinYaff.Core.Services;
using SpinYaff.Core.Services.Profiles;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.InputModels;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Profiles;

/// <summary>
/// <see cref="IUserProfileService"/>: profile, settings, two factor authentication, signature, block options
/// and avatar.
/// </summary>
[TestFixture]
public class UserProfileServiceTests : ServiceTestBase
{
    private IAspNetUsersHelper users;

    private ISpamWordCheck spamWords;

    private IFormatMessage formatMessage;

    private ITwoFactorAuthService twoFactor;

    private IUserDisplayName displayNames;

    private SignInManager<AspNetUsers> signInManager;

    private AspNetUsers membershipUser;

    private string webRoot;

    private IUserProfileService Profiles => this.Resolve<IUserProfileService>();

    [SetUp]
    public void SetUp()
    {
        this.membershipUser = new AspNetUsers { Id = "member-key", UserName = "Member", Email = "member@example.com" };

        this.users.GetMembershipUserByIdAsync(Arg.Any<int>()).Returns(this.membershipUser);
        this.users.UpdateUserAsync(Arg.Any<AspNetUsers>()).Returns(IdentityResult.Success);

        this.Board.BoardSettings.EnableDisplayName = false;
    }

    [TearDown]
    public void TearDown()
    {
        Directory.Delete(this.webRoot, true);
    }

    [Test]
    public async Task Update_Own_Profile()
    {
        var result = await this.Profiles.UpdateProfileAsync(
            this.Actors.Member,
            this.Actors.MemberId,
            new EditProfileInputModel { HomePage = "example.com", City = " Berlin ", Gender = "x" });

        result.Value.Should().Be(ProfileSaveState.Saved);

        this.membershipUser.Profile_Homepage.Should().Be("https://example.com");
        this.membershipUser.Profile_City.Should().Be("Berlin");
        await this.users.Received(1).UpdateUserAsync(this.membershipUser);
        this.Board.Events.OfType<UpdateUserEvent>().Should().ContainSingle(e => e.UserId == this.Actors.MemberId);
    }

    [Test]
    public async Task Only_The_User_And_Admins_Change_A_Profile()
    {
        (await this.Profiles.UpdateProfileAsync(this.Actors.Moderator, this.Actors.MemberId, new EditProfileInputModel()))
            .Failure.Should().Be(ServiceFailure.AccessDenied);
        (await this.Profiles.UpdateProfileAsync(this.Actors.Guest, this.Actors.GuestId, new EditProfileInputModel()))
            .Failure.Should().Be(ServiceFailure.AccessDenied);

        (await this.Profiles.UpdateProfileAsync(this.Actors.Admin, this.Actors.MemberId, new EditProfileInputModel()))
            .Value.Should().Be(ProfileSaveState.Saved);
        (await this.Profiles.UpdateProfileAsync(this.Actors.Admin, 99999, new EditProfileInputModel()))
            .Failure.Should().Be(ServiceFailure.NotFound);
    }

    [Test]
    public async Task Invalid_Profile_Values_Are_Not_Saved()
    {
        (await this.Profiles.UpdateProfileAsync(
             this.Actors.Member,
             this.Actors.MemberId,
             new EditProfileInputModel { Blog = "not a url" })).Error.Should()
            .BeEquivalentTo(new { Page = "PROFILE", Tag = "BAD_WEBLOG" });

        this.Board.Localization.Add("EDIT_PROFILE", "INTERESTS", "Interests");

        (await this.Profiles.UpdateProfileAsync(
             this.Actors.Member,
             this.Actors.MemberId,
             new EditProfileInputModel { Interests = new string('a', 4001) })).Error.Should()
            .BeEquivalentTo(new { Page = "EDIT_PROFILE", Tag = "FIELD_TOOLONG", Args = new object[] { "Interests", 4000 } });

        await this.users.DidNotReceive().UpdateUserAsync(Arg.Any<AspNetUsers>());
    }

    [Test]
    public async Task A_Taken_Display_Name_Is_Refused()
    {
        this.Board.BoardSettings.EnableDisplayName = true;
        this.Board.BoardSettings.AllowDisplayNameModification = true;
        this.displayNames.FindUserByName("Taken").Returns(new User());

        (await this.Profiles.UpdateProfileAsync(
             this.Actors.Member,
             this.Actors.MemberId,
             new EditProfileInputModel { DisplayName = "Taken" })).Error.Should()
            .BeEquivalentTo(new { Page = "REGISTER", Tag = "ALREADY_REGISTERED_DISPLAYNAME" });
    }

    [Test]
    public async Task A_Spam_Home_Page_Bans_The_User()
    {
        this.Board.BoardSettings.IgnoreSpamWordCheckPostCount = 10;
        this.Board.BoardSettings.BotHandlingOnRegister = 2;
        this.spamWords.CheckForSpamWord(Arg.Any<string>(), out Arg.Any<string>()).Returns(true);

        var result = await this.Profiles.UpdateProfileAsync(
            this.Actors.Member,
            this.Actors.MemberId,
            new EditProfileInputModel { HomePage = "https://spam.example.com" });

        result.Value.Should().Be(ProfileSaveState.UserBanned);
        await this.users.Received(1).DeleteAndBanUserAsync(Arg.Is<User>(u => u.ID == this.Actors.MemberId), this.membershipUser, Arg.Any<string>());
        await this.users.DidNotReceive().UpdateUserAsync(Arg.Any<AspNetUsers>());
    }

    [Test]
    public async Task Custom_Profile_Fields_Show_The_Saved_Value_Or_The_Default()
    {
        int city;

        using (var db = this.Database.Open())
        {
            city = (int)db.Insert(
                new ProfileDefinition { BoardID = TestDatabase.BoardId, Name = "Town", DataType = "Text", DefaultValue = "Paris", Length = 5 },
                true);
            db.Insert(new ProfileDefinition { BoardID = TestDatabase.BoardId, Name = "Pet", DataType = "Text", DefaultValue = string.Empty });
        }

        (await this.Profiles.GetCustomProfileAsync(this.Actors.Member, this.Actors.MemberId))
            .Single(f => f.Name == "Town").Value.Should().Be("Paris");

        var input = new EditProfileInputModel { CustomProfile = [new ProfileDefinition { ID = city, Value = "Hamburg" }] };

        (await this.Profiles.UpdateProfileAsync(this.Actors.Member, this.Actors.MemberId, input)).Succeeded.Should().BeTrue();

        // the length of the field is taken from the database
        (await this.Profiles.GetCustomProfileAsync(this.Actors.Member, this.Actors.MemberId))
            .Single(f => f.Name == "Town").Value.Should().Be("Hambu");
        (await this.Profiles.GetCustomProfileAsync(this.Actors.Moderator, this.Actors.MemberId)).Should().BeEmpty();
    }

    [Test]
    public async Task Settings_Keep_Values_That_Are_Not_Offered()
    {
        this.Board.BoardSettings.AllowUserTheme = false;

        using (var db = this.Database.Open())
        {
            db.UpdateOnly(() => new User { TimeZone = "Europe/Berlin", ThemeFile = "mine" }, u => u.ID == this.Actors.MemberId);
        }

        var result = await this.Profiles.UpdateSettingsAsync(
            this.Actors.Member,
            this.Actors.MemberId,
            new UpdateSettingsCommand { TimeZone = "Not/AZone", Theme = "other", Activity = true, PageSize = 10 });

        result.Value.ChangeEmailSentTo.Should().BeNull();

        using (var db = this.Database.Open())
        {
            var user = db.SingleById<User>(this.Actors.MemberId);

            user.TimeZone.Should().Be("Europe/Berlin");
            user.ThemeFile.Should().Be("mine");
            user.Activity.Should().BeTrue();
            user.PageSize.Should().Be(10);
        }
    }

    [Test]
    public async Task A_New_Email_Needs_The_Password()
    {
        this.Board.BoardSettings.AllowEmailChange = true;
        this.membershipUser.PasswordHash = "hash";
        this.users.PasswordHasher.Returns(Substitute.For<IPasswordHasher<AspNetUsers>>());

        (await this.Profiles.UpdateSettingsAsync(
             this.Actors.Member,
             this.Actors.MemberId,
             new UpdateSettingsCommand { Email = "new@example.com", CurrentPassword = "wrong" })).Error.Should()
            .BeEquivalentTo(new { Page = "EDIT_PROFILE", Tag = "WRONG_PASSWORD" });

        this.users.GetUserByEmailAsync("taken@example.com").Returns(new AspNetUsers());

        (await this.Profiles.UpdateSettingsAsync(
             this.Actors.Member,
             this.Actors.MemberId,
             new UpdateSettingsCommand { Email = "taken@example.com" })).Error.Should()
            .BeEquivalentTo(new { Page = "EDIT_PROFILE", Tag = "DUPLICATED_EMAIL" });
    }

    [Test]
    public async Task Two_Factor_Authentication_On_And_Off()
    {
        this.twoFactor.ValidatePin("KEY", "123456").Returns(true);

        (await this.Profiles.EnableTwoFactorAsync(this.Actors.Member, "KEY", "000000", null)).Error.Should()
            .BeEquivalentTo(new { Page = "EDIT_SETTINGS", Tag = "WRONG_CODE" });

        (await this.Profiles.EnableTwoFactorAsync(this.Actors.Member, "KEY", "123456", null)).Succeeded.Should().BeTrue();
        await this.users.Received(1).SetTwoFactorEnabledAsync(this.membershipUser, "KEY");
        await this.signInManager.Received(1).RefreshSignInAsync(this.membershipUser);

        this.membershipUser.TwoFactorEnabled = true;
        this.membershipUser.MobilePIN = "KEY";

        // the stored key is checked
        (await this.Profiles.DisableTwoFactorAsync(this.Actors.Member, "000000")).Succeeded.Should().BeFalse();
        (await this.Profiles.DisableTwoFactorAsync(this.Actors.Member, "123456")).Succeeded.Should().BeTrue();
        await this.users.Received(1).SetTwoFactorDisabledAsync(this.membershipUser, "KEY");
    }

    [Test]
    public async Task Signature_Rules()
    {
        this.SetSignatureRules("B,I", 20);

        (await this.Profiles.GetSignatureRulesAsync(this.Actors.MemberId, TestDatabase.BoardId)).Should()
            .Be(new SignatureRules("B,I", 20));

        this.formatMessage.BBCodeForbiddenDetector(Arg.Any<string>(), "B,I", ',').Returns("URL");

        (await this.Profiles.ValidateSignatureAsync(this.Actors.Member, this.Actors.MemberId, "[url]x[/url]")).Error
            .Should().BeEquivalentTo(new { Page = "EDIT_SIGNATURE", Tag = "SIGNATURE_BBCODE_WRONG", Args = new object[] { "URL" } });

        this.formatMessage.BBCodeForbiddenDetector(Arg.Any<string>(), "B,I", ',').Returns(string.Empty);

        (await this.Profiles.ValidateSignatureAsync(this.Actors.Member, this.Actors.MemberId, new string('a', 21))).Error
            .Should().BeEquivalentTo(new { Page = "EDIT_SIGNATURE", Tag = "SIGNATURE_MAX", Args = new object[] { 20 } });
    }

    [Test]
    public async Task Save_And_Remove_The_Signature()
    {
        this.SetSignatureRules("ALL", 100);

        (await this.Profiles.UpdateSignatureAsync(this.Actors.Member, this.Actors.MemberId, "[b]Hi[/b]")).Value.Should()
            .Be(ProfileSaveState.Saved);
        this.SavedSignature().Should().Be("[b]Hi[/b]");

        (await this.Profiles.UpdateSignatureAsync(this.Actors.Member, this.Actors.MemberId, string.Empty)).Succeeded
            .Should().BeTrue();
        this.SavedSignature().Should().BeNull();

        this.Board.BoardSettings.AllowSignatures = false;

        (await this.Profiles.UpdateSignatureAsync(this.Actors.Member, this.Actors.MemberId, "x")).Failure.Should()
            .Be(ServiceFailure.AccessDenied);
        (await this.Profiles.UpdateSignatureAsync(this.Actors.Admin, this.Actors.AdminId, "x")).Succeeded.Should()
            .BeTrue();
    }

    [Test]
    public async Task Block_Options_Of_Turned_Off_Features_Keep_Their_Value()
    {
        this.Board.BoardSettings.AllowPrivateMessages = true;
        this.Board.BoardSettings.AllowEmailSending = false;

        (await this.Profiles.UpdateBlockOptionsAsync(this.Actors.Member, this.Actors.MemberId, true, true, false))
            .Succeeded.Should().BeTrue();

        using var db = this.Database.Open();

        var block = db.SingleById<User>(this.Actors.MemberId).Block;

        block.BlockPMs.Should().BeTrue();
        block.BlockEmails.Should().BeFalse();
    }

    [Test]
    public async Task Avatars()
    {
        this.Board.BoardSettings.AvatarGallery = false;

        (await this.Profiles.SetGalleryAvatarAsync(this.Actors.Member, this.Actors.MemberId, "/avatars/x.png")).Value
            .Should().BeFalse();

        (await this.Profiles.DeleteAvatarAsync(this.Actors.Moderator, this.Actors.MemberId)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);
        (await this.Profiles.DeleteAvatarAsync(this.Actors.Member, this.Actors.MemberId)).Succeeded.Should().BeTrue();

        this.Board.BoardSettings.AvatarUpload = true;

        (await this.Profiles.UploadAvatarAsync(this.Actors.Member, this.Actors.MemberId, null, null, 0)).Error.Should()
            .BeEquivalentTo(new { Page = "EDIT_AVATAR", Tag = "NO_FILE" });
        (await this.Profiles.UploadAvatarAsync(this.Actors.Member, this.Actors.MemberId, new System.IO.MemoryStream([1]), "a.txt", 1))
            .Error.Should().BeEquivalentTo(new { Page = "EDIT_AVATAR", Tag = "INVALID_FILE" });

        var broken = await this.Profiles.UploadAvatarAsync(
            this.Actors.Member,
            this.Actors.MemberId,
            new System.IO.MemoryStream([1, 2, 3]),
            "a.png",
            3);

        broken.Error.Should().BeEquivalentTo(new { Page = "EDIT_AVATAR", Tag = "INVALID_FILE" });
        broken.Severity.Should().Be(MessageTypes.danger);
    }

    /// <summary>
    /// An image that is not resized is decoded a second time to save it (SKBitmap.Decode disposes a stream it
    /// reads, the upload was "a closed Stream" there).
    /// </summary>
    [Test]
    public async Task Small_Avatar_Is_Saved()
    {
        this.Board.BoardSettings.AvatarUpload = true;
        this.Board.BoardSettings.UseFileTable = true;
        this.Board.BoardSettings.AvatarWidth = 50;
        this.Board.BoardSettings.AvatarHeight = 80;
        this.Board.BoardSettings.AvatarSize = 0;

        byte[] png;

        using (var bitmap = new SkiaSharp.SKBitmap(20, 20))
        {
            bitmap.Erase(SkiaSharp.SKColors.Red);

            using var data = bitmap.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
            png = data.ToArray();
        }

        var result = await this.Profiles.UploadAvatarAsync(
            this.Actors.Member,
            this.Actors.MemberId,
            new MemoryStream(png),
            "a.png",
            png.Length);

        result.Succeeded.Should().BeTrue();
        result.Value.ResizedFrom.Should().BeNull();

        using var db = this.Database.Open();

        var user = db.SingleById<User>(this.Actors.MemberId);

        user.AvatarImage.Should().NotBeNullOrEmpty();
        user.AvatarImageType.Should().Be("image/webp");
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // NUnit keeps the fixture instance between the tests
        this.users = Substitute.For<IAspNetUsersHelper>();
        this.spamWords = Substitute.For<ISpamWordCheck>();
        this.formatMessage = Substitute.For<IFormatMessage>();
        this.twoFactor = Substitute.For<ITwoFactorAuthService>();
        this.displayNames = Substitute.For<IUserDisplayName>();
        this.signInManager = Substitute.For<SignInManager<AspNetUsers>>(
            Substitute.For<UserManager<AspNetUsers>>(Substitute.For<IUserStore<AspNetUsers>>(), null, null, null, null, null, null, null, null),
            Substitute.For<IHttpContextAccessor>(),
            Substitute.For<IUserClaimsPrincipalFactory<AspNetUsers>>(),
            Options.Create(new IdentityOptions()),
            NullLogger<SignInManager<AspNetUsers>>.Instance,
            Substitute.For<IAuthenticationSchemeProvider>(),
            Substitute.For<IUserConfirmation<AspNetUsers>>());

        var badWords = Substitute.For<IBadWordReplace>();
        badWords.Replace(Arg.Any<string>()).Returns(c => c.Arg<string>());

        builder.RegisterInstance(this.users).As<IAspNetUsersHelper>();
        builder.RegisterInstance(this.spamWords).As<ISpamWordCheck>();
        builder.RegisterInstance(this.formatMessage).As<IFormatMessage>();
        builder.RegisterInstance(this.twoFactor).As<ITwoFactorAuthService>();
        builder.RegisterInstance(this.displayNames).As<IUserDisplayName>();
        builder.RegisterInstance(this.signInManager).As<SignInManager<AspNetUsers>>();
        builder.RegisterInstance(badWords).As<IBadWordReplace>();

        // the culture of the birthday reads the language files (none here)
        this.webRoot = Path.Combine(Path.GetTempPath(), $"yaf-profile-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(this.webRoot, "languages"));

        var environment = Substitute.For<IWebHostEnvironment>();
        environment.WebRootPath.Returns(this.webRoot);

        builder.RegisterInstance(environment).As<IWebHostEnvironment>();
        builder.RegisterType<BoardInfo>().AsSelf();
        builder.RegisterType<BoardFolders>().AsSelf();
        builder.RegisterType<UserProfileService>().As<IUserProfileService>().InstancePerLifetimeScope();
    }

    private void SetSignatureRules(string bbCodes, int characters)
    {
        using var db = this.Database.Open();

        db.UpdateOnly(() => new Rank { UsrSigBBCodes = bbCodes, UsrSigChars = characters }, r => r.ID == TestDatabase.RankId);
    }

    private string SavedSignature()
    {
        using var db = this.Database.Open();

        return db.SingleById<User>(this.Actors.MemberId).Signature;
    }
}
