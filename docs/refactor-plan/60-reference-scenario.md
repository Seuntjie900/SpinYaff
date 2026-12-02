# 60 – Reference scenario: user-submitted content (not implemented by this plan)

This shows how the planned extension points cover the target use case. Use it as an
acceptance checklist: when every row below can be built **without changing forum core code**,
the refactoring has done its job. Variations (other workflows, notification types and content
shapes) must only change extension code.

## Flow → extension point

| Step | What the extension does | Core API it uses |
|---|---|---|
| Setup | `ContentExtension : IForumExtension`. `InstallAsync` creates the forum "Submissions" in a category, and a "Reviewers" group with moderator access to it | 30-07, 20-10 `IForumAdminService`/`IGroupAdminService` |
| Data | `ContentDbContext` with `Submission { Id, OwnerUserId, Title, Body, Status, TopicId?, ReviewedBy, ReviewedAt, DeclineReason }`, migrations | 50-15 (before 50-x is finished: the extension can use its own EF context on the same database, while the forum is still on OrmLite) |
| Submit page | `Content/Submit`, `Audience = Registered` (optionally `RequiredRoles`). Upload through `IAttachmentService` with `AttachmentOwner.External("Content","Submission",id)` | 30-01, 30-03, 20-07, 30-08 |
| Notify reviewers | `INotificationService.SendAsync(type "Content.SubmissionPending", recipients `ForumModerators(submissionsForumId)` ∪ `Role("Reviewers")`, entity ("Content.Submission", id), url = review page)` | 40-01, 40-04, 40-05 |
| Review page | `Content/Review` (`Kind = Admin` + `AdminPageAccessGrantable`, or `Policy = "Content.Review"` = forum moderator of the submissions forum) | 30-03, 30-04 |
| Approve | in one transaction: status = Approved, `IPostingService.CreateTopicAsync(actorFactory.ForUser(ownerId), new NewTopicCommand(forumId, title, summary + link, …, Watch: true), new PostingOptions { SkipAccessCheck = true, SkipSpamCheck = true, ForceApproved = true, ExternalLink = ("Content","Submission",id) })`, then notify the owner `Content.SubmissionApproved` | 20-03, 30-08, 40-x, 50-05 `IUnitOfWork` |
| Decline | status = Declined + reason. Notify the owner `Content.SubmissionDeclined` | 40-x |
| View page | `Content/View/{id}`, `Audience = Everyone`. In the handler: `IAuthorizationService.AuthorizeAsync(User, submission, "Content.View")`, where the policy = approved, **or** owner (`OwnerRequirement`), **or** in role Reviewers/Admins (`ForumRoleRequirement`). Denied → `ILinkBuilder.AccessDenied()` | 30-04 |
| Discussion on the view page | `<vc:topic-discussion topic-id="@Model.TopicId" show-quick-reply="true" return-url="…">`. Replies go through `IPostingService.ReplyAsync`. The forum's read rights still apply to the topic | 20-05 step 4 |
| Back-link | the topic page shows "Discussion of: <title>" through the extension's `IExternalLinkRenderer` | 30-08 |
| Navigation | main nav item "Submit content" (registered users), admin menu item "Review queue" with a badge = pending count | 30-05 |
| Texts | `languages/content/*.json` embedded (page `CONTENT`, e-mail templates `CONTENT_PENDING` …) | 30-06, 40-04 |
| User settings | users can switch off e-mail for "Content.SubmissionApproved" in Subscriptions | 40-03, 40-06 |
| Search | approved content is searchable because its topic is a forum topic. Searching the content's own table is the extension's job (its own query, or PostgreSQL FTS on its own table) | 50-11 |

## Optional core primitive (decide after the first real extension)

If several variations of "submit → review → approve/decline" appear, extract a small generic
**review workflow** helper into core (`IReviewQueue<TItem>` with states, reviewer resolution
through `RecipientSpec`, the standard notifications and the audit trail). Do not build it before
two real extensions exist. Workstreams 20/30/40 already give the pieces.
