# 30-09 – Sample extension and integration tests

Last part of workstream 30. It proves that the extension points work together and gives
developers a template.

## Sample: `samples/YAFNET.Sample.Extension` (Razor Class Library)

Deliberately small. Not the content feature:

- `HelloExtension : IForumExtension` with settings `{ string Greeting; bool MembersOnly; }`.
- Pages:
  - `Hello/Public`: `Audience = Everyone`, shows the greeting, uses `ITopicQueryService` to
    show the latest 5 topics of a configured forum, and uses `TopicDiscussionViewComponent`
    (20-05) for one linked topic.
  - `Hello/Members`: `Audience = Registered`, `RequiredRoles = ["Registered"]`.
  - `Hello/Admin`: `Kind = Admin`, `AdminPageAccessGrantable = true`, appears in the admin menu.
- Nav item in the main menu. Language file `english.json` embedded.
- A notification type `Hello.Greeted` (after 40-x) sent to the user when they click a button.

## Tests (`Tests/YAFNET.Tests.HostIntegration`)

`HostApplication` already hosts the forum in a test server. Add `.AddForumExtension<HelloExtension>()`
and test:

- guest → `Hello/Public` 200. Guest → `Hello/Members` redirects to login. Member → 200.
- `RequireLogin` on: guest → `Hello/Public` redirects to login.
- admin without page access → `Hello/Admin` shows the host-admin info page. With a user grant
  or group grant → 200. Host admin → 200.
- suspended user → the suspension page (pipeline rule runs for custom pages).
- nav item visible or hidden per audience. Admin menu entry is present.
- ActiveUsers shows the custom page location.
- localized title from the embedded resource. German falls back to English.
- links: `ILinkBuilder.GetLink(new PageKey("Hello/Public"))` with and without `BoardConfiguration.Area`.

## Implementation notes

1. **Sample**: `yafsrc/samples/YAFNET.Sample.Extension`, a Razor class library.
   - Assembly `Sample.HelloExtension`: not a `YAF*.dll` file name, so it only works through `AddForumExtension`.
   - `HelloExtension`: pages, navigation, embedded `Languages/english.json` and `HelloSettings`
     (`Greeting`, `MembersOnly`). `InstallAsync` stores the default settings for the board.
   - Pages:
     - `Hello/Public`: everyone. It shows the greeting and has a `yaf-page` link and the RCL stylesheet.
     - `Hello/Members`: `Audience = Registered` and `RequiredRoles = ["Registered Users"]`. The plan's
       "Registered" group is called "Registered Users".
     - `Hello/Admin`: `Kind = Admin`, `AdminPageAccessGrantable`. It is a settings form through
       `IExtensionSettingsService`.
   - `HelloNavigation`: a main menu entry (hidden for guests when `MembersOnly` is set) and an admin menu entry.
   - The sample has its own `Pages/_ViewImports.cshtml`: RCL pages are compiled without the website's imports.
     This is now in `docs/extensions.md`.
   - **Not in the sample**:
     - the latest topics through `ITopicQueryService` and the `TopicDiscussionViewComponent`. Kept small; 30-08's
       backlink and link service show the topic side;
     - the `Hello.Greeted` notification type, which waits for 40-x.
2. **Core change**: `IForumExtensionBuilder.AddPages` adds the assembly as an MVC application part through its
   `ApplicationPartFactory`, so the compiled Razor pages come too. It does nothing when the website references the
   library already. Without this, a test host or a website whose entry assembly does not reference the library
   does not find the pages.
3. **Host-integration tests**:
   - `Tests/YAFNET.Tests.HostIntegration/ExtensionTests` (7 tests). It references the sample.
   - `HostApplication.StartAsync` has an optional `configureServices` (called after `AddYafCore`), and
     `ForumHostTests` a `ConfigureServices` hook.
   - The fixture clears `ForumExtensionRegistry.Default` afterwards, so the other fixtures start without it.
   - What the tests cover:
     - install: the registry version and the stored default settings;
     - the guest on the public page: the greeting, the embedded text, the tag helper link, the main menu entry,
       the stylesheet link;
     - members page: a guest goes to the login, a member gets 200 (the role rule through `ForumRoleRequirement`
       of 30-04, in the real host);
     - a suspended member goes to the info page (the pipeline runs for custom pages);
     - the host admin sees the admin menu entry and saves the settings, and the public page shows them;
     - an admin who is not a host admin is denied without the page access, allowed with a user grant, and allowed
       with a group grant;
     - active users show the custom location text.
   - **Not covered here**:
     - `RequireLogin`. The board settings are cached in the host; the rule is covered by the parity tests of
       30-03;
     - the German fallback (unit test in 30-06);
     - links with `BoardConfiguration.Area` (unit tests in 30-02);
     - static files at `_content/Sample.HelloExtension/`. The test host's static web assets manifest is the
       forum application's, which does not list the sample; in a website that references the library, ASP.NET Core
       serves them. The page's link to the stylesheet is checked.
4. **Running the host tests here**: the website project's build needs Node.js (`node build.js`). This machine has
   none, so the tests were built with a `node` stub on the PATH that skips the front-end build. The forum's
   existing `wwwroot` was used.
5. **Full host suite** (with the stub): 110 tests, 105 pass. The 5 failures are not from this workstream:
   - `Admin_Kills_A_Spammer` gets a 500. `UsersKill.cshtml.cs:145` reads the name of the user after the user was
     deleted (`GetOpenedUser` returns null). This is in the 20-09 code.
   - `Member_And_Admin_Change_The_Avatar` logs "Cannot access a closed Stream" in
     `UserProfileService.SaveAvatarToFolderAsync` (20-07 code).
   - `Forum_Registers_No_Service_Worker_And_No_Manifest` (3 cases) fails because the PWA has no service worker file
     to serve: the front end was not built (the Node stub).
   All are left for follow-ups.
