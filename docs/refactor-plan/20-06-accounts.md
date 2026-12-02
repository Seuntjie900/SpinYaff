# 20-06 – Account service

**Priority: high.** On a website built on the forum, accounts are created and managed by the
forum. Custom pages (for example a sign-up embedded in a landing page, or an "approve
membership" step) need these operations without copying the page logic.

## Source

| Page | Logic |
|---|---|
| `Account/Register.cshtml.cs` (482) | validation (banned names/e-mails/IPs, spam check, BotScout/StopForumSpam), create `AspNetUsers` + `User`, roles, e-mail verification vs auto-approve, welcome mail, admin notification, custom profile fields |
| `Account/Login.cshtml.cs` | sign-in, lockout, 2FA, unapproved handling, `LastVisit` |
| `Account/Approve.cshtml.cs` | verify e-mail hash (`CheckEmail`), approve, welcome |
| `Account/ForgotPassword.cshtml.cs`, `ResetPassword.cshtml.cs` | token and mail |
| `Account/Authorize.cshtml.cs` | 2FA verification |
| `Account/Logout.cshtml.cs` | sign-out + events (`RemoveDeviceSubscriptionOnLogout`) |
| `Profile/ChangePassword.cshtml.cs`, `Profile/DeleteAccount.cshtml.cs` | |
| `YAFNET.Core/Helpers/AspNetUsersHelper.cs`, `AspNetRolesHelper.cs` | already service-like (`IAspNetUsersHelper`). Keep them as the low-level layer |
| `Admin/RegisterUser.cshtml.cs` | admin creates a user (shares logic with Register) |

Note: `BoardConfiguration.HostManagesAccounts` disables these pages when a host application
owns the accounts (`ForumPage.OnPageHandlerExecutionAsync`). The services must respect the same
flag and return `ServiceResult.Fail("COMMON","HOST_MANAGES_ACCOUNTS")`, or similar.

## API

```csharp
public record RegisterCommand(string UserName, string Email, string Password, string DisplayName,
    string TimeZone, IDictionary<int, string> CustomProfile, bool AcceptedTerms);

public interface IAccountService
{
    Task<ServiceResult<RegistrationOutcome>> RegisterAsync(RegisterCommand cmd, IRequestInfo request, RegistrationOptions options = null);
    Task<ServiceResult> ConfirmEmailAsync(string hash);
    Task<ServiceResult<SignInOutcome>> SignInAsync(string userNameOrEmail, string password, bool rememberMe, IRequestInfo request);
    Task<ServiceResult> VerifyTwoFactorAsync(string code, bool rememberMe);
    Task SignOutAsync(IForumActor actor);
    Task<ServiceResult> SendPasswordResetAsync(string email);
    Task<ServiceResult> ResetPasswordAsync(string email, string token, string newPassword);
    Task<ServiceResult> ChangePasswordAsync(IForumActor actor, string current, string next);
    Task<ServiceResult> DeleteAccountAsync(IForumActor actor, DeleteAccountMode mode);
}
// RegistrationOptions: AutoApprove, SkipSpamCheck, AdditionalRoles[], SendWelcomeMail — used by Admin/RegisterUser
```

## Steps

1. Extract the Register validation chain into `RegistrationValidator` (inside the service),
   keeping the order of checks and the localization keys.
2. `RegisterAsync`: user creation, role assignment, verification mail / auto-approve, admin
   notifications (`SendRegistrationNotificationEmailAsync`, `SendSpamBotNotificationToAdminsAsync`).
   Raise `UserRegisteredEvent(userId)` (a new event, for 40-x and custom code).
3. `Admin/RegisterUser` uses `RegisterAsync` with options.
4. Approve / forgot / reset / change password / delete.
5. Login / 2FA / logout. Keep the `SignInManager` calls in the service. Cookies are written
   through `HttpContext` by `SignInManager`, which is fine because SignInManager is request-scoped.
6. Raise `UserApprovedEvent`, `UserSignedInEvent`, `UserDeletedEvent`.

## Tests

Use the existing `Tests/YAFNET.Tests/Membership` tests as the base. Add: banned name, banned
e-mail, duplicate e-mail, auto-approve on/off, `HostManagesAccounts` blocks everything.
