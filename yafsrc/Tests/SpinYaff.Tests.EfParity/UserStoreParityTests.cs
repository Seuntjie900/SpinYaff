/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed to the Apache Software Foundation (ASF) under one
 * or more contributor license agreements.  See the NOTICE file
 * distributed with this work for additional information
 * regarding copyright ownership.  The ASF licenses this file
 * to you under the Apache License, Version 2.0 (the
 * "License"); you may not use this file except in compliance
 * with the License.  You may obtain a copy of the License at

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */


namespace SpinYaff.Tests.EfParity;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Tests.EfParity.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Models;

/// <summary>
/// 50-07 group B: the per-user stores give the same results, rows and events with EF as with OrmLite.
/// </summary>
[TestFixture]
[NonParallelizable]
public class UserStoreParityTests
{
    private ParityForum parity;

    private int adminId;

    private int friendId;

    private int otherId;

    private int albumId;

    private int imageId;

    private int medalId;

    private int achievementId;

    private static int BoardId => 1;

    [OneTimeSetUp]
    public async Task CreateAsync()
    {
        this.parity = await ParityForum.CreateAsync(
            "yaf_user",
            locator =>
            {
                this.adminId = ParitySeed.Admin(locator).ID;
                this.friendId = ParitySeed.AddUser(locator, "friend");
                this.otherId = ParitySeed.AddUser(locator, "other");
                var deletedId = ParitySeed.AddUser(locator, "deleted", 2 | 32);

                var buddies = locator.GetRepository<Buddy>();
                var requested = new DateTime(2026, 5, 6, 7, 8, 9, DateTimeKind.Utc);
                buddies.Insert(new Buddy { FromUserID = this.adminId, ToUserID = this.friendId, Approved = true, Requested = requested });
                buddies.Insert(new Buddy { FromUserID = this.friendId, ToUserID = this.adminId, Approved = true, Requested = requested });
                buddies.Insert(new Buddy { FromUserID = this.otherId, ToUserID = this.adminId, Approved = false, Requested = requested.AddDays(1) });
                buddies.Insert(new Buddy { FromUserID = this.adminId, ToUserID = deletedId, Approved = false, Requested = requested.AddDays(2) });
                buddies.Insert(new Buddy { FromUserID = this.friendId, ToUserID = this.otherId, Approved = false, Requested = requested.AddDays(3) });

                locator.GetRepository<IgnoreUser>().Insert(new IgnoreUser { UserID = this.adminId, IgnoredUserID = this.otherId }, false);
                locator.GetRepository<IgnoreUser>().Insert(new IgnoreUser { UserID = this.adminId, IgnoredUserID = deletedId }, false);

                this.albumId = locator.GetRepository<UserAlbum>().Insert(
                    new UserAlbum { UserID = this.adminId, Title = "Album", Updated = requested });
                this.imageId = locator.GetRepository<UserAlbumImage>().Insert(
                    new UserAlbumImage { AlbumID = this.albumId, Caption = "One", FileName = "one.png", Bytes = 10, ContentType = "image/png", Uploaded = requested });
                locator.GetRepository<UserAlbumImage>().Insert(
                    new UserAlbumImage { AlbumID = this.albumId, Caption = "Two", FileName = "two.png", Bytes = 20, ContentType = "image/png", Uploaded = requested });

                this.medalId = locator.GetRepository<Medal>().Insert(
                    new Medal { BoardID = BoardId, Name = "Gold", Description = "First", Message = "Well done", Category = "A", MedalURL = "gold.png", Flags = 4 });
                locator.GetRepository<UserMedal>().Insert(
                    new UserMedal { UserID = this.adminId, MedalID = this.medalId, Message = "Mine", Hide = false, SortOrder = 2, DateAwarded = requested },
                    false);
                locator.GetRepository<UserMedal>().Insert(
                    new UserMedal { UserID = this.friendId, MedalID = this.medalId, Message = null, Hide = true, SortOrder = 1, DateAwarded = requested },
                    false);

                this.achievementId = locator.GetRepository<Achievement>().GetAll().Min(a => a.ID);
                locator.GetRepository<UserAchievement>().Insert(
                    new UserAchievement { UserID = this.adminId, AchievementID = this.achievementId, DateAwarded = requested },
                    false);
                locator.GetRepository<UserAchievement>().Insert(
                    new UserAchievement { UserID = this.friendId, AchievementID = this.achievementId, DateAwarded = requested },
                    false);

                var definitionId = locator.GetRepository<ProfileDefinition>().Insert(
                    new ProfileDefinition { BoardID = BoardId, Name = "Hobby", DataType = "Text", DefaultValue = "", Length = 50, ShowInUserInfo = true });
                locator.GetRepository<ProfileCustom>().Insert(
                    new ProfileCustom { ProfileDefinitionID = definitionId, UserID = this.adminId, Value = "Chess" },
                    false);

                var thanks = locator.GetRepository<Thanks>();
                thanks.Insert(new Thanks { ThanksFromUserID = this.friendId, ThanksToUserID = this.adminId, MessageID = 1, ThanksDate = requested });
                thanks.Insert(new Thanks { ThanksFromUserID = this.otherId, ThanksToUserID = this.adminId, MessageID = 1, ThanksDate = requested, Reaction = 2 });
                thanks.Insert(new Thanks { ThanksFromUserID = this.otherId, ThanksToUserID = this.adminId, MessageID = 2, ThanksDate = requested });

                return Task.CompletedTask;
            });
    }

    [OneTimeTearDown]
    public async Task DisposeAsync()
    {
        if (this.parity != null)
        {
            await this.parity.DisposeAsync();
        }
    }

    [Test]
    public async Task Buddies()
    {
        (await this.parity.RunAsync(l => l.GetRepository<Buddy>().GetAllFriends(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Buddy>().GetReceivedRequests(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Buddy>().GetSendRequests(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Buddy>().GetSendRequests(this.friendId))).ShouldBeTheSame();
        (await this.parity.RunAsync(
             l =>
             {
                 var from = l.GetRepository<Buddy>().GetReceivedRequests(this.adminId).Single();
                 var to = l.GetRepository<User>().GetById(this.adminId);

                 return (l.GetRepository<Buddy>().ApproveRequest(from, to), l.GetRepository<Buddy>().AddRequest(this.otherId, this.friendId));
             },
             "Buddy")).ShouldBeTheSame("Requested");
        (await this.parity.RunAsync(
             l =>
             {
                 l.GetRepository<Buddy>().DenyRequest(this.otherId, this.adminId);
                 l.GetRepository<Buddy>().Remove(this.adminId, this.friendId);
                 return true;
             },
             "Buddy")).ShouldBeTheSame();
    }

    /// <summary>
    /// The notification settings of the profile: the selectively watched topics (0) are saved too.
    /// </summary>
    [Test]
    public async Task Save_Notification()
    {
        (await this.parity.RunAsync(
             async l =>
             {
                 await l.GetRepository<User>().SaveNotificationAsync(this.friendId, false, 0, true);

                 return l.GetRepository<User>().GetById(this.friendId).NotificationType;
             },
             "User")).ShouldBeTheSame()
            .Ef.Result.Should().Be(0);
    }

    /// <summary>
    /// Deleting a user (and so a board) on EF: the legacy private message tables are not in the EF model.
    /// </summary>
    [Test]
    public async Task Delete_User()
    {
        (await this.parity.RunAsync(
             async l =>
             {
                 var users = l.GetRepository<User>();

                 // the stores take the guest (who gets the posts of the deleted user) from the page data of the
                 // request
                 var guest = users.GetSingle(u => u.BoardID == BoardId && (u.Flags & 4) == 4);

                 l.PageData = Tuple.Create(
                     new SpinYaff.Types.Objects.UserRequestData(),
                     Tuple.Create(
                         new SpinYaff.Types.Objects.Model.PageLoad { GuestUserID = guest.ID },
                         users.GetById(this.adminId),
                         new Category(),
                         new Forum(),
                         new Topic(),
                         new Message()),
                     new SpinYaff.Types.Objects.UserLazyData(),
                     new SpinYaff.Types.Objects.PageQueryData());

                 try
                 {
                     await users.DeleteAsync(users.GetById(this.otherId));
                 }
                 finally
                 {
                     l.PageData = null;
                 }

                 return true;
             },
             "User",
             "Buddy",
             "IgnoreUser",
             "Thanks")).ShouldBeTheSame()
            .OrmLite.Error.Should().BeNull();
    }

    [Test]
    public async Task IgnoredUsers()
    {
        (await this.parity.RunAsync(l => l.GetRepository<IgnoreUser>().IgnoredUsersAsync(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(
             async l => (await l.GetRepository<IgnoreUser>().DeleteAsync(this.adminId, this.otherId),
                         await l.GetRepository<IgnoreUser>().DeleteAsync(this.adminId, this.friendId)),
             "IgnoreUser")).ShouldBeTheSame();
    }

    [Test]
    public async Task AlbumImages()
    {
        (await this.parity.RunAsync(l => l.GetRepository<UserAlbumImage>().GetImageAsync(this.imageId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<UserAlbumImage>().GetImageAsync(-1))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<UserAlbumImage>().GetUserAlbumImagesPaged(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<UserAlbumImage>().GetUserAlbumImagesPaged(this.adminId, 1, 1))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<UserAlbumImage>().GetUserAlbumImageCount(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<UserAlbumImage>().ListPaged(this.albumId, 0, 1))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<UserAlbumImage>().CountAlbumImages(this.albumId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<UserAlbum>().ListByUserPaged(this.adminId, 0, 5))).ShouldBeTheSame();
        (await this.parity.RunAsync(
             async l =>
             {
                 await l.GetRepository<UserAlbumImage>().IncrementDownloadAsync(this.imageId);
                 l.GetRepository<UserAlbumImage>().Save(this.imageId, this.albumId, "Changed", "one.png", 11, "image/png");
                 l.GetRepository<UserAlbum>().UpdateCover(this.albumId, this.imageId);
                 return true;
             },
             "UserAlbumImage",
             "UserAlbum")).ShouldBeTheSame("Updated", "Uploaded");
    }

    [Test]
    public async Task Medals()
    {
        (await this.parity.RunAsync(l => l.GetRepository<UserMedal>().List(null, this.medalId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<UserMedal>().List(this.friendId, this.medalId))).ShouldBeTheSame();
        (await this.parity.RunAsync(
             l =>
             {
                 l.GetRepository<UserMedal>().Save(this.adminId, this.medalId, "Changed", true, 3);
                 l.GetRepository<UserMedal>().SaveNew(this.otherId, this.medalId, null, false, 4);
                 return true;
             },
             "UserMedal")).ShouldBeTheSame("DateAwarded");
    }

    [Test]
    public async Task AchievementsAndProfiles()
    {
        (await this.parity.RunAsync(l => l.GetRepository<UserAchievement>().CountUsers([this.achievementId, this.achievementId + 1])))
            .ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<UserAchievement>().CountUsers([]))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<ProfileCustom>().ListByUser(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<ProfileCustom>().ListByUser(this.friendId))).ShouldBeTheSame();
    }

    [Test]
    public async Task Thanks()
    {
        (await this.parity.RunAsync(l => l.GetRepository<Thanks>().ThanksToUser(this.adminId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Thanks>().ThanksToUser(this.friendId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Thanks>().ThanksFromUser(this.otherId))).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Thanks>().MessageGetThanksList(1).OrderBy(t => t.Item1.ID).ToList())).ShouldBeTheSame();
        (await this.parity.RunAsync(l => l.GetRepository<Thanks>().ThankedMessage(1, this.friendId))).ShouldBeTheSame();
        (await this.parity.RunAsync(
             l =>
             {
                 l.GetRepository<Thanks>().AddMessageThanks(this.adminId, this.friendId, 3, ReactionType.Love);
                 l.GetRepository<Thanks>().UpdateMessageReaction(this.otherId, 1, ReactionType.Love);
                 l.GetRepository<Thanks>().RemoveMessageThanks(this.friendId, 1);
                 return true;
             },
             "Thanks")).ShouldBeTheSame("ThanksDate");
    }

    [Test]
    public async Task CheckEmailsAndVotes()
    {
        (await this.parity.RunAsync(
             async l =>
             {
                 await l.GetRepository<CheckEmail>().SaveAsync(this.friendId, "key-1", "new@parity.test");
                 var check = await l.GetRepository<CheckEmail>().UpdateAsync("key-1");
                 await l.GetRepository<ReputationVote>().UpdateOrAddAsync(this.adminId, this.friendId);
                 await l.GetRepository<ReputationVote>().UpdateOrAddAsync(this.adminId, this.friendId);
                 return check?.Email;
             },
             "CheckEmail",
             "ReputationVote")).ShouldBeTheSame("Created", "VoteDate");
    }
}
