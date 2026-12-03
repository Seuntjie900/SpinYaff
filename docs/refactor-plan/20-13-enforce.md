# 20-13 – Enforce the layering

Last part of workstream 20.

1. Make the architecture test from 20-01 strict: the allow-list must be empty. The test fails
   when any type in `YAF.Pages`, `YAF.Core.Controllers` or the view components calls
   `IServiceLocator.GetRepository<T>`, `IDbAccess`, or the `IRepository<T>` extension methods.
   Use a Roslyn-based check (`Microsoft.CodeAnalysis.CSharp` in the test project) on the
   source files rather than IL scanning, because the extension methods are static calls.
2. Remove the old non-actor overloads that 20-08 kept for compatibility.
3. Document the service catalogue in `docs/refactor-plan/services-catalogue.md`: each
   interface, what it is for, and an example call from a custom page. This becomes developer
   documentation for custom pages.
4. Publish `YAFNET.Types` with the service interfaces as the **public API** for custom page
   assemblies. Mark internals `internal` where they leaked.

## Implementation notes

1. **Strict layering test.** `Tests/YAFNET.Tests/Architecture/LayeringTests.cs` replaces `PageDataAccessTests` and
   its allow-list (deleted). It parses the C# files of `YetAnotherForum.NET/Pages`, `YetAnotherForum.NET/ViewComponents`,
   `YAFNET.Core/Controllers` and the `YAFNET.RazorPages` copies (`Areas/Forums/Pages`, `ViewComponents`) with Roslyn
   (`Microsoft.CodeAnalysis.CSharp` 5.0.0 in the test project) and fails on the generic names `GetRepository<…>` and
   `IRepository<…>` and the names `IDbAccess` / `DbAccess`; comments and strings don't count. A repository extension
   method needs a repository, so it is found through the `GetRepository<T>()` or `IRepository<T>` it is called on.
   The check is syntactic (no semantic model): it doesn't need the solution to load, and a type named like one of
   these would also fail it. A second test checks the check itself on a sample. The `.cshtml` views are not
   parsed (there is no data access in them).
   The RazorPages copy of `TopicDiscussionViewComponent` still read the forum through the repository; it is the copy of
   the main one again.
2. **The non-actor `IFriends` methods are removed** (`AddRequest(int)`, `ApproveAllRequests()`,
   `ApproveRequest(BuddyUser)`, `DenyAllRequests()`, `DenyRequest(int)`, `IsBuddy(int)`, `Remove(int)`). The callers
   (`FriendsController`, `UserProfile`, `_DisplayPost.cshtml`, the tests) pass `ICurrentForumUser`. `ClearCache(int)`
   stays (it has no actor overload). No other service kept old overloads.
3. **The catalogue** is `docs/refactor-plan/services-catalogue.md`: the basics (actor, results, how to get a
   service), an example custom page, and a table per area with each interface, its purpose and its methods. The
   summaries of `ITopicQueryService` (the id-based methods don't check the access) and `IAttachmentService` were
   brought up to date.
4. **Not done: publishing `YAFNET.Types` as the public API and making leaked types `internal`.** That changes what
   custom page assemblies can compile against and needs decisions about versioning and which types are public, so
   it is left for a separate decision.

   **Deferred until after workstreams 30 and 40** (owner decision, 2026-12-03): both add public types to
   `YAFNET.Types` (page registry, page security, navigation, extensions, notification types), so the public API is
   settled once they are done.
