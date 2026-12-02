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
