# 20-12 – API controllers and view components

The same refactoring for the non-page entry points. Do each controller together with the
matching area part where possible (listed below). This file lists what is left over.

## Controllers (`YAFNET.Core/Controllers`, base `ForumBaseController`)

| Controller | Goes with |
|---|---|
| `PostsController`, `TopicController`, `MultiQuoteController` | 20-12 (deferred from 20-03; use `IPostingService` / `ITopicService` / `IForumAccessService`) |
| `ForumController`, `AccessMaskController` | 20-10 |
| `AvatarController`, `UserController`, `UserInfoController`, `AttachmentController`, `AttachmentsController`, `FileUploadController` | 20-07 |
| `FriendsController`, `IgnoredUserController`, `AlbumController`, `AlbumsController`, `PollController`, `ReactionController`, `ReputationController` | 20-08 |
| `NotifyController`, `SubscriptionController` | 40-x |
| `SearchController` | 50-07 (search) |
| `TagsController`, `CustomBBCodesController`, `AchievementController`, `StatsController`, `LoginBoxController`, `FeedController`, `PwaController` | here |
| `Controllers/Modals/*` | the area of each modal |

## View components

`YetAnotherForum.NET/ViewComponents/*` and `Pages/Components/*`: list them with
`ls YetAnotherForum.NET/ViewComponents` and move any `GetRepository` calls into the query
services (20-05 `IForumQueryService`, 20-07 `IMemberQueryService`, a new
`IBoardStatsService` for the stats/"who is online" boxes).

## Done when

`grep -rn "GetRepository<\|DbAccess" YAFNET.Core/Controllers YetAnotherForum.NET/ViewComponents`
returns nothing.
