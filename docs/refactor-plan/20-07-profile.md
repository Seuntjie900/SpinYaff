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
