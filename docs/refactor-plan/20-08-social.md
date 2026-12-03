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

## Implementation notes

### Friends and email to a user

- `IFriends` has actor-based overloads of every method, plus `RemoveRequest`, `ApproveRequest(actor, userId)`
  (it returns the name, or null when there was no request), `GetFriends`, `GetReceivedRequests` and
  `GetSentRequests`. The old methods without an actor call the new ones with `ICurrentForumUser` (same behaviour).
  20-13 removes them. Sonar's S4136 wants overloads next to each other, so the members are grouped by name.
- `IUserMailService` / `UserMailService` (`Services/Social`): `GetRecipientAsync` holds the checks of the
  email page, and `SendToUserAsync` sends the email (subject and text, at most 5 emails an hour, the error
  message for admins). The log source stays "YAF.Pages.EmailModel". The page keeps its own check that the user is
  signed in with an account (`AspNetUser`). The service also refuses guests.
- Pages converted (and copied to YAFNET.RazorPages): `MyFriends`, `Email` (off the allow-list). The email page no
  longer takes `IMemoryCache` in its constructor.
- `IgnoredUserController`, `FriendsController` and the other controllers of this part are left for 20-12.
- Tests: `Tests/YAFNET.Tests/Services/Social/FriendsAndMailServiceTests.cs`.

### Notifications and topic lists of the account

- `IUserNotificationService` / `UserNotificationService` (`Services/Social`): the notification page's list and
  its mark-as-read actions. This is a stop-gap until the notification inbox of 40-x replaces it.
- `ITopicQueryService.GetTopicList(actor, TopicListMode, since, pageIndex, pageSize)`: the active, unanswered,
  watched and own topics of the `MyTopics` page. An unknown mode gives an empty list, as before. The lists join
  ActiveAccess, so the service fills it for the actor.
- Pages converted (and copied): `Notification`, `MyTopics` (off the allow-list).
- Tests: `Services/Social/UserNotificationServiceTests.cs`, `QueryServiceTests.Topic_Lists_Of_The_Account`.

### Private messages

- PMs are still in the code base (`PrivateMessage` model, `MyMessages` page with the conversations).
- `IPrivateMessageService` (`YAFNET.Types/Interfaces/Services/Social/`, implemented in
  `YAFNET.Core/Services/Social/PrivateMessageService.cs`):
  - `GetConversationsAsync(actor)` returns `PrivateMessageConversations` (the users of the conversations, the
    ones with unread messages first, then the latest; the unread counts; the last message of each conversation).
    The ordering, the unread counts and the last messages moved from the page.
  - `GetConversationPartnerAsync(actor, userId)`: the user of a conversation, null for the actor or for a user
    the actor cannot write to (the checks of the page).
  - `GetLatestConversationUserAsync(actor)`.
- `MyMessages` uses the service; the RazorPages copy is updated. Tests: `Services/Social/PrivateMessageServiceTests.cs`.
