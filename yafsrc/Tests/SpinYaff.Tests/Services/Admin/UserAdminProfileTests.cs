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

namespace SpinYaff.Tests.Services.Admin;

using System.IO;
using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;

using NSubstitute;


using SpinYaff.Core.Services;
using SpinYaff.Core.Services.Admin;
using SpinYaff.Core.Services.Profiles;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.InputModels;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Admin;
using SpinYaff.Types.Objects.Commands.Profiles;

/// <summary>
/// <see cref="IUserAdminService"/>: the signature, settings and profile tabs of the user editor.
/// </summary>
[TestFixture]
public class UserAdminProfileTests : ServiceTestBase
{
    private IAspNetUsersHelper users;

    private ISpamWordCheck spamWords;

    private IFormatMessage formatMessage;

    private AspNetUsers membershipUser;

    private string webRoot;

    private IUserAdminService Admin => this.Resolve<IUserAdminService>();

    [SetUp]
    public void SetUp()
    {
        this.users.ClearReceivedCalls();
        this.spamWords.ClearReceivedCalls();

        this.membershipUser = new AspNetUsers { Id = "member-key", UserName = "Member", Email = "member@example.com" };

        this.users.GetBoardUserAsync(Arg.Any<int>(), Arg.Any<int?>(), Arg.Any<bool>())
            .Returns(c => this.BoardUser(c.ArgAt<int>(0)));
        this.users.GetMembershipUserByIdAsync(Arg.Any<int>()).Returns(this.membershipUser);
        this.users.UpdateUserAsync(Arg.Any<AspNetUsers>()).Returns(IdentityResult.Success);
        this.formatMessage.BBCodeForbiddenDetector(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<char>())
            .Returns(c => c.ArgAt<string>(0).Contains("[url]") ? "URL" : string.Empty);

        this.Board.BoardSettings.EnableDisplayName = false;
    }

    [TearDown]
    public void TearDown()
    {
        Directory.Delete(this.webRoot, true);
    }

    [Test]
    public async Task Signature_Of_An_Opened_User()
    {
        this.SetSignatureRules("B", 20);

        (await this.Admin.UpdateSignatureAsync(this.Actors.Admin, this.Actors.MemberId, "Hi")).Failure.Should()
            .Be(ServiceFailure.NotFound);

        await this.Admin.OpenUserAsync(this.Actors.Admin, this.Actors.MemberId);

        // the rules of the user and the texts of the user editor
        (await this.Admin.ValidateSignatureAsync(this.Actors.Admin, this.Actors.MemberId, "[url]x[/url]")).Error.Should()
            .BeEquivalentTo(new { Page = "ADMIN_EDITUSER", Tag = "SIGNATURE_BBCODE_WRONG" });
        (await this.Admin.UpdateSignatureAsync(this.Actors.Admin, this.Actors.MemberId, new string('a', 21))).Error
            .Should().BeEquivalentTo(new { Page = "ADMIN_EDITUSER", Tag = "SIGNATURE_MAX" });
        this.SavedSignature().Should().BeNull();

        // an empty preview is valid (it failed before)
        (await this.Admin.ValidateSignatureAsync(this.Actors.Admin, this.Actors.MemberId, null)).Succeeded.Should()
            .BeTrue();

        (await this.Admin.UpdateSignatureAsync(this.Actors.Admin, this.Actors.MemberId, "[b]Hi[/b]")).Succeeded.Should()
            .BeTrue();
        this.SavedSignature().Should().Be("[b]Hi[/b]");

        (await this.Admin.UpdateSignatureAsync(this.Actors.Admin, this.Actors.MemberId, null)).Succeeded.Should()
            .BeTrue();
        this.SavedSignature().Should().BeNull();
        this.Board.Events.OfType<UpdateUserEvent>().Should().Contain(e => e.UserId == this.Actors.MemberId);
    }

    [Test]
    public async Task Settings_Of_An_Opened_User()
    {
        this.Board.BoardSettings.AllowEmailChange = true;
        this.Board.BoardSettings.EnableAchievements = true;

        await this.Admin.OpenUserAsync(this.Actors.Admin, this.Actors.MemberId);

        var email = this.User(this.Actors.MemberId).Email;

        (await this.Admin.UpdateSettingsAsync(
             this.Actors.Admin,
             this.Actors.MemberId,
             new AdminUserSettingsCommand("no mail", "UTC", null, null, false, true, true, 10))).Error.Should()
            .BeEquivalentTo(new { Page = "EDIT_PROFILE", Tag = "BAD_EMAIL" });

        var result = await this.Admin.UpdateSettingsAsync(
            this.Actors.Admin,
            this.Actors.MemberId,
            new AdminUserSettingsCommand(email, "UTC", null, "xx-XX", true, false, false, 15));

        result.Succeeded.Should().BeTrue();
        await this.users.DidNotReceive().UpdateEmailAsync(Arg.Any<AspNetUsers>(), Arg.Any<string>());

        // an unknown culture is not saved
        var user = this.User(this.Actors.MemberId);
        user.PageSize.Should().Be(15);
        user.Culture.Should().BeNull();
        user.UserFlags.IsAchievementPopupDisabled.Should().BeTrue();
        user.UserFlags.IsActiveExcluded.Should().BeTrue();
    }

    [Test]
    public async Task Profile_Of_An_Opened_User_Has_The_Texts_Of_The_User_Editor()
    {
        this.Board.BoardSettings.EnableDisplayName = true;
        this.Board.BoardSettings.AllowDisplayNameModification = true;

        (await this.Admin.UpdateProfileAsync(this.Actors.Admin, this.Actors.MemberId, new EditProfileInputModel()))
            .Failure.Should().Be(ServiceFailure.NotFound);

        await this.Admin.OpenUserAsync(this.Actors.Admin, this.Actors.MemberId);

        (await this.Admin.UpdateProfileAsync(
             this.Actors.Admin,
             this.Actors.MemberId,
             new EditProfileInputModel { DisplayName = string.Empty })).Error.Should()
            .BeEquivalentTo(new { Page = "ADMIN_EDITUSER", Tag = "USERNAME_TOOSMALL" });
    }

    [Test]
    public async Task Profile_Of_An_Opened_User_Has_No_Spam_Check_And_No_Required_Fields()
    {
        this.Board.BoardSettings.IgnoreSpamWordCheckPostCount = 10;
        this.Board.BoardSettings.BotHandlingOnRegister = 2;
        this.spamWords.CheckForSpamWord(Arg.Any<string>(), out Arg.Any<string>()).Returns(true);

        using (var db = this.Database.Open())
        {
            db.Insert(
                new ProfileDefinition
                {
                    BoardID = TestDatabase.BoardId, Name = "Town", DataType = "Text", Required = true, DefaultValue = string.Empty
                });
        }

        // the own profile of the admin, in the user editor
        await this.Admin.OpenUserAsync(this.Actors.Admin, this.Actors.AdminId);

        var result = await this.Admin.UpdateProfileAsync(
            this.Actors.Admin,
            this.Actors.AdminId,
            new EditProfileInputModel { HomePage = "https://spam.example.com", Interests = "Chess" });

        result.Value.Should().Be(ProfileSaveState.Saved);
        await this.users.DidNotReceive().DeleteAndBanUserAsync(Arg.Any<User>(), Arg.Any<AspNetUsers>(), Arg.Any<string>());
        this.membershipUser.Profile_Interests.Should().Be("Chess");
    }

    [Test]
    public async Task Avatar_Of_An_Opened_User()
    {
        this.Board.BoardSettings.AvatarGallery = false;
        this.Board.BoardSettings.AvatarUpload = false;

        (await this.Admin.DeleteAvatarAsync(this.Actors.Admin, this.Actors.MemberId)).Failure.Should()
            .Be(ServiceFailure.NotFound);

        await this.Admin.OpenUserAsync(this.Actors.Admin, this.Actors.MemberId);

        using (var db = this.Database.Open())
        {
            db.UpdateOnly(() => new User { Avatar = "/avatars/a.png" }, u => u.ID == this.Actors.MemberId);
        }

        // only images of the gallery, the upload only when it is turned on
        (await this.Admin.SetGalleryAvatarAsync(this.Actors.Admin, this.Actors.MemberId, "/avatars/b.png")).Value
            .Should().BeFalse();
        (await this.Admin.UploadAvatarAsync(this.Actors.Admin, this.Actors.MemberId, new MemoryStream([1]), "a.png", 1))
            .Failure.Should().Be(ServiceFailure.AccessDenied);
        this.User(this.Actors.MemberId).Avatar.Should().Be("/avatars/a.png");

        (await this.Admin.DeleteAvatarAsync(this.Actors.Admin, this.Actors.MemberId)).Succeeded.Should().BeTrue();
        this.User(this.Actors.MemberId).Avatar.Should().BeNull();
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // NUnit keeps the fixture instance between the tests
        this.users = Substitute.For<IAspNetUsersHelper>();
        this.spamWords = Substitute.For<ISpamWordCheck>();
        this.formatMessage = Substitute.For<IFormatMessage>();

        var badWords = Substitute.For<IBadWordReplace>();
        badWords.Replace(Arg.Any<string>()).Returns(c => c.Arg<string>());

        builder.RegisterInstance(this.users).As<IAspNetUsersHelper>();
        builder.RegisterInstance(Substitute.For<IAspNetRolesHelper>()).As<IAspNetRolesHelper>();
        builder.RegisterInstance(Substitute.For<ISendNotification>()).As<ISendNotification>();
        builder.RegisterInstance(Substitute.For<IUserDisplayName>()).As<IUserDisplayName>();
        builder.RegisterInstance(this.spamWords).As<ISpamWordCheck>();
        builder.RegisterInstance(this.formatMessage).As<IFormatMessage>();
        builder.RegisterInstance(badWords).As<IBadWordReplace>();

        // the culture of the birthday reads the language files (none here)
        this.webRoot = Path.Combine(Path.GetTempPath(), $"yaf-admin-profile-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(this.webRoot, "languages"));

        var environment = Substitute.For<IWebHostEnvironment>();
        environment.WebRootPath.Returns(this.webRoot);

        builder.RegisterInstance(environment).As<IWebHostEnvironment>();
        builder.RegisterType<BoardInfo>().AsSelf();
        builder.RegisterType<BoardFolders>().AsSelf();
        builder.RegisterType<UserProfileService>().As<IUserProfileService>().InstancePerLifetimeScope();
        builder.RegisterType<UserAdminService>().As<IUserAdminService>().InstancePerLifetimeScope();
    }

    private Tuple<User, AspNetUsers, Rank, VAccess> BoardUser(int userId)
    {
        var user = this.User(userId);

        if (user is null)
        {
            return null;
        }

        var isAdmin = userId == this.Actors.AdminId || userId == this.Actors.HostAdminId ? 1 : 0;

        return Tuple.Create(user, this.membershipUser, new Rank(), new VAccess { IsAdmin = isAdmin });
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

    private User User(int userId)
    {
        using var db = this.Database.Open();

        return db.SingleById<User>(userId);
    }
}
