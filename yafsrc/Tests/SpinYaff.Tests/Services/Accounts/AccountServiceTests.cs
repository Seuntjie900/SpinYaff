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

namespace SpinYaff.Tests.Services.Accounts;

using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Helpers;
using SpinYaff.Core.Identity;
using SpinYaff.Core.Services.Accounts;
using SpinYaff.Core.Model;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.EventProxies;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Accounts;

/// <summary>
/// <see cref="IAccountService"/>: registration, sign in, two factor code, password reset and change,
/// deleting the own account, and the host managing the accounts.
/// </summary>
[TestFixture]
public class AccountServiceTests : ServiceTestBase
{
    private const string Password = "S3cret!pass";

    private ISpamCheck spamCheck;

    private IAspNetRolesHelper roles;

    private ITwoFactorAuthService twoFactor;

    private SignInManager<AspNetUsers> signInManager;

    private IAccountService Accounts => this.Resolve<IAccountService>();

    private IAspNetUsersHelper Users => this.Resolve<IAspNetUsersHelper>();

    [SetUp]
    public void SetUp()
    {
        // the application id of the new identity users
        this.Board.BoardSettings.Registry["ApplicationId"] = Guid.NewGuid().ToString();

        // the substitute of the sign in manager (created on the first use)
        this.Resolve<SignInManager<AspNetUsers>>();
    }

    [Test]
    public async Task Register_Creates_The_Account_And_Sends_The_Verification_Mail()
    {
        var result = await this.RegisterAsync("newbie");

        result.Succeeded.Should().BeTrue();
        result.Value.State.Should().Be(RegistrationState.VerificationSent);
        result.Value.User.Email.Should().Be("newbie@example.com");
        result.Value.User.IsApproved.Should().BeFalse();

        (await this.Users.GetUserByNameAsync("newbie")).Should().NotBeNull();
        await this.Board.Notifications.Received(1)
            .SendVerificationEmailAsync(Arg.Any<AspNetUsers>(), "newbie@example.com", result.Value.UserId);
        this.Board.Events.OfType<UserRegisteredEvent>().Should().ContainSingle(e => e.UserId == result.Value.UserId);
    }

    [Test]
    public async Task Register_Rejects_Bad_And_Short_Names()
    {
        (await this.RegisterAsync("bad;name")).Error.Should().BeEquivalentTo(new { Page = "REGISTER", Tag = "BAD_USERNAME" });

        this.Board.BoardSettings.DisplayNameMinLength = 5;

        var tooShort = await this.RegisterAsync("abc");

        tooShort.Error.Should().BeEquivalentTo(new { Page = "REGISTER", Tag = "USERNAME_TOOSMALL", Args = new object[] { 5 } });
        tooShort.Severity.Should().Be(MessageTypes.danger);

        (await this.Users.GetUserByNameAsync("abc")).Should().BeNull();
    }

    [Test]
    public async Task A_Spam_Bot_Is_Rejected_Or_Waits_For_Approval()
    {
        this.spamCheck.CheckUserForSpamBotAsync(default, default, default).ReturnsForAnyArgs(("listed", true));

        this.Board.BoardSettings.BotHandlingOnRegister = 2;

        (await this.RegisterAsync("botone")).Error.Tag.Should().Be("BOT_MESSAGE");
        (await this.Users.GetUserByNameAsync("botone")).Should().BeNull();

        this.Board.BoardSettings.BotHandlingOnRegister = 1;

        var waiting = await this.RegisterAsync("bottwo");

        waiting.Value.State.Should().Be(RegistrationState.WaitsForApproval);
        await this.Board.Notifications.Received(1).SendSpamBotNotificationToAdminsAsync(Arg.Any<AspNetUsers>(), waiting.Value.UserId);
        await this.Board.Notifications.DidNotReceiveWithAnyArgs().SendVerificationEmailAsync(default, default, default);
    }

    [Test]
    public async Task A_Failed_Verification_Mail_Keeps_The_Account()
    {
        this.Board.Notifications.SendVerificationEmailAsync(default, default, default)
            .ThrowsAsyncForAnyArgs(new InvalidOperationException("smtp down"));

        var result = await this.RegisterAsync("nomail");

        result.Value.State.Should().Be(RegistrationState.MailFailed);
        result.Value.MailError.Should().Be("smtp down");
        (await this.Users.GetUserByNameAsync("nomail")).Should().NotBeNull();
    }

    [Test]
    public async Task Disabled_Registrations_Only_Allow_Admins()
    {
        this.Board.BoardSettings.DisableRegistrations = true;

        (await this.RegisterAsync("blocked")).Failure.Should().Be(ServiceFailure.AccessDenied);
        (await this.Users.GetUserByNameAsync("blocked")).Should().BeNull();

        (await this.AdminRegisterAsync("byadmin", approve: true)).Succeeded.Should().BeTrue();
    }

    [Test]
    public async Task Admin_Registration_Approves_Or_Sends_The_Verification_Mail()
    {
        var approved = await this.AdminRegisterAsync("approved", approve: true);

        approved.Value.State.Should().Be(RegistrationState.Approved);
        (await this.Users.GetUserByNameAsync("approved")).IsApproved.Should().BeTrue();

        var pending = await this.AdminRegisterAsync("pending", approve: false);

        pending.Value.State.Should().Be(RegistrationState.VerificationSent);
        (await this.Users.GetUserByNameAsync("pending")).IsApproved.Should().BeFalse();
        await this.Board.Notifications.Received(1)
            .SendVerificationEmailAsync(Arg.Any<AspNetUsers>(), "pending@example.com", pending.Value.UserId, "pending");
        await this.Board.Notifications.DidNotReceive()
            .SendVerificationEmailAsync(Arg.Any<AspNetUsers>(), "approved@example.com", Arg.Any<int>(), Arg.Any<string>());
    }

    [Test]
    public async Task Admin_Registration_Rejects_Duplicate_Names_And_Invalid_EMails()
    {
        await this.AdminRegisterAsync("first", approve: true);

        (await this.Accounts.RegisterAsync(
             this.Actors.Admin,
             new RegisterCommand("first", "second@example.com", Password),
             new RegistrationOptions { CreatedByAdmin = true })).Error.Tag.Should().Be("MSG_NAME_EXISTS");

        (await this.Accounts.RegisterAsync(
             this.Actors.Admin,
             new RegisterCommand("third", "not an address", Password),
             new RegistrationOptions { CreatedByAdmin = true })).Error.Should()
            .BeEquivalentTo(new { Page = "ADMIN_REGUSER", Tag = "MSG_INVALID_MAIL" });
    }

    [Test]
    public async Task Host_Managed_Accounts_Block_The_Account_Management()
    {
        var user = await this.AddUserAsync("hosted");
        var actor = this.Actors.Member;

        this.Board.Configuration.HostManagesAccounts = true;

        (await this.AdminRegisterAsync("admins", approve: true)).Failure.Should().Be(ServiceFailure.AccessDenied);
        (await this.Accounts.ConfirmEmailAsync(actor, "key")).Failure.Should().Be(ServiceFailure.AccessDenied);
        (await this.Accounts.VerifyTwoFactorAsync(user.Id, "123456", false)).Failure.Should().Be(ServiceFailure.AccessDenied);
        (await this.Accounts.SendPasswordResetAsync(actor, "hosted")).Failure.Should().Be(ServiceFailure.AccessDenied);
        (await this.Accounts.ResetPasswordAsync(user.Email, "token", Password)).Failure.Should().Be(ServiceFailure.AccessDenied);
        (await this.Accounts.ChangePasswordAsync(actor, Password, "N3w!pass")).Failure.Should().Be(ServiceFailure.AccessDenied);
        (await this.Accounts.DeleteAccountAsync(actor, Password, DeleteAccountMode.Delete)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);
        await this.Board.Notifications.DidNotReceiveWithAnyArgs().SendPasswordResetAsync(default, default);

        // the host redirects the login and the register page
        (await this.RegisterAsync("selfservice")).Succeeded.Should().BeTrue();
        (await this.Accounts.SignInAsync(this.Actors.Guest, "hosted", Password, false)).Succeeded.Should().BeTrue();
    }

    [Test]
    public async Task Sign_In_Checks_The_Password_And_Locks_Out()
    {
        await this.AddUserAsync("alice");

        (await this.Accounts.SignInAsync(this.Actors.Guest, "nobody", Password, false)).Error.Tag.Should().Be("PASSWORD_ERROR");
        (await this.Accounts.SignInAsync(this.Actors.Guest, "alice", "wrong", false)).Error.Tag.Should().Be("PASSWORD_ERROR");

        var signedIn = await this.Accounts.SignInAsync(this.Actors.Guest, " alice ", Password, true);

        signedIn.Value.State.Should().Be(SignInState.SignedIn);
        await this.signInManager.Received(1).SignInAsync(Arg.Is<AspNetUsers>(u => u.UserName == "alice"), Arg.Any<AuthenticationProperties>());
        this.Board.Events.OfType<UserSignedInEvent>().Should().ContainSingle(e => e.UserName == "alice");

        for (var i = 0; i < 9; i++)
        {
            (await this.Accounts.SignInAsync(this.Actors.Guest, "alice", "wrong", false)).Error.Tag.Should().Be("PASSWORD_ERROR");
        }

        (await this.Accounts.SignInAsync(this.Actors.Guest, "alice", "wrong", false)).Error.Tag.Should().Be("ERROR_LOCKEDOUT");
        (await this.Accounts.SignInAsync(this.Actors.Guest, "alice", Password, false)).Error.Tag.Should().Be("ERROR_LOCKEDOUT");
    }

    [Test]
    public async Task Sign_In_Of_Unapproved_And_Two_Factor_Accounts()
    {
        await this.AddUserAsync("unapproved", u => u.IsApproved = false);
        this.Database.AddUser("unapproved", u => u.ProviderUserKey = "unapproved-key");
        await this.AddUserAsync("twofactor", u => u.TwoFactorEnabled = true);

        (await this.Accounts.SignInAsync(this.Actors.Guest, "unapproved", "wrong", false)).Error.Tag.Should().Be("PASSWORD_ERROR");
        (await this.Accounts.SignInAsync(this.Actors.Guest, "unapproved", Password, false)).Value.State.Should()
            .Be(SignInState.NotApproved);
        (await this.Accounts.SignInAsync(this.Actors.Guest, "twofactor", Password, false)).Value.State.Should()
            .Be(SignInState.TwoFactorRequired);

        await this.signInManager.DidNotReceiveWithAnyArgs().SignInAsync(default, default(AuthenticationProperties));
    }

    [Test]
    public async Task Two_Factor_Code()
    {
        var user = await this.AddUserAsync("coded", u => u.TwoFactorEnabled = true);

        this.twoFactor.ValidatePin(Arg.Any<string>(), "111111").Returns(true);

        (await this.Accounts.VerifyTwoFactorAsync("unknown", "111111", false)).Failure.Should().Be(ServiceFailure.NotFound);
        (await this.Accounts.VerifyTwoFactorAsync(user.Id, "222222", false)).Error.Should()
            .BeEquivalentTo(new { Page = "EDIT_SETTINGS", Tag = "WRONG_CODE" });
        (await this.Accounts.VerifyTwoFactorAsync(user.Id, " 111111 ", true)).Succeeded.Should().BeTrue();

        (await this.Users.GetUserAsync(user.Id)).AccessFailedCount.Should().Be(0, "the sign in resets the failed attempts");
    }

    [Test]
    public async Task An_Invalid_Verification_Key_Fails()
    {
        (await this.Accounts.ConfirmEmailAsync(this.Actors.Guest, "no-such-key")).Error.Should()
            .BeEquivalentTo(new { Page = "APPROVE", Tag = "email_verify_failed" });
    }

    [Test]
    public async Task Password_Reset_Mails_Are_Limited()
    {
        await this.AddUserAsync("forgetful");

        for (var i = 0; i < 5; i++)
        {
            (await this.Accounts.SendPasswordResetAsync(this.Actors.Guest, i % 2 == 0 ? "forgetful" : "forgetful@example.com"))
                .Succeeded.Should().BeTrue();
        }

        (await this.Accounts.SendPasswordResetAsync(this.Actors.Guest, "nobody")).Succeeded.Should().BeTrue();

        await this.Board.Notifications.ReceivedWithAnyArgs(3).SendPasswordResetAsync(default, default);
    }

    [Test]
    public async Task Reset_Password_With_The_Token()
    {
        var user = await this.AddUserAsync("resetter");
        var token = await this.Users.GeneratePasswordResetTokenAsync(user);

        (await this.Accounts.ResetPasswordAsync("nobody@example.com", token, "N3w!pass")).Error.Tag.Should()
            .Be("USERNAME_FAILURE");

        var wrongToken = await this.Accounts.ResetPasswordAsync(user.Email, "wrong", "N3w!pass");

        wrongToken.Error.Page.Should().BeNull("the error of ASP.NET Identity is shown as it is");
        wrongToken.Error.Tag.Should().NotBeNullOrEmpty();

        (await this.Accounts.ResetPasswordAsync(user.Email, token, "N3w!pass")).Value.State.Should().Be(SignInState.SignedIn);
        (await this.Accounts.SignInAsync(this.Actors.Guest, "resetter", "N3w!pass", false)).Succeeded.Should().BeTrue();
    }

    [Test]
    public async Task Change_Password_Of_The_Actor()
    {
        var (actor, _) = await this.AddMemberAsync("changer");

        var wrong = await this.Accounts.ChangePasswordAsync(actor, "wrong", "N3w!pass");

        wrong.Succeeded.Should().BeFalse();
        wrong.Error.Page.Should().BeNull();

        (await this.Accounts.ChangePasswordAsync(actor, Password, "N3w!pass")).Succeeded.Should().BeTrue();
        await this.signInManager.Received(1).RefreshSignInAsync(Arg.Is<AspNetUsers>(u => u.UserName == "changer"));
        (await this.Accounts.ChangePasswordAsync(this.Actors.Guest, Password, "N3w!pass")).Failure.Should()
            .Be(ServiceFailure.AccessDenied);
    }

    [Test]
    public async Task Delete_The_Own_Account()
    {
        var (actor, userId) = await this.AddMemberAsync("leaver");

        (await this.Accounts.DeleteAccountAsync(actor, "wrong", DeleteAccountMode.Delete)).Error.Should()
            .BeEquivalentTo(new { Page = "EDIT_PROFILE", Tag = "WRONG_PASSWORD" });
        (await this.Accounts.DeleteAccountAsync(this.Actors.HostAdmin, Password, DeleteAccountMode.Delete)).Failure.Should()
            .Be(ServiceFailure.AccessDenied);

        (await this.Accounts.DeleteAccountAsync(actor, Password, DeleteAccountMode.Delete)).Succeeded.Should().BeTrue();

        (await this.Users.GetUserByNameAsync("leaver")).IsApproved.Should().BeFalse();
        (await this.Board.Current.GetRepository<User>().GetByIdAsync(userId)).UserFlags.IsDeleted.Should().BeTrue();
        await this.signInManager.Received().SignOutAsync();
        this.Board.Events.OfType<UserDeletedEvent>().Should().ContainSingle(e => e.UserId == userId);
        this.Board.Events.OfType<UserLogoutEvent>().Should().ContainSingle(e => e.UserId == userId);
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        // NUnit keeps the fixture instance between the tests
        this.signInManager = null;
        this.spamCheck = Substitute.For<ISpamCheck>();
        this.spamCheck.CheckUserForSpamBotAsync(default, default, default).ReturnsForAnyArgs((null, false));
        this.twoFactor = Substitute.For<ITwoFactorAuthService>();
        this.roles = Substitute.For<IAspNetRolesHelper>();

        // the forum user of the new account (the roles helper creates it)
        this.roles.CreateForumUserAsync(Arg.Any<AspNetUsers>(), Arg.Any<int>())
            .Returns(c => (int?)this.Database.AddUser(c.Arg<AspNetUsers>().UserName, u => u.ProviderUserKey = c.Arg<AspNetUsers>().Id));
        this.roles.CreateForumUserAsync(Arg.Any<AspNetUsers>(), Arg.Any<string>(), Arg.Any<int>())
            .Returns(c => (int?)this.Database.AddUser(c.Arg<AspNetUsers>().UserName, u => u.ProviderUserKey = c.Arg<AspNetUsers>().Id));

        var badWords = Substitute.For<IBadWordReplace>();
        badWords.ReplaceItems.Returns([]);

        builder.RegisterInstance(this.spamCheck).As<ISpamCheck>();
        builder.RegisterInstance(this.twoFactor).As<ITwoFactorAuthService>();
        builder.RegisterInstance(this.roles).As<IAspNetRolesHelper>();
        builder.RegisterInstance(badWords).As<IBadWordReplace>();
        builder.RegisterInstance(new MemoryCache(new MemoryCacheOptions())).As<IMemoryCache>();
        builder.RegisterType<AccountService>().As<IAccountService>().InstancePerLifetimeScope();
        builder.RegisterType<AspNetUsersHelper>().As<IAspNetUsersHelper>();
        builder.Register(
            c =>
            {
                var manager = new AspNetUsersManager(
                    new UserStore(c.Resolve<IServiceLocator>()),
                    Options.Create(new IdentityOptions()),
                    new PasswordHasher<AspNetUsers>(),
                    [],
                    [],
                    new UpperInvariantLookupNormalizer(),
                    new IdentityErrorDescriber(),
                    null,
                    NullLogger<AspNetUsersManager>.Instance);

                manager.RegisterTokenProvider(
                    TokenOptions.DefaultProvider,
                    new DataProtectorTokenProvider<AspNetUsers>(
                        new EphemeralDataProtectionProvider(),
                        Options.Create(new DataProtectionTokenProviderOptions()),
                        NullLogger<DataProtectorTokenProvider<AspNetUsers>>.Instance));

                return manager;
            }).AsSelf().SingleInstance();
        builder.Register(
            c => this.signInManager ??= Substitute.For<SignInManager<AspNetUsers>>(
                     c.Resolve<AspNetUsersManager>(),
                     Substitute.For<IHttpContextAccessor>(),
                     Substitute.For<IUserClaimsPrincipalFactory<AspNetUsers>>(),
                     Options.Create(new IdentityOptions()),
                     NullLogger<SignInManager<AspNetUsers>>.Instance,
                     Substitute.For<IAuthenticationSchemeProvider>(),
                     Substitute.For<IUserConfirmation<AspNetUsers>>())).AsSelf();
    }

    private Task<ServiceResult<RegistrationOutcome>> RegisterAsync(string name)
    {
        return this.Accounts.RegisterAsync(this.Actors.Guest, new RegisterCommand(name, $" {name}@example.com ", Password));
    }

    private Task<ServiceResult<RegistrationOutcome>> AdminRegisterAsync(string name, bool approve)
    {
        return this.Accounts.RegisterAsync(
            this.Actors.Admin,
            new RegisterCommand(name, $"{name}@example.com", Password),
            new RegistrationOptions { CreatedByAdmin = true, Approve = approve });
    }

    private async Task<AspNetUsers> AddUserAsync(string name, Action<AspNetUsers> configure = null)
    {
        var user = new AspNetUsers
                   {
                       Id = $"{name}-key",
                       UserName = name,
                       LoweredUserName = name,
                       Email = $"{name}@example.com",
                       LoweredEmail = $"{name}@example.com",
                       ApplicationId = this.Board.BoardSettings.ApplicationId,
                       IsApproved = true,
                       CreateDate = DateTime.UtcNow
                   };

        configure?.Invoke(user);

        (await this.Users.CreateUserAsync(user, Password)).Succeeded.Should().BeTrue();

        return await this.Users.GetUserAsync(user.Id);
    }

    /// <summary>
    /// A member with an identity user (the forum user links to it).
    /// </summary>
    private async Task<(IForumActor Actor, int UserId)> AddMemberAsync(string name)
    {
        await this.AddUserAsync(name);

        var userId = this.Database.AddUser(name, u => u.ProviderUserKey = $"{name}-key");

        return (this.Resolve<IForumActorFactory>().ForUser(userId), userId);
    }
}
