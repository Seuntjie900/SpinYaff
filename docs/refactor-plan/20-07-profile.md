# 20-07 – Profile and user-settings service

Prerequisite: 20-01.

## Source

`Profile/EditProfile` (631), `Profile/EditSettings` (549), `Profile/EditAvatar` (437),
`Profile/EditSignature`, `Profile/Subscriptions` (381), `Profile/BlockOptions`,
`Profile/Attachments`, `MyAccount`, `UserProfile` (399, read side), `Members` (list),
`ActiveUsers`, `Team`, and the controllers `AvatarController`, `UserController`,
`UserInfoController`, `AttachmentController`/`AttachmentsController`, `FileUploadController`.

## API (split by concern)

```csharp
public interface IUserProfileService
{
    Task<UserProfileView> GetProfileAsync(IForumActor viewer, int userId);    // honors ProfileViewPermissions
    Task<ServiceResult> UpdateProfileAsync(IForumActor actor, int userId, UpdateProfileCommand cmd); // self or admin
    Task<ServiceResult> UpdateSettingsAsync(IForumActor actor, int userId, UpdateSettingsCommand cmd);
    Task<ServiceResult> UpdateSignatureAsync(IForumActor actor, int userId, string signature);
    Task<ServiceResult> SetAvatarAsync(IForumActor actor, int userId, AvatarSource source);   // upload / remote / gravatar / none
}
public interface ISubscriptionService
{
    Task<SubscriptionsView> GetAsync(IForumActor actor);
    Task<ServiceResult> UpdateNotificationSettingsAsync(IForumActor actor, NotificationSettingsCommand cmd); // see 40-03: becomes per-type
    Task<ServiceResult> UnwatchTopicsAsync(IForumActor actor, IEnumerable<int> topicIds);
    Task<ServiceResult> UnwatchForumsAsync(IForumActor actor, IEnumerable<int> forumIds);
}
public interface IAttachmentService   // generic upload/storage — reused by custom content (files of a content item)
{
    Task<ServiceResult<Attachment>> UploadAsync(IForumActor actor, Stream content, string fileName, string contentType, AttachmentOwner owner);
    Task<(Stream, string contentType, string fileName)?> OpenAsync(IForumActor actor, int attachmentId);   // honors DownloadAccess
    Task<ServiceResult> DeleteAsync(IForumActor actor, int attachmentId);
}
public interface IMemberQueryService { /* Members, ActiveUsers, Team lists */ }
```

`IAttachmentService` matters for the reference scenario (uploaded content). Implement it over
the current `Attachment` table and `BoardFolders.Uploads`, with the same file-name and
extension checks (`FileUploadController`, `FileHelper`). `AttachmentOwner` is
`Message(int)` / `Pending(userId)` / `External(string kind, string key)`. The `External` case
is only a type in this part. Storage for it is added in 30-04.

## Steps

1. `IUserProfileService` from EditProfile/EditSettings/EditSignature. The EditUser admin tabs
   (`Admin/EditUser/UsersProfile`, `UsersSettings`, `UsersSignature`, `UsersAvatar`) in 20-09
   reuse the same methods with an admin actor. That is why `userId` is a parameter.
2. Avatar (page + `AvatarController`).
3. Subscriptions.
4. `IAttachmentService` from `FileUploadController` / `AttachmentController` /
   `Profile/Attachments`.
5. Read side: `UserProfile`, `Members`, `ActiveUsers`, `Team`, `MyAccount`.

## Implementation notes

### Part 1: IUserProfileService (steps 1 and 2)

- `IUserProfileService` (`YAFNET.Types/Interfaces/Services/Profiles`), `UserProfileService`
  (`YAFNET.Core/Services/Profiles`, two files: profile/settings/two factor and signature/block/avatar),
  types in `YAFNET.Types/Objects/Commands/Profiles/ProfileCommands.cs`.
- Pages converted (and copied to YAFNET.RazorPages): `Profile/EditProfile`, `EditSettings`, `EditSignature`,
  `EditAvatar`, `BlockOptions`. All five are off the data access allow-list.
- Tests: `Tests/YAFNET.Tests/Services/Profiles/UserProfileServiceTests.cs`.

Deviations from the plan:

- `UpdateProfileAsync` takes the existing `EditProfileInputModel` (it is in YAFNET.Types already), not a new
  command. As before, it adds "https://" to a home page without a scheme in the model itself, so the form shows it
  when it is shown again.
- Profile, settings and signature return `ProfileSaveState` (Saved / UserBanned). UserBanned means the spam word
  check deleted and banned the user. The page then redirects to the index, as before.
- The spam word check (home page, signature) only runs when users change their own profile. Today only the
  own-profile pages reach this code, so nothing changes. 20-09 decides what applies to admins.
- Added to the plan's API: `GetCustomProfileAsync`, `EnableTwoFactorAsync` / `DisableTwoFactorAsync` (on the
  settings page), `GetSignatureRulesAsync` / `ValidateSignatureAsync` (the preview), `UpdateBlockOptionsAsync`,
  `GetIgnoredUsersAsync`, `GetAvatarGallery`, `DeleteAvatarAsync`, `SetGalleryAvatarAsync`, `UploadAvatarAsync`
  (instead of one `SetAvatarAsync(AvatarSource)`). The avatar has no remote-url source today.
- Rights: users change their own data, admins anyone's on the board (as 20-09 needs); other users get
  AccessDenied and unknown ids NotFound. Two factor authentication only applies to the actor's own account.
  Signatures: when signatures are turned off, the service still allows admins and moderators of any forum. The page
  filter (admin or forum moderator) still applies first, so the page behaves as before.
- The upload is copied to memory once (the page opened the form file stream several times).
- Small, invisible differences:
  - The signature page crashed (null reference) when the user had no rank or group row; it now does nothing.
  - The dead load of the custom profile values in the country post (`OnPost`) is gone; the values were not used.
  - The logger category of the moved log entries is now `UserProfileService`. The sources ("Bot Detected") are
    the same.
- `AvatarController`, `UserController` and `UserInfoController` stay for 20-12.

### Part 2: subscriptions, attachments, read side (steps 3 to 5)

- `ISubscriptionService` / `SubscriptionService`: the watched forums and topics (paged, with the count), the
  device subscriptions, the notification settings, and removing watches (only the actor's own).
- `IAttachmentService` / `AttachmentService`: only what the attachments page of the profile needs, which is the
  actor's attachments with the posts that show them, and deleting the actor's own attachments with their files.
  **Not done yet:** `UploadAsync`, `OpenAsync` and the `AttachmentOwner` type. They come with the controllers
  (`FileUploadController`, `AttachmentController`) in 20-12.
- `IMemberQueryService` / `MemberQueryService`: the read side of `UserProfile`, `MyAccount`, `Team`,
  `ActiveUsers` and `Members` (groups, thanks, last posts, albums, friends, custom profile, timeline, team admins
  and moderators, readable forum of the team page, active users, ranks and groups of the board). The page checks
  (`ProfileViewPermissions`, `ShowTeamTo`, and the active users' permissions) stay in the pages, because they are
  view permissions of the current user.
- Pages converted (and copied to YAFNET.RazorPages): `Profile/Subscriptions`, `Profile/Attachments`,
  `UserProfile`, `MyAccount`, `Team`, `ActiveUsers`, `Members`. All are off the data access allow-list.
- `GetLastPosts` fills the viewer's ActiveAccess first (the list joins it). For the current user it is
  already filled. `GetActiveUsers` takes the zero-based page index (the repository takes the page number).
- Tests: `Tests/YAFNET.Tests/Services/Profiles/SubscriptionAndMemberServiceTests.cs`.
