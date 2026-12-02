# 20-08 – Social features service

Prerequisite: 20-01. Low priority for the website goal. Do it after 20-02..20-07.

| Area | Source | Service |
|---|---|---|
| Friends / buddies | `MyFriends.cshtml.cs`, `FriendsController`, `YAFNET.Core/Services/Friends.cs` (`IFriends` already exists) | extend `IFriends` with actor-based methods, move page logic |
| Ignore users | `Profile/BlockOptions`, `IgnoredUserController`, `UserIgnored.cs` | `IUserIgnored` (exists) |
| Albums | `Albums`, `Album`, `EditAlbumImages` (543), `AlbumController`, `AlbumsController`, `Services/Album.cs` | `IAlbumService` (extend `IAlbum`) |
| Polls | `PollEdit` (452), `PollController`, `Services/PollService.cs` | `IPollService`: create/edit/vote/close. Polls are useful for custom content too ("community vote on a submission") |
| Thanks / reactions / reputation | `ReactionController`, `ReputationController`, `Services/Reactions.cs`, `Reputation.cs` | already services. Only make them actor-based |
| E-mail a user / topic | `Email.cshtml.cs`, `EmailTopic.cshtml.cs` | `IUserMailService.SendToUserAsync`, `SendTopicLinkAsync` |
| Private messages | `MyMessages` (246) | check whether PMs are still in the code base (`PrivateMessage` model exists) → `IPrivateMessageService` |
| Activity stream | `MyAccount`, `Notification`, `Services/ActivityStream.cs` | moves to 40-x (notification inbox) |
| Achievements | `MyAchievements`, `AchievementService` | already a service. Only actor-based |

Steps: one sub-area per commit, same recipe as in the overview. Existing `I*` services get
**new overloads that take `IForumActor`**. Keep the old signatures until 20-13, then remove them.
