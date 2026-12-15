namespace SpinYaff.Tests.Services.Posting;

using System.Threading.Tasks;

using Autofac;

using NSubstitute;

using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Core.Services.Actors;
using SpinYaff.Core.Services.Posting;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Flags;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Identity;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;
using SpinYaff.Types.Models.Identity;
using SpinYaff.Types.Objects;
using SpinYaff.Types.Objects.Commands.Posting;

/// <summary>
/// <see cref="PostingService"/>: new topics, replies, quick replies and edits.
/// </summary>
[TestFixture]
public class PostingServiceTests : ServiceTestBase
{
    private ISpamCheck spamCheck;

    private IAspNetUsersHelper aspNetUsers;

    private IActivityStream activityStream;

    private int topicId;

    private IPostingService Service => this.Resolve<IPostingService>();

    [SetUp]
    public void SetUp()
    {
        this.Board.BoardSettings.PostFloodDelay = 0;
        this.Board.BoardSettings.MaxPostSize = 1000;
        this.Board.BoardSettings.AllowCreateTopicsSameName = (int)ViewPermissions.Nobody;

        this.topicId = this.Database.AddTopic(this.Actors.ForumId, this.Actors.MemberId, "Existing topic");
        this.Database.AddMessage(this.topicId, this.Actors.MemberId, "First post");
    }

    [Test]
    public async Task CreateTopic_Saves_The_Topic_Watches_And_Notifies()
    {
        var result = await this.Service.CreateTopicAsync(this.Actors.Member, NewTopic(watch: true, tags: "alpha,beta"));

        result.Succeeded.Should().BeTrue();
        result.Value.NeedsApproval.Should().BeFalse();
        result.Value.Topic.TopicName.Should().Be("New subject");
        result.Value.Message.MessageFlags.IsApproved.Should().BeTrue();

        var saved = await this.Board.Current.GetRepository<Topic>().GetByIdAsync(result.Value.Topic.ID);
        saved.UserID.Should().Be(this.Actors.MemberId);

        (await this.Board.Current.GetRepository<WatchTopic>().CheckAsync(this.Actors.MemberId, saved.ID)).Should()
            .NotBeNull();
        this.Board.Current.GetRepository<TopicTag>().List(saved.ID).Should().HaveCount(2);

        await this.Board.Notifications.Received(1).ToWatchingUsersAsync(result.Value.Message, true);
        this.activityStream.Received(1).AddTopicToStream(
            Arg.Any<User>(),
            saved.ID,
            result.Value.Message.ID,
            "New subject",
            "Some text");
    }

    [Test]
    public async Task CreateTopic_Without_Watch_Notifications_Option()
    {
        var result = await this.Service.CreateTopicAsync(
                         this.Actors.Member,
                         NewTopic(),
                         new PostingOptions { SendWatchNotifications = false });

        result.Succeeded.Should().BeTrue();
        await this.Board.Notifications.DidNotReceiveWithAnyArgs().ToWatchingUsersAsync(null, false);
    }

    [TestCase(null, "ISEMPTY")]
    [TestCase("[b] [/b]", null)]
    [TestCase("<b></b>", "ISEMPTY")]
    public void ValidateNewTopic_Empty_Body(string body, string expectedTag)
    {
        var validation = this.Service.ValidateNewTopic(this.Actors.Member, NewTopic() with { Body = body });

        if (expectedTag is null)
        {
            validation.Result.Succeeded.Should().BeTrue();
        }
        else
        {
            validation.Result.Error.Should().BeEquivalentTo(new { Page = "POSTTOPIC", Tag = expectedTag });
        }
    }

    [Test]
    public void ValidateNewTopic_Body_Too_Long()
    {
        this.Board.BoardSettings.MaxPostSize = 5;

        this.Service.ValidateNewTopic(this.Actors.Member, NewTopic()).Result.Error.Tag.Should().Be("ISEXCEEDED");
    }

    [Test]
    public void ValidateNewTopic_Needs_A_Subject()
    {
        var validation = this.Service.ValidateNewTopic(this.Actors.Member, NewTopic() with { Subject = "<i></i>" });

        validation.Result.Error.Should().BeEquivalentTo(new { Page = "POSTMESSAGE", Tag = "NEED_SUBJECT" });
    }

    [Test]
    public void ValidateNewTopic_Duplicate_Subject_Unless_Allowed()
    {
        var command = NewTopic() with { Subject = "existing TOPIC" };

        this.Service.ValidateNewTopic(this.Actors.Member, command).Result.Error.Tag.Should().Be("SUBJECT_EXISTS");

        this.Board.BoardSettings.AllowCreateTopicsSameName = (int)ViewPermissions.RegisteredUsers;

        this.Service.ValidateNewTopic(this.Actors.Member, command).Result.Succeeded.Should().BeTrue();
    }

    [Test]
    public void Guest_Without_Name_Posts_With_The_Guest_Name()
    {
        var validation = this.Service.ValidateNewTopic(this.Actors.Guest, NewTopic() with { GuestName = null });

        validation.Result.Succeeded.Should().BeTrue();
        validation.GuestName.Should().Be("Guest");
    }

    [Test]
    public void Guest_Name_Too_Long_Is_Cut()
    {
        var validation = this.Service.ValidateNewTopic(this.Actors.Guest, NewTopic() with { GuestName = new string('x', 120) });

        validation.Result.Error.Tag.Should().Be("GUEST_NAME_TOOLONG");
        validation.GuestName.Should().HaveLength(100);
    }

    [Test]
    public void Guest_Cannot_Use_A_Member_Name()
    {
        var validation = this.Service.ValidateNewTopic(this.Actors.Guest, NewTopic() with { GuestName = " member " });

        validation.Result.Error.Should().BeEquivalentTo(new { Page = "POSTMESSAGE", Tag = "GUEST_NAME_EXISTS" });
    }

    [Test]
    public void Member_Name_Is_Not_Changed()
    {
        this.Service.ValidateNewTopic(this.Actors.Member, NewTopic() with { GuestName = "whatever" }).GuestName.Should()
            .Be("whatever");
    }

    [Test]
    public async Task CreateTopic_Needs_Post_Access()
    {
        var result = await this.Service.CreateTopicAsync(this.Actors.Guest, NewTopic());

        result.Failure.Should().Be(ServiceFailure.AccessDenied);
    }

    [Test]
    public async Task CreateTopic_SkipAccessCheck_Posts_For_A_Trusted_Caller()
    {
        var result = await this.Service.CreateTopicAsync(
                         this.Actors.Guest,
                         NewTopic() with { GuestName = "Visitor" },
                         new PostingOptions { SkipAccessCheck = true });

        result.Succeeded.Should().BeTrue();
        result.Value.Topic.UserName.Should().Be("Visitor");
    }

    [Test]
    public async Task CreateTopic_In_A_Locked_Forum_Only_For_Moderators()
    {
        this.LockForum();

        (await this.Service.CreateTopicAsync(this.Actors.Member, NewTopic())).Failure.Should()
            .Be(ServiceFailure.AccessDenied);
        (await this.Service.CreateTopicAsync(this.Actors.Moderator, NewTopic())).Succeeded.Should().BeTrue();
    }

    [Test]
    public async Task Flood_Delay_Asks_To_Wait()
    {
        this.Board.BoardSettings.PostFloodDelay = 60;
        this.Database.AddMessage(this.topicId, this.Actors.MemberId, posted: DateTime.UtcNow);

        var result = await this.Service.CreateTopicAsync(this.Actors.Member, NewTopic());

        result.Error.Page.Should().Be("POSTTOPIC");
        result.Error.Tag.Should().Be("WAIT");
        ((int)result.Error.Args[0]).Should().BeInRange(1, 60);

        // moderators have no delay, and a trusted caller can skip it
        (await this.Service.CheckFloodDelayAsync(this.Actors.Moderator, this.Actors.ForumId)).Succeeded.Should().BeTrue();
        (await this.Service.CreateTopicAsync(this.Actors.Member, NewTopic(), new PostingOptions { SkipFloodCheck = true }))
            .Succeeded.Should().BeTrue();
    }

    [Test]
    public async Task Moderated_Forum_Needs_Approval_And_Notifies_The_Moderators()
    {
        this.ModerateForum();

        var result = await this.Service.CreateTopicAsync(this.Actors.Member, NewTopic());

        result.Value.NeedsApproval.Should().BeTrue();
        result.Value.Message.MessageFlags.IsApproved.Should().BeFalse();
        await this.Board.Notifications.Received(1)
            .ToModeratorsThatMessageNeedsApprovalAsync(this.Actors.ForumId, result.Value.Message.ID, false);
        await this.Board.Notifications.DidNotReceiveWithAnyArgs().ToWatchingUsersAsync(null, false);
    }

    [Test]
    public async Task Moderated_Forum_Admins_And_Moderators_Bypass_The_Approval()
    {
        this.ModerateForum();

        (await this.Service.CreateTopicAsync(this.Actors.Admin, NewTopic())).Value.NeedsApproval.Should().BeFalse();
        (await this.Service.ReplyAsync(this.Actors.Moderator, Reply())).Value.NeedsApproval.Should().BeFalse();
    }

    [Test]
    public async Task Moderated_New_Topics_Only_Lets_Replies_Through()
    {
        this.ModerateForum(f => f.IsModeratedNewTopicOnly = true);

        (await this.Service.CreateTopicAsync(this.Actors.Member, NewTopic())).Value.NeedsApproval.Should().BeTrue();
        (await this.Service.ReplyAsync(this.Actors.Member, Reply())).Value.NeedsApproval.Should().BeFalse();
    }

    [Test]
    public async Task Moderated_Post_Count_Lets_Experienced_Users_Through()
    {
        this.ModerateForum(f => f.ModeratedPostCount = 5);

        (await this.Service.ReplyAsync(this.Actors.Member, Reply())).Value.NeedsApproval.Should().BeTrue();

        using (var db = this.Database.Open())
        {
            db.UpdateOnly(
                () => new User { NumPosts = 10 },
                u => u.ID == this.Actors.MemberId);
        }

        (await this.Service.ReplyAsync(this.Actors.Member, Reply())).Value.NeedsApproval.Should().BeFalse();
    }

    [Test]
    public async Task ForceApproved_Overrides_The_Moderation()
    {
        this.ModerateForum();

        var result = await this.Service.CreateTopicAsync(
                         this.Actors.Member,
                         NewTopic(),
                         new PostingOptions { ForceApproved = true });

        result.Value.NeedsApproval.Should().BeFalse();
    }

    [Test]
    public async Task Spam_Flagged_Message_Needs_Approval()
    {
        this.DetectSpam(SpamPostHandling.FlagMessageUnapproved);

        var result = await this.Service.CreateTopicAsync(this.Actors.Member, NewTopic());

        result.Value.NeedsApproval.Should().BeTrue();
        result.Value.FlaggedAsSpam.Should().BeTrue();
        await this.Board.Notifications.Received(1)
            .ToModeratorsThatMessageNeedsApprovalAsync(this.Actors.ForumId, result.Value.Message.ID, true);
    }

    [Test]
    public async Task Spam_DoNothing_Posts_The_Message()
    {
        this.DetectSpam(SpamPostHandling.DoNothing);

        var result = await this.Service.ReplyAsync(this.Actors.Member, Reply());

        result.Value.NeedsApproval.Should().BeFalse();
        result.Value.FlaggedAsSpam.Should().BeFalse();
    }

    [Test]
    public async Task Spam_Rejected()
    {
        this.DetectSpam(SpamPostHandling.RejectMessage);

        var result = await this.Service.ReplyAsync(this.Actors.Member, Reply());

        result.Error.Should().BeEquivalentTo(new { Page = "POSTMESSAGE", Tag = "SPAM_MESSAGE" });
        result.Severity.Should().Be(MessageTypes.danger);
    }

    [Test]
    public async Task Spam_Deletes_And_Bans_The_User()
    {
        this.DetectSpam(SpamPostHandling.DeleteBanUser);

        var result = await this.Service.CreateTopicAsync(this.Actors.Member, NewTopic());

        result.Error.Tag.Should().Be(PostingErrors.SpamUserDeleted);
        await this.aspNetUsers.Received(1).DeleteAndBanUserAsync(
            Arg.Is<User>(u => u.ID == this.Actors.MemberId),
            Arg.Any<AspNetUsers>(),
            Arg.Any<string>());
    }

    [Test]
    public async Task Admins_And_Moderators_Are_Not_Spam_Checked()
    {
        this.DetectSpam(SpamPostHandling.RejectMessage);

        (await this.Service.ReplyAsync(this.Actors.Moderator, Reply())).Succeeded.Should().BeTrue();
        (await this.Service.ReplyAsync(this.Actors.Member, Reply(), new PostingOptions { SkipSpamCheck = true }))
            .Succeeded.Should().BeTrue();
    }

    [Test]
    public async Task Reply_Saves_The_Message_And_Updates_The_Watch()
    {
        await this.Board.Current.GetRepository<WatchTopic>().AddAsync(this.Actors.MemberId, this.topicId);

        var result = await this.Service.ReplyAsync(this.Actors.Member, Reply(watch: false));

        result.Succeeded.Should().BeTrue();
        result.Value.Message.TopicID.Should().Be(this.topicId);
        (await this.Board.Current.GetRepository<WatchTopic>().CheckAsync(this.Actors.MemberId, this.topicId)).Should()
            .BeNull();
        await this.Board.Notifications.Received(1).ToWatchingUsersAsync(result.Value.Message);
        this.activityStream.Received(1)
            .AddReplyToStream(Arg.Any<User>(), this.topicId, result.Value.Message.ID, "Existing topic", "Some text");
    }

    [Test]
    public async Task Reply_To_A_Locked_Topic_Only_For_Moderators()
    {
        using (var db = this.Database.Open())
        {
            db.UpdateOnly(
                () => new Topic { Flags = (int)TopicFlags.Flags.IsLocked },
                t => t.ID == this.topicId);
        }

        (await this.Service.ReplyAsync(this.Actors.Member, Reply())).Failure.Should().Be(ServiceFailure.AccessDenied);
        (await this.Service.ReplyAsync(this.Actors.Moderator, Reply())).Succeeded.Should().BeTrue();
    }

    [Test]
    public async Task Reply_To_An_Unknown_Topic_Is_Not_Found()
    {
        (await this.Service.ReplyAsync(this.Actors.Member, Reply() with { TopicId = 99999 })).Failure.Should()
            .Be(ServiceFailure.NotFound);
    }

    [Test]
    public async Task Guest_Reply_Is_Saved_With_The_Guest_Name()
    {
        this.Database.AddForumAccess(this.Actors.GuestId, this.Actors.ForumId, TestDatabase.MemberAccess);

        var result = await this.Service.ReplyAsync(this.Actors.Guest, Reply() with { GuestName = "Visitor" });

        result.Value.Message.UserName.Should().Be("Visitor");
        this.activityStream.DidNotReceiveWithAnyArgs().AddReplyToStream(null, 0, 0, null, null);
    }

    [Test]
    public async Task QuickReply_Validates_And_Posts()
    {
        (await this.Service.QuickReplyAsync(this.Actors.Member, new QuickReplyCommand(this.topicId, string.Empty, false)))
            .Error.Should().BeEquivalentTo(new { Page = "POSTS", Tag = "EMPTY_MESSAGE" });

        var result = await this.Service.QuickReplyAsync(
                         this.Actors.Member,
                         new QuickReplyCommand(this.topicId, "Quick <b>text</b>", true));

        result.Value.Message.MessageText.Should().Be("Quick text");
        (await this.Board.Current.GetRepository<WatchTopic>().CheckAsync(this.Actors.MemberId, this.topicId)).Should()
            .NotBeNull();
    }

    [Test]
    public async Task QuickReply_Needs_Reply_Access()
    {
        (await this.Service.QuickReplyAsync(this.Actors.Guest, new QuickReplyCommand(this.topicId, "x", false)))
            .Error.Should().BeEquivalentTo(new { Page = "INFO", Tag = "ACCESSDENIED" });
    }

    [Test]
    public async Task Edit_Own_Message_Updates_Text_And_Subject()
    {
        this.Database.AddForumAccess(this.Actors.MemberId, this.Actors.ForumId, AccessFlags.Flags.EditAccess);
        var messageId = this.Board.Current.GetRepository<Message>().GetSingle(m => m.TopicID == this.topicId).ID;

        var result = await this.Service.EditAsync(this.Actors.Member, Edit(messageId, "Changed subject"));

        result.Succeeded.Should().BeTrue();

        var message = await this.Board.Current.GetRepository<Message>().GetByIdAsync(messageId);
        message.MessageText.Should().Be("Edited text");

        (await this.Board.Current.GetRepository<Topic>().GetByIdAsync(this.topicId)).TopicName.Should()
            .Be("Changed subject");
    }

    [Test]
    public async Task Edit_Message_Of_Another_User_Only_For_Moderators()
    {
        var messageId = this.Database.AddMessage(this.topicId, this.Actors.AdminId, "Admin text");

        (await this.Service.CanEditAsync(this.Actors.Member, messageId)).Should().BeFalse();
        (await this.Service.EditAsync(this.Actors.Member, Edit(messageId))).Failure.Should()
            .Be(ServiceFailure.AccessDenied);
        (await this.Service.EditAsync(this.Actors.Moderator, Edit(messageId))).Succeeded.Should().BeTrue();
    }

    [Test]
    [Description("The author (with the edit access) or a moderator makes a post a wiki post and a normal post again; other members and guests do not")]
    public async Task Toggle_Wiki_Test()
    {
        this.Database.AddForumAccess(this.Actors.MemberId, this.Actors.ForumId, AccessFlags.Flags.EditAccess);
        var messageId = this.Board.Current.GetRepository<Message>().GetSingle(m => m.TopicID == this.topicId).ID;
        var other = this.WikiEditor();

        (await this.Service.ToggleWikiAsync(other, messageId)).Failure.Should().Be(ServiceFailure.AccessDenied);
        (await this.Service.ToggleWikiAsync(this.Actors.Guest, messageId)).Failure.Should().Be(ServiceFailure.AccessDenied);

        (await this.Service.ToggleWikiAsync(this.Actors.Member, messageId)).Value.Should().BeTrue();
        (await this.Board.Current.GetRepository<Message>().GetByIdAsync(messageId)).MessageFlags.IsWiki.Should().BeTrue();

        (await this.Service.ToggleWikiAsync(this.Actors.Moderator, messageId)).Value.Should().BeFalse();
        (await this.Board.Current.GetRepository<Message>().GetByIdAsync(messageId)).MessageFlags.IsWiki.Should().BeFalse();
    }

    [Test]
    [Description("A member with the reply and edit access edits a wiki post: not a moderator change, the subject of the topic stays; not in a locked topic")]
    public async Task Edit_Wiki_Post_Test()
    {
        var messageId = this.Board.Current.GetRepository<Message>().GetSingle(m => m.TopicID == this.topicId).ID;
        var other = this.WikiEditor();

        (await this.Service.CanEditAsync(other, messageId)).Should().BeFalse("not a wiki post yet");

        await this.Service.ToggleWikiAsync(this.Actors.Moderator, messageId);

        (await this.Service.CanEditAsync(other, messageId)).Should().BeTrue();

        var result = await this.Service.EditAsync(other, Edit(messageId, "Subject of the wiki editor"));

        result.Succeeded.Should().BeTrue();

        var message = await this.Board.Current.GetRepository<Message>().GetByIdAsync(messageId);

        message.MessageText.Should().Be("Edited text");
        message.IsModeratorChanged.Should().BeFalse();
        message.EditedBy.Should().Be(other.UserId);
        message.MessageFlags.IsWiki.Should().BeTrue();

        (await this.Board.Current.GetRepository<Topic>().GetByIdAsync(this.topicId)).TopicName.Should()
            .Be("Existing topic", "only the topic starter and the moderators change the subject");

        await this.Board.Current.GetRepository<Topic>().UpdateOnlyAsync(
            () => new Topic { Flags = (int)TopicFlags.Flags.IsLocked },
            t => t.ID == this.topicId);

        (await this.Service.CanEditAsync(other, messageId)).Should().BeFalse("the topic is locked");
    }

    [Test]
    [Description("A new member posts no links (also not by editing) and only the posts a day of the board; moderators are never new")]
    public async Task New_Member_Limits_Test()
    {
        this.Board.BoardSettings.NewMemberPosts = 10;
        this.Board.BoardSettings.NewMemberNoLinks = true;
        this.Board.BoardSettings.NewMemberPostsPerDay = 1;

        var withLink = new ReplyCommand(this.topicId, null, "see https://example.com", false, false, null);

        var refused = await this.Service.ReplyAsync(this.Actors.Member, withLink);

        refused.Succeeded.Should().BeFalse();
        refused.Error.Tag.Should().Be("NO_LINKS");

        (await this.Service.ReplyAsync(this.Actors.Moderator, withLink)).Succeeded.Should().BeTrue("moderators are never new members");

        // the member wrote the first post of the topic today: the posts a day are used up
        var perDay = await this.Service.ReplyAsync(this.Actors.Member, this.Reply());

        perDay.Succeeded.Should().BeFalse();
        perDay.Error.Tag.Should().Be("POSTS_PER_DAY");

        this.Database.AddForumAccess(this.Actors.MemberId, this.Actors.ForumId, AccessFlags.Flags.EditAccess);
        var messageId = this.Board.Current.GetRepository<Message>().GetSingle(m => m.TopicID == this.topicId && m.UserID == this.Actors.MemberId).ID;

        var edit = await this.Service.EditAsync(
                       this.Actors.Member,
                       new EditMessageCommand(messageId, "Existing topic", null, null, "now with www.example.com", 0, "typo", false, false, null, null));

        edit.Succeeded.Should().BeFalse();
        edit.Error.Tag.Should().Be("NO_LINKS");
    }

    [Test]
    public async Task Edit_Needs_The_Edit_Access()
    {
        var messageId = this.Board.Current.GetRepository<Message>().GetSingle(m => m.TopicID == this.topicId).ID;

        // the member has no edit access in the forum (TestDatabase.MemberAccess)
        var memberWithoutEdit = new ForumActor { UserId = this.Actors.MemberId, User = this.Actors.Member.User };

        (await this.Service.CanEditAsync(memberWithoutEdit, messageId)).Should().BeFalse();
    }

    [Test]
    public async Task Edit_Validates_The_Subject()
    {
        var messageId = this.Board.Current.GetRepository<Message>().GetSingle(m => m.TopicID == this.topicId).ID;
        this.Database.AddTopic(this.Actors.ForumId, this.Actors.AdminId, "Other topic");

        (await this.Service.ValidateEditAsync(this.Actors.Member, Edit(messageId, string.Empty))).Result.Error.Tag
            .Should().Be("NEED_SUBJECT");
        (await this.Service.ValidateEditAsync(this.Actors.Member, Edit(messageId, "other TOPIC"))).Result.Error.Tag
            .Should().Be("SUBJECT_EXISTS");
        (await this.Service.ValidateEditAsync(this.Actors.Member, Edit(messageId, "Existing topic"))).Result.Succeeded
            .Should().BeTrue();
    }

    [Test]
    public async Task Edit_Flagged_As_Spam_Needs_Approval()
    {
        this.Database.AddForumAccess(this.Actors.MemberId, this.Actors.ForumId, AccessFlags.Flags.EditAccess);
        var messageId = this.Board.Current.GetRepository<Message>().GetSingle(m => m.TopicID == this.topicId).ID;
        this.DetectSpam(SpamPostHandling.FlagMessageUnapproved);

        var result = await this.Service.EditAsync(this.Actors.Member, Edit(messageId));

        result.Value.NeedsApproval.Should().BeTrue();
        await this.Board.Notifications.Received(1)
            .ToModeratorsThatMessageNeedsApprovalAsync(this.Actors.ForumId, messageId, true);
    }

    /// <inheritdoc />
    protected override void RegisterServices(ContainerBuilder builder)
    {
        this.spamCheck = Substitute.For<ISpamCheck>();
        this.aspNetUsers = Substitute.For<IAspNetUsersHelper>();
        this.activityStream = Substitute.For<IActivityStream>();

        var displayName = Substitute.For<IUserDisplayName>();

        builder.RegisterType<PostingService>().As<IPostingService>().InstancePerLifetimeScope();
        builder.RegisterInstance(this.spamCheck).As<ISpamCheck>();
        builder.RegisterInstance(this.aspNetUsers).As<IAspNetUsersHelper>();
        builder.RegisterInstance(this.activityStream).As<IActivityStream>();
        builder.RegisterInstance(displayName).As<IUserDisplayName>();
    }

    private NewTopicCommand NewTopic(bool watch = false, string tags = null)
    {
        return new NewTopicCommand(
            this.Actors.ForumId,
            "New subject",
            "Description",
            null,
            "Some text",
            0,
            false,
            watch,
            null,
            tags);
    }

    private ReplyCommand Reply(bool watch = false)
    {
        return new ReplyCommand(this.topicId, null, "Some text", false, watch, null);
    }

    private IForumActor WikiEditor()
    {
        var userId = this.Database.AddUser("Wiki editor");

        this.Database.AddForumAccess(userId, this.Actors.ForumId, TestDatabase.MemberAccess | AccessFlags.Flags.EditAccess);

        return this.Resolve<IForumActorFactory>().ForUser(userId);
    }

    private static EditMessageCommand Edit(int messageId, string subject = "Existing topic")
    {
        return new EditMessageCommand(messageId, subject, null, null, "Edited text", 0, "typo", false, false, null, null);
    }

    private void LockForum()
    {
        using var db = this.Database.Open();

        db.UpdateOnly(
            () => new Forum { Flags = (int)ForumFlags.Flags.IsLocked },
            f => f.ID == this.Actors.ForumId);
    }

    private void ModerateForum(Action<Forum> configure = null)
    {
        using var db = this.Database.Open();

        var forum = db.SingleById<Forum>(this.Actors.ForumId);
        forum.Flags = (int)ForumFlags.Flags.IsModerated;
        configure?.Invoke(forum);

        db.Update(forum);
    }

    private void DetectSpam(SpamPostHandling handling)
    {
        this.Board.BoardSettings.SpamMessageHandling = (int)handling;

        this.spamCheck.CheckPostForSpam(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                out Arg.Any<string>())
            .Returns(
                call =>
                {
                    call[4] = "test spam";
                    return true;
                });
    }
}
