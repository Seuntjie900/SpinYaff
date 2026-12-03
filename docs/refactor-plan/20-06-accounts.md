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

## Implementation notes

### Done

- Before this part, `f3aa036a6` fixed an existing bug as its own change: the register page's POST was not
  refused when registrations were disabled (the page is an account page, `ForumPage` returned before its
  check). `RegisterAsync` refuses it too.
- `IAccountService` (`YAFNET.Types/Interfaces/Services/Accounts/`), `AccountService` (partial,
  `YAFNET.Core/Services/Accounts/`), commands and outcomes in `YAFNET.Types/Objects/Commands/Accounts/`.
- API compared with the plan:
  - Every call that needs the board or the current user takes an `IForumActor` (the plan's `IRequestInfo`
    became the actor's ip address): `RegisterAsync(actor, command, options)`, `ConfirmEmailAsync(actor, key)`,
    `SignInAsync(actor, userName, password, rememberMe)`, `SendPasswordResetAsync(actor, nameOrEmail)`,
    `ChangePasswordAsync(actor, …)`, `DeleteAccountAsync(actor, currentPassword, mode)`, `SignOutAsync(actor)`.
  - `VerifyTwoFactorAsync(userId, code, rememberMe)`: the user who waits for the code and the "remember me"
    choice stay in the session, the pages keep them (the service has no session state).
  - Added `ResendVerificationAsync(email)` (login page) and `GetRegistrationProfileFieldsAsync(actor)`.
  - `RegisterCommand(UserName, Email, Password, DisplayName, CustomProfile)`; no time zone or "accepted terms"
    (the pages do not have them). `RegistrationOptions { CreatedByAdmin, Approve }`: the admin page keeps its own
    checks (no display name, custom profile or spam check; valid and unused name/e-mail, its messages and
    `danger`), so the plan's `AutoApprove/SkipSpamCheck/AdditionalRoles/SendWelcomeMail` were not needed.
  - Outcomes: `RegistrationOutcome(UserId, User, State, MailError)` with `VerificationSent / MailFailed /
    WaitsForApproval / Approved`; `SignInOutcome(State, User)` with `SignedIn / TwoFactorRequired / NotApproved /
    Deleted / NotSignedIn`; `EmailConfirmation(EmailChanged)`; `DeleteAccountMode { Suspend, Delete }`.
- Errors keep the pages' localization pages, tags and message types. Errors of ASP.NET Identity are shown as
  they are: new `ServiceResult.FailText(text)` (a `ServiceError` without page; `GetErrorText` returns the text).
  `AccountErrors.CreateFailed` (the forum user could not be created) makes the pages show the failure info page.
- `HostManagesAccounts`: the same list as `ForumPage` — admin registration, e-mail confirmation, two factor
  code, password reset, change password and delete account are `AccessDenied`; the self registration, sign in
  and sign out stay available (the host redirects those pages). No `COMMON.HOST_MANAGES_ACCOUNTS` text exists,
  so `AccessDenied` (what the pages show already).
- Events: new `UserRegisteredEvent(userId)`, `UserApprovedEvent(userId)`, `UserSignedInEvent(userName)` (the
  forum user id is not known in the request of the sign in) and `UserDeletedEvent(userId)`
  (`YAFNET.Types/EventProxies/AccountEvents.cs`). The existing events (`NewUserRegisteredEvent`,
  `UserLogoutEvent`, `SuccessfulUserLoginEvent` from `AspNetUsersHelper.SignInAsync`) are raised as before.
- Pages converted: Account/Register, Login, Approve, Authorize, Logout, ForgotPassword, ResetPassword,
  Profile/ChangePassword, DeleteAccount, Admin/RegisterUser. Input checks of the forms (model state, the
  password confirmation, the admin page's required fields) stay in the pages. Register, Login, Approve,
  ForgotPassword and DeleteAccount left the allow-list (87 pages remain).
- Small differences (not visible to users):
  - The event log entries keep their texts and sources. The suspend entry keeps the source
    `YAF.Pages.Profile.DeleteAccountModel`; the logger category is now `AccountService`.
  - Delete account: an option other than the form's "suspend"/"delete" (only a crafted post) now shows the
    page again; before, the user was only signed out.
  - Approve: an empty key fails with "email_verify_failed" without a database call.
- `IAspNetUsersHelper`/`IAspNetRolesHelper` stay the low-level layer (`SignInAsync` still returns the redirect;
  the service ignores it and the pages redirect).
- Tests: `Tests/YAFNET.Tests/Services/Accounts/AccountServiceTests.cs` (16): registration, bad/short names,
  spam bot reject/approval, failed verification mail, disabled registrations, admin approve on/off, duplicate
  name and invalid e-mail, host-managed accounts, sign in and lockout, unapproved and two factor accounts, the
  two factor code, invalid verification key, the password reset limit, reset with the token, change password,
  deleting the own account.
