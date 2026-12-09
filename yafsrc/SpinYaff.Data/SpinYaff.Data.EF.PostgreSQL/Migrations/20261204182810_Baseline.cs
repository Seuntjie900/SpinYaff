using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using SpinYaff.Data.EF.Migrations;

#nullable disable

namespace SpinYaff.Data.EF.PostgreSQL.Migrations
{
    /// <inheritdoc />
    internal partial class Baseline : YafMigration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "{YafQ}Achievement",
                columns: table => new
                {
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    AchievementID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    TextKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Icon = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Threshold = table.Column<int>(type: "integer", nullable: false),
                    ExtraType = table.Column<int>(type: "integer", nullable: true),
                    ExtraThreshold = table.Column<int>(type: "integer", nullable: true),
                    Points = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    Rarity = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Achievement_pkey", x => x.AchievementID);
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}ActiveAccess",
                columns: table => new
                {
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    DeleteAccess = table.Column<bool>(type: "boolean", nullable: false),
                    EditAccess = table.Column<bool>(type: "boolean", nullable: false),
                    ForumID = table.Column<int>(type: "integer", nullable: false),
                    IsAdmin = table.Column<bool>(type: "boolean", nullable: false),
                    IsForumModerator = table.Column<bool>(type: "boolean", nullable: false),
                    IsGuestX = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsModerator = table.Column<bool>(type: "boolean", nullable: false),
                    LastActive = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ModeratorAccess = table.Column<bool>(type: "boolean", nullable: false),
                    PollAccess = table.Column<bool>(type: "boolean", nullable: false),
                    PostAccess = table.Column<bool>(type: "boolean", nullable: false),
                    PriorityAccess = table.Column<bool>(type: "boolean", nullable: false),
                    ReadAccess = table.Column<bool>(type: "boolean", nullable: false),
                    ReplyAccess = table.Column<bool>(type: "boolean", nullable: false),
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    VoteAccess = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}activeaccess_pkey", x => new { x.UserID, x.ForumID });
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Activity",
                columns: table => new
                {
                    ID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    Created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Flags = table.Column<int>(type: "integer", nullable: false),
                    TopicID = table.Column<int>(type: "integer", nullable: true),
                    MessageID = table.Column<int>(type: "integer", nullable: true),
                    FromUserID = table.Column<int>(type: "integer", nullable: true),
                    AchievementID = table.Column<int>(type: "integer", nullable: true),
                    Notification = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    TypeKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    EntityType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    EntityKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    Url = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    Data = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Activity_pkey", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(56)", maxLength: 56, nullable: false),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}AspNetRoles_pkey", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(56)", maxLength: 56, nullable: false),
                    UserName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Email = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EmailConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    PasswordHash = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SecurityStamp = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PhoneNumber = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    LockoutEndDateUtc = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "integer", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    MobileAlias = table.Column<string>(type: "text", nullable: true),
                    IsAnonymous = table.Column<bool>(type: "boolean", nullable: false),
                    LastActivityDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    MobilePIN = table.Column<string>(type: "text", nullable: true),
                    LoweredEmail = table.Column<string>(type: "text", nullable: true),
                    LoweredUserName = table.Column<string>(type: "text", nullable: true),
                    IsApproved = table.Column<bool>(type: "boolean", nullable: false),
                    IsLockedOut = table.Column<bool>(type: "boolean", nullable: false),
                    CreateDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LastLoginDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LastPasswordChangedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LastLockoutDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    FailedPasswordAttemptCount = table.Column<int>(type: "integer", nullable: false),
                    FailedPasswordAttemptWindowStart = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    FailedPasswordAnswerAttemptCount = table.Column<int>(type: "integer", nullable: false),
                    FailedPasswordAnswerAttemptWindowStart = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    Comment = table.Column<string>(type: "text", nullable: true),
                    Profile_Birthday = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    Profile_Blog = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Profile_Gender = table.Column<int>(type: "integer", nullable: false),
                    Profile_Homepage = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Profile_Interests = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Profile_Location = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Profile_Country = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    Profile_Region = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Profile_City = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Profile_Occupation = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    Profile_RealName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}AspNetUsers_pkey", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Board",
                columns: table => new
                {
                    BoardID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Board_pkey", x => x.BoardID);
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}EventLog",
                columns: table => new
                {
                    EventLogID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    EventTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    UserID = table.Column<int>(type: "integer", nullable: true),
                    BoardID = table.Column<int>(type: "integer", nullable: true),
                    Source = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    Type = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}EventLog_pkey", x => x.EventLogID);
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}IgnoreUser",
                columns: table => new
                {
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    IgnoredUserID = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}ignoreuser_pkey", x => new { x.UserID, x.IgnoredUserID });
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Medal",
                columns: table => new
                {
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    MedalID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    Message = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    MedalURL = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Flags = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Medal_pkey", x => x.MedalID);
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}MessageReported",
                columns: table => new
                {
                    MessageID = table.Column<int>(type: "integer", nullable: false),
                    Message = table.Column<string>(type: "text", nullable: true),
                    Resolved = table.Column<bool>(type: "boolean", nullable: true),
                    ResolvedBy = table.Column<int>(type: "integer", nullable: true),
                    ResolvedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}MessageReported_pkey", x => x.MessageID);
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Poll",
                columns: table => new
                {
                    PollID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    Question = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Closes = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    UserID = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    ObjectPath = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Flags = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Poll_pkey", x => x.PollID);
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Replace_Words",
                columns: table => new
                {
                    ID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    BoardID = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    BadWord = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    GoodWord = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Replace_Words_pkey", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Spam_Words",
                columns: table => new
                {
                    ID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    SpamWord = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Spam_Words_pkey", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}UserAlbum",
                columns: table => new
                {
                    AlbumID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    CoverImageID = table.Column<int>(type: "integer", nullable: true),
                    Updated = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}UserAlbum_pkey", x => x.AlbumID);
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}AspNetUserClaims",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "character varying(56)", maxLength: 56, nullable: false),
                    ClaimValue = table.Column<string>(type: "text", nullable: true),
                    ClaimType = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}AspNetUserClaims_pkey", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_{YafQ}AspNetUserClaims_{YafQ}AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "{YafQ}AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}AspNetUserLogins",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "character varying(56)", maxLength: 56, nullable: false),
                    LoginProvider = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ProviderKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}aspnetuserlogins_pkey", x => new { x.UserId, x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_{YafQ}AspNetUserLogins_{YafQ}AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "{YafQ}AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "character varying(56)", maxLength: 56, nullable: false),
                    RoleId = table.Column<string>(type: "character varying(56)", maxLength: 56, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}aspnetuserroles_pkey", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_{YafQ}AspNetUserRoles_{YafQ}AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "{YafQ}AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_{YafQ}AspNetUserRoles_{YafQ}AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "{YafQ}AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}AccessMask",
                columns: table => new
                {
                    AccessMaskID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    Flags = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}AccessMask_pkey", x => x.AccessMaskID);
                    table.ForeignKey(
                        name: "FK_{YafQ}AccessMask_{YafQ}Board_BoardID",
                        column: x => x.BoardID,
                        principalTable: "{YafQ}Board",
                        principalColumn: "BoardID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}BannedCountry",
                columns: table => new
                {
                    ID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    Country = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}BannedCountry_pkey", x => x.ID);
                    table.ForeignKey(
                        name: "FK_{YafQ}BannedCountry_{YafQ}Board_BoardID",
                        column: x => x.BoardID,
                        principalTable: "{YafQ}Board",
                        principalColumn: "BoardID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}BannedEmail",
                columns: table => new
                {
                    ID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    Mask = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Since = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Reason = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}BannedEmail_pkey", x => x.ID);
                    table.ForeignKey(
                        name: "FK_{YafQ}BannedEmail_{YafQ}Board_BoardID",
                        column: x => x.BoardID,
                        principalTable: "{YafQ}Board",
                        principalColumn: "BoardID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}BannedIP",
                columns: table => new
                {
                    ID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    Mask = table.Column<string>(type: "character varying(56)", maxLength: 56, nullable: false),
                    Since = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Reason = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    UserID = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}BannedIP_pkey", x => x.ID);
                    table.ForeignKey(
                        name: "FK_{YafQ}BannedIP_{YafQ}Board_BoardID",
                        column: x => x.BoardID,
                        principalTable: "{YafQ}Board",
                        principalColumn: "BoardID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}BannedName",
                columns: table => new
                {
                    ID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    Mask = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Since = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Reason = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}BannedName_pkey", x => x.ID);
                    table.ForeignKey(
                        name: "FK_{YafQ}BannedName_{YafQ}Board_BoardID",
                        column: x => x.BoardID,
                        principalTable: "{YafQ}Board",
                        principalColumn: "BoardID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}BannedUserAgent",
                columns: table => new
                {
                    ID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    UserAgent = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}BannedUserAgent_pkey", x => x.ID);
                    table.ForeignKey(
                        name: "FK_{YafQ}BannedUserAgent_{YafQ}Board_BoardID",
                        column: x => x.BoardID,
                        principalTable: "{YafQ}Board",
                        principalColumn: "BoardID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}BBCode",
                columns: table => new
                {
                    BBCodeID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    OnClickJS = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    DisplayJS = table.Column<string>(type: "text", nullable: true),
                    EditJS = table.Column<string>(type: "text", nullable: true),
                    DisplayCSS = table.Column<string>(type: "text", nullable: true),
                    SearchRegex = table.Column<string>(type: "text", nullable: true),
                    ReplaceRegex = table.Column<string>(type: "text", nullable: true),
                    Variables = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    UseModule = table.Column<bool>(type: "boolean", nullable: true),
                    UseToolbar = table.Column<bool>(type: "boolean", nullable: true),
                    ModuleClass = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    ExecOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}BBCode_pkey", x => x.BBCodeID);
                    table.ForeignKey(
                        name: "FK_{YafQ}BBCode_{YafQ}Board_BoardID",
                        column: x => x.BoardID,
                        principalTable: "{YafQ}Board",
                        principalColumn: "BoardID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Category",
                columns: table => new
                {
                    CategoryID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    CategoryImage = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Flags = table.Column<int>(type: "integer", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Category_pkey", x => x.CategoryID);
                    table.ForeignKey(
                        name: "FK_{YafQ}Category_{YafQ}Board_BoardID",
                        column: x => x.BoardID,
                        principalTable: "{YafQ}Board",
                        principalColumn: "BoardID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Group",
                columns: table => new
                {
                    GroupID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Flags = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    Style = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    Description = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    UsrSigChars = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    UsrSigBBCodes = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    UsrAlbums = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    UsrAlbumImages = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Group_pkey", x => x.GroupID);
                    table.ForeignKey(
                        name: "FK_{YafQ}Group_{YafQ}Board_BoardID",
                        column: x => x.BoardID,
                        principalTable: "{YafQ}Board",
                        principalColumn: "BoardID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}ProfileDefinition",
                columns: table => new
                {
                    ProfileDefinitionID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    DataType = table.Column<string>(type: "text", nullable: false),
                    DefaultValue = table.Column<string>(type: "text", nullable: false),
                    Required = table.Column<bool>(type: "boolean", nullable: false),
                    Length = table.Column<int>(type: "integer", nullable: false),
                    ShowInUserInfo = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    ShowOnRegisterPage = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("uc_{yafq}profiledefinition_id", x => x.ProfileDefinitionID);
                    table.ForeignKey(
                        name: "FK_{YafQ}ProfileDefinition_{YafQ}Board_BoardID",
                        column: x => x.BoardID,
                        principalTable: "{YafQ}Board",
                        principalColumn: "BoardID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Rank",
                columns: table => new
                {
                    RankID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    MinPosts = table.Column<int>(type: "integer", nullable: true),
                    Flags = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    Style = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    Description = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    UsrSigChars = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    UsrSigBBCodes = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    UsrAlbums = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    UsrAlbumImages = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Rank_pkey", x => x.RankID);
                    table.ForeignKey(
                        name: "FK_{YafQ}Rank_{YafQ}Board_BoardID",
                        column: x => x.BoardID,
                        principalTable: "{YafQ}Board",
                        principalColumn: "BoardID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Registry",
                columns: table => new
                {
                    RegistryID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Value = table.Column<string>(type: "text", nullable: true),
                    BoardID = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Registry_pkey", x => x.RegistryID);
                    table.ForeignKey(
                        name: "FK_{YafQ}Registry_{YafQ}Board_BoardID",
                        column: x => x.BoardID,
                        principalTable: "{YafQ}Board",
                        principalColumn: "BoardID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Tag",
                columns: table => new
                {
                    TagID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    TagName = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Tag_pkey", x => x.TagID);
                    table.ForeignKey(
                        name: "FK_{YafQ}Tag_{YafQ}Board_BoardID",
                        column: x => x.BoardID,
                        principalTable: "{YafQ}Board",
                        principalColumn: "BoardID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}MessageReportedAudit",
                columns: table => new
                {
                    LogID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    UserID = table.Column<int>(type: "integer", nullable: true),
                    MessageID = table.Column<int>(type: "integer", nullable: false),
                    Reported = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ReportedNumber = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    ReportText = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}MessageReportedAudit_pkey", x => x.LogID);
                    table.ForeignKey(
                        name: "FK_{YafQ}MessageReportedAudit_{YafQ}MessageReported_MessageID",
                        column: x => x.MessageID,
                        principalTable: "{YafQ}MessageReported",
                        principalColumn: "MessageID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Choice",
                columns: table => new
                {
                    ChoiceID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    PollID = table.Column<int>(type: "integer", nullable: false),
                    Choice = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Votes = table.Column<int>(type: "integer", nullable: false),
                    ObjectPath = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Choice_pkey", x => x.ChoiceID);
                    table.ForeignKey(
                        name: "FK_{YafQ}Choice_{YafQ}Poll_PollID",
                        column: x => x.PollID,
                        principalTable: "{YafQ}Poll",
                        principalColumn: "PollID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}PollVote",
                columns: table => new
                {
                    PollVoteID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    PollID = table.Column<int>(type: "integer", nullable: false),
                    UserID = table.Column<int>(type: "integer", nullable: true),
                    ChoiceID = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}PollVote_pkey", x => x.PollVoteID);
                    table.ForeignKey(
                        name: "FK_{YafQ}PollVote_{YafQ}Poll_PollID",
                        column: x => x.PollID,
                        principalTable: "{YafQ}Poll",
                        principalColumn: "PollID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}UserAlbumImage",
                columns: table => new
                {
                    ImageID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    AlbumID = table.Column<int>(type: "integer", nullable: false),
                    Caption = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Bytes = table.Column<int>(type: "integer", nullable: false),
                    ContentType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Uploaded = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Downloads = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}UserAlbumImage_pkey", x => x.ImageID);
                    table.ForeignKey(
                        name: "FK_{YafQ}UserAlbumImage_{YafQ}UserAlbum_AlbumID",
                        column: x => x.AlbumID,
                        principalTable: "{YafQ}UserAlbum",
                        principalColumn: "AlbumID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}GroupMedal",
                columns: table => new
                {
                    GroupID = table.Column<int>(type: "integer", nullable: false),
                    MedalID = table.Column<int>(type: "integer", nullable: false),
                    Message = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Hide = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false, defaultValue: 255)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}groupmedal_pkey", x => new { x.MedalID, x.GroupID });
                    table.ForeignKey(
                        name: "FK_{YafQ}GroupMedal_{YafQ}Group_GroupID",
                        column: x => x.GroupID,
                        principalTable: "{YafQ}Group",
                        principalColumn: "GroupID");
                    table.ForeignKey(
                        name: "FK_{YafQ}GroupMedal_{YafQ}Medal_MedalID",
                        column: x => x.MedalID,
                        principalTable: "{YafQ}Medal",
                        principalColumn: "MedalID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}GroupPageAccess",
                columns: table => new
                {
                    GroupID = table.Column<int>(type: "integer", nullable: false),
                    PageName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}grouppageaccess_pkey", x => new { x.GroupID, x.PageName });
                    table.ForeignKey(
                        name: "FK_{YafQ}GroupPageAccess_{YafQ}Group_GroupID",
                        column: x => x.GroupID,
                        principalTable: "{YafQ}Group",
                        principalColumn: "GroupID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}User",
                columns: table => new
                {
                    UserID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    ProviderUserKey = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Joined = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastVisit = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    IP = table.Column<string>(type: "character varying(39)", maxLength: 39, nullable: true),
                    NumPosts = table.Column<int>(type: "integer", nullable: false),
                    TimeZone = table.Column<string>(type: "text", nullable: true),
                    Avatar = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Signature = table.Column<string>(type: "text", nullable: true),
                    AvatarImage = table.Column<byte[]>(type: "bytea", nullable: true),
                    AvatarImageType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    RankID = table.Column<int>(type: "integer", nullable: false),
                    Suspended = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LanguageFile = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ThemeFile = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AutoWatchTopics = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    DailyDigest = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    Activity = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    NotificationType = table.Column<int>(type: "integer", nullable: true, defaultValue: 10),
                    Flags = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    BlockFlags = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    Points = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    Culture = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    UserStyle = table.Column<string>(type: "character varying(510)", maxLength: 510, nullable: true),
                    SuspendedReason = table.Column<string>(type: "text", nullable: true),
                    SuspendedBy = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    PageSize = table.Column<int>(type: "integer", nullable: false, defaultValue: 5)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}User_pkey", x => x.UserID);
                    table.ForeignKey(
                        name: "FK_{YafQ}User_{YafQ}Board_BoardID",
                        column: x => x.BoardID,
                        principalTable: "{YafQ}Board",
                        principalColumn: "BoardID");
                    table.ForeignKey(
                        name: "FK_{YafQ}User_{YafQ}Rank_RankID",
                        column: x => x.RankID,
                        principalTable: "{YafQ}Rank",
                        principalColumn: "RankID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}AdminPageUserAccess",
                columns: table => new
                {
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    PageName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}adminpageuseraccess_pkey", x => new { x.UserID, x.PageName });
                    table.ForeignKey(
                        name: "FK_{YafQ}AdminPageUserAccess_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Attachment",
                columns: table => new
                {
                    AttachmentID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    MessageID = table.Column<int>(type: "integer", nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Bytes = table.Column<int>(type: "integer", nullable: false),
                    UserID = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    ContentType = table.Column<string>(type: "text", nullable: true),
                    Downloads = table.Column<int>(type: "integer", nullable: false),
                    FileData = table.Column<byte[]>(type: "bytea", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Attachment_pkey", x => x.AttachmentID);
                    table.ForeignKey(
                        name: "FK_{YafQ}Attachment_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Buddy",
                columns: table => new
                {
                    ID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    FromUserID = table.Column<int>(type: "integer", nullable: false),
                    ToUserID = table.Column<int>(type: "integer", nullable: false),
                    Approved = table.Column<bool>(type: "boolean", nullable: false),
                    Requested = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Buddy_pkey", x => x.ID);
                    table.ForeignKey(
                        name: "FK_{YafQ}Buddy_{YafQ}User_FromUserID",
                        column: x => x.FromUserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}CheckEmail",
                columns: table => new
                {
                    CheckEmailID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    Email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Hash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}CheckEmail_pkey", x => x.CheckEmailID);
                    table.ForeignKey(
                        name: "FK_{YafQ}CheckEmail_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}DeviceSubscription",
                columns: table => new
                {
                    Device = table.Column<string>(type: "text", nullable: false),
                    UserAgent = table.Column<string>(type: "text", nullable: false),
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    EndPoint = table.Column<string>(type: "text", nullable: false),
                    P256dh = table.Column<string>(type: "text", nullable: false),
                    Auth = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}devicesubscription_pkey", x => new { x.UserID, x.Device });
                    table.ForeignKey(
                        name: "FK_{YafQ}DeviceSubscription_{YafQ}Board_BoardID",
                        column: x => x.BoardID,
                        principalTable: "{YafQ}Board",
                        principalColumn: "BoardID");
                    table.ForeignKey(
                        name: "FK_{YafQ}DeviceSubscription_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Forum",
                columns: table => new
                {
                    ForumID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    CategoryID = table.Column<int>(type: "integer", nullable: false),
                    ParentID = table.Column<int>(type: "integer", nullable: true),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    LastPosted = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LastTopicID = table.Column<int>(type: "integer", nullable: true),
                    LastMessageID = table.Column<int>(type: "integer", nullable: true),
                    LastUserID = table.Column<int>(type: "integer", nullable: true),
                    LastUserName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    LastUserDisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    NumTopics = table.Column<int>(type: "integer", nullable: false),
                    NumPosts = table.Column<int>(type: "integer", nullable: false),
                    RemoteURL = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Flags = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    ThemeURL = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ImageURL = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    Styles = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    UserID = table.Column<int>(type: "integer", nullable: true),
                    ModeratedPostCount = table.Column<int>(type: "integer", nullable: true),
                    IsModeratedNewTopicOnly = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Forum_pkey", x => x.ForumID);
                    table.ForeignKey(
                        name: "FK_{YafQ}Forum_{YafQ}Category_CategoryID",
                        column: x => x.CategoryID,
                        principalTable: "{YafQ}Category",
                        principalColumn: "CategoryID");
                    table.ForeignKey(
                        name: "FK_{YafQ}Forum_{YafQ}Forum_ParentID",
                        column: x => x.ParentID,
                        principalTable: "{YafQ}Forum",
                        principalColumn: "ForumID");
                    table.ForeignKey(
                        name: "FK_{YafQ}Forum_{YafQ}User_LastUserID",
                        column: x => x.LastUserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}PrivateMessage",
                columns: table => new
                {
                    PMessageID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    FromUserId = table.Column<int>(type: "integer", nullable: false),
                    ToUserId = table.Column<int>(type: "integer", nullable: false),
                    Created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Body = table.Column<string>(type: "text", nullable: true),
                    Flags = table.Column<int>(type: "integer", nullable: false, defaultValue: 23)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}PrivateMessage_pkey", x => x.PMessageID);
                    table.ForeignKey(
                        name: "FK_{YafQ}PrivateMessage_{YafQ}User_FromUserId",
                        column: x => x.FromUserId,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                    table.ForeignKey(
                        name: "FK_{YafQ}PrivateMessage_{YafQ}User_ToUserId",
                        column: x => x.ToUserId,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}ProfileCustom",
                columns: table => new
                {
                    ProfileDefinitionID = table.Column<int>(type: "integer", nullable: false),
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    Value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}profilecustom_pkey", x => new { x.ProfileDefinitionID, x.UserID });
                    table.ForeignKey(
                        name: "FK_{YafQ}ProfileCustom_{YafQ}ProfileDefinition_ProfileDefinitionID",
                        column: x => x.ProfileDefinitionID,
                        principalTable: "{YafQ}ProfileDefinition",
                        principalColumn: "ProfileDefinitionID");
                    table.ForeignKey(
                        name: "FK_{YafQ}ProfileCustom_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}ReputationVote",
                columns: table => new
                {
                    ReputationFromUserID = table.Column<int>(type: "integer", nullable: false),
                    ReputationToUserID = table.Column<int>(type: "integer", nullable: false),
                    VoteDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}reputationvote_pkey", x => new { x.ReputationFromUserID, x.ReputationToUserID });
                    table.ForeignKey(
                        name: "FK_{YafQ}ReputationVote_{YafQ}User_ReputationFromUserID",
                        column: x => x.ReputationFromUserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                    table.ForeignKey(
                        name: "FK_{YafQ}ReputationVote_{YafQ}User_ReputationToUserID",
                        column: x => x.ReputationToUserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Thanks",
                columns: table => new
                {
                    ThanksID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    ThanksFromUserID = table.Column<int>(type: "integer", nullable: false),
                    ThanksToUserID = table.Column<int>(type: "integer", nullable: false),
                    MessageID = table.Column<int>(type: "integer", nullable: false),
                    ThanksDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Reaction = table.Column<int>(type: "integer", nullable: false, defaultValue: 2)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Thanks_pkey", x => x.ThanksID);
                    table.ForeignKey(
                        name: "FK_{YafQ}Thanks_{YafQ}User_ThanksFromUserID",
                        column: x => x.ThanksFromUserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}UserAchievement",
                columns: table => new
                {
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    AchievementID = table.Column<int>(type: "integer", nullable: false),
                    DateAwarded = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Seen = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    Featured = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}userachievement_pkey", x => new { x.AchievementID, x.UserID });
                    table.ForeignKey(
                        name: "FK_{YafQ}UserAchievement_{YafQ}Achievement_AchievementID",
                        column: x => x.AchievementID,
                        principalTable: "{YafQ}Achievement",
                        principalColumn: "AchievementID");
                    table.ForeignKey(
                        name: "FK_{YafQ}UserAchievement_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}UserGroup",
                columns: table => new
                {
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    GroupID = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}usergroup_pkey", x => new { x.UserID, x.GroupID });
                    table.ForeignKey(
                        name: "FK_{YafQ}UserGroup_{YafQ}Group_GroupID",
                        column: x => x.GroupID,
                        principalTable: "{YafQ}Group",
                        principalColumn: "GroupID");
                    table.ForeignKey(
                        name: "FK_{YafQ}UserGroup_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}UserMedal",
                columns: table => new
                {
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    MedalID = table.Column<int>(type: "integer", nullable: false),
                    Message = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Hide = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false, defaultValue: 255),
                    DateAwarded = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}usermedal_pkey", x => new { x.MedalID, x.UserID });
                    table.ForeignKey(
                        name: "FK_{YafQ}UserMedal_{YafQ}Medal_MedalID",
                        column: x => x.MedalID,
                        principalTable: "{YafQ}Medal",
                        principalColumn: "MedalID");
                    table.ForeignKey(
                        name: "FK_{YafQ}UserMedal_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}UserNotificationPreference",
                columns: table => new
                {
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    TypeKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Channels = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}usernotificationpreference_pkey", x => new { x.UserID, x.TypeKey });
                    table.ForeignKey(
                        name: "FK_{YafQ}UserNotificationPreference_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}ForumAccess",
                columns: table => new
                {
                    GroupID = table.Column<int>(type: "integer", nullable: false),
                    ForumID = table.Column<int>(type: "integer", nullable: false),
                    AccessMaskID = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}forumaccess_pkey", x => new { x.GroupID, x.ForumID });
                    table.ForeignKey(
                        name: "FK_{YafQ}ForumAccess_{YafQ}AccessMask_AccessMaskID",
                        column: x => x.AccessMaskID,
                        principalTable: "{YafQ}AccessMask",
                        principalColumn: "AccessMaskID");
                    table.ForeignKey(
                        name: "FK_{YafQ}ForumAccess_{YafQ}Forum_ForumID",
                        column: x => x.ForumID,
                        principalTable: "{YafQ}Forum",
                        principalColumn: "ForumID");
                    table.ForeignKey(
                        name: "FK_{YafQ}ForumAccess_{YafQ}Group_GroupID",
                        column: x => x.GroupID,
                        principalTable: "{YafQ}Group",
                        principalColumn: "GroupID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}ForumReadTracking",
                columns: table => new
                {
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    ForumID = table.Column<int>(type: "integer", nullable: false),
                    LastAccessDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}forumreadtracking_pkey", x => new { x.UserID, x.ForumID });
                    table.ForeignKey(
                        name: "FK_{YafQ}ForumReadTracking_{YafQ}Forum_ForumID",
                        column: x => x.ForumID,
                        principalTable: "{YafQ}Forum",
                        principalColumn: "ForumID");
                    table.ForeignKey(
                        name: "FK_{YafQ}ForumReadTracking_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Topic",
                columns: table => new
                {
                    TopicID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    ForumID = table.Column<int>(type: "integer", nullable: false),
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    UserName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Posted = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Topic = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Views = table.Column<int>(type: "integer", nullable: false),
                    Priority = table.Column<int>(type: "integer", nullable: false),
                    PollID = table.Column<int>(type: "integer", nullable: true),
                    TopicMovedID = table.Column<int>(type: "integer", nullable: true),
                    LastPosted = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LastMessageID = table.Column<int>(type: "integer", nullable: true),
                    LastUserID = table.Column<int>(type: "integer", nullable: true),
                    LastUserName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    NumPosts = table.Column<int>(type: "integer", nullable: false),
                    Flags = table.Column<int>(type: "integer", nullable: false),
                    AnswerMessageId = table.Column<int>(type: "integer", nullable: true),
                    LastMessageFlags = table.Column<int>(type: "integer", nullable: true),
                    TopicImage = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Status = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Styles = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    LinkDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    UserDisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    LastUserDisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Topic_pkey", x => x.TopicID);
                    table.ForeignKey(
                        name: "FK_{YafQ}Topic_{YafQ}Forum_ForumID",
                        column: x => x.ForumID,
                        principalTable: "{YafQ}Forum",
                        principalColumn: "ForumID");
                    table.ForeignKey(
                        name: "FK_{YafQ}Topic_{YafQ}Topic_TopicMovedID",
                        column: x => x.TopicMovedID,
                        principalTable: "{YafQ}Topic",
                        principalColumn: "TopicID");
                    table.ForeignKey(
                        name: "FK_{YafQ}Topic_{YafQ}User_LastUserID",
                        column: x => x.LastUserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                    table.ForeignKey(
                        name: "FK_{YafQ}Topic_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}UserForum",
                columns: table => new
                {
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    ForumID = table.Column<int>(type: "integer", nullable: false),
                    AccessMaskID = table.Column<int>(type: "integer", nullable: false),
                    Invited = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Accepted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}userforum_pkey", x => new { x.UserID, x.ForumID });
                    table.ForeignKey(
                        name: "FK_{YafQ}UserForum_{YafQ}AccessMask_AccessMaskID",
                        column: x => x.AccessMaskID,
                        principalTable: "{YafQ}AccessMask",
                        principalColumn: "AccessMaskID");
                    table.ForeignKey(
                        name: "FK_{YafQ}UserForum_{YafQ}Forum_ForumID",
                        column: x => x.ForumID,
                        principalTable: "{YafQ}Forum",
                        principalColumn: "ForumID");
                    table.ForeignKey(
                        name: "FK_{YafQ}UserForum_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}WatchForum",
                columns: table => new
                {
                    WatchForumID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    ForumID = table.Column<int>(type: "integer", nullable: false),
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    Created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}WatchForum_pkey", x => x.WatchForumID);
                    table.ForeignKey(
                        name: "FK_{YafQ}WatchForum_{YafQ}Forum_ForumID",
                        column: x => x.ForumID,
                        principalTable: "{YafQ}Forum",
                        principalColumn: "ForumID");
                    table.ForeignKey(
                        name: "FK_{YafQ}WatchForum_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Active",
                columns: table => new
                {
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    Browser = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Flags = table.Column<int>(type: "integer", nullable: true),
                    ForumID = table.Column<int>(type: "integer", nullable: true),
                    ForumPage = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    IP = table.Column<string>(type: "character varying(39)", maxLength: 39, nullable: false),
                    LastActive = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Referer = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Path = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Country = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Login = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Platform = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    UserAgent = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    SessionID = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TopicID = table.Column<int>(type: "integer", nullable: true),
                    UserID = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}active_pkey", x => new { x.SessionID, x.BoardID });
                    table.ForeignKey(
                        name: "FK_{YafQ}Active_{YafQ}Board_BoardID",
                        column: x => x.BoardID,
                        principalTable: "{YafQ}Board",
                        principalColumn: "BoardID");
                    table.ForeignKey(
                        name: "FK_{YafQ}Active_{YafQ}Forum_ForumID",
                        column: x => x.ForumID,
                        principalTable: "{YafQ}Forum",
                        principalColumn: "ForumID");
                    table.ForeignKey(
                        name: "FK_{YafQ}Active_{YafQ}Topic_TopicID",
                        column: x => x.TopicID,
                        principalTable: "{YafQ}Topic",
                        principalColumn: "TopicID");
                    table.ForeignKey(
                        name: "FK_{YafQ}Active_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}ExternalLink",
                columns: table => new
                {
                    ExternalLinkID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    BoardID = table.Column<int>(type: "integer", nullable: false),
                    ExtensionName = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    EntityType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    EntityKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    TopicID = table.Column<int>(type: "integer", nullable: true),
                    AttachmentID = table.Column<int>(type: "integer", nullable: true),
                    Created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}ExternalLink_pkey", x => x.ExternalLinkID);
                    table.ForeignKey(
                        name: "FK_{YafQ}ExternalLink_{YafQ}Attachment_AttachmentID",
                        column: x => x.AttachmentID,
                        principalTable: "{YafQ}Attachment",
                        principalColumn: "AttachmentID");
                    table.ForeignKey(
                        name: "FK_{YafQ}ExternalLink_{YafQ}Board_BoardID",
                        column: x => x.BoardID,
                        principalTable: "{YafQ}Board",
                        principalColumn: "BoardID");
                    table.ForeignKey(
                        name: "FK_{YafQ}ExternalLink_{YafQ}Topic_TopicID",
                        column: x => x.TopicID,
                        principalTable: "{YafQ}Topic",
                        principalColumn: "TopicID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}Message",
                columns: table => new
                {
                    MessageID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    TopicID = table.Column<int>(type: "integer", nullable: false),
                    ReplyTo = table.Column<int>(type: "integer", nullable: true),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Indent = table.Column<int>(type: "integer", nullable: false),
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    UserName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Posted = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Message = table.Column<string>(type: "text", nullable: true),
                    IP = table.Column<string>(type: "character varying(39)", maxLength: 39, nullable: false),
                    Edited = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    Flags = table.Column<int>(type: "integer", nullable: false, defaultValue: 23),
                    EditReason = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    IsModeratorChanged = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeleteReason = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    EditedBy = table.Column<int>(type: "integer", nullable: true),
                    ExternalMessageId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    UserDisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Message_pkey", x => x.MessageID);
                    table.ForeignKey(
                        name: "FK_{YafQ}Message_{YafQ}Topic_TopicID",
                        column: x => x.TopicID,
                        principalTable: "{YafQ}Topic",
                        principalColumn: "TopicID");
                    table.ForeignKey(
                        name: "FK_{YafQ}Message_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}TopicReadTracking",
                columns: table => new
                {
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    TopicID = table.Column<int>(type: "integer", nullable: false),
                    LastAccessDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}topicreadtracking_pkey", x => new { x.UserID, x.TopicID });
                    table.ForeignKey(
                        name: "FK_{YafQ}TopicReadTracking_{YafQ}Topic_TopicID",
                        column: x => x.TopicID,
                        principalTable: "{YafQ}Topic",
                        principalColumn: "TopicID");
                    table.ForeignKey(
                        name: "FK_{YafQ}TopicReadTracking_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}TopicTag",
                columns: table => new
                {
                    TagID = table.Column<int>(type: "integer", nullable: false),
                    TopicID = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}topictag_pkey", x => new { x.TagID, x.TopicID });
                    table.ForeignKey(
                        name: "FK_{YafQ}TopicTag_{YafQ}Tag_TagID",
                        column: x => x.TagID,
                        principalTable: "{YafQ}Tag",
                        principalColumn: "TagID");
                    table.ForeignKey(
                        name: "FK_{YafQ}TopicTag_{YafQ}Topic_TopicID",
                        column: x => x.TopicID,
                        principalTable: "{YafQ}Topic",
                        principalColumn: "TopicID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}WatchTopic",
                columns: table => new
                {
                    WatchTopicID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    TopicID = table.Column<int>(type: "integer", nullable: false),
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    Created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}WatchTopic_pkey", x => x.WatchTopicID);
                    table.ForeignKey(
                        name: "FK_{YafQ}WatchTopic_{YafQ}Topic_TopicID",
                        column: x => x.TopicID,
                        principalTable: "{YafQ}Topic",
                        principalColumn: "TopicID");
                    table.ForeignKey(
                        name: "FK_{YafQ}WatchTopic_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "{YafQ}MessageHistory",
                columns: table => new
                {
                    MessageID = table.Column<int>(type: "integer", nullable: false),
                    Message = table.Column<string>(type: "text", nullable: true),
                    IP = table.Column<string>(type: "character varying(39)", maxLength: 39, nullable: false),
                    Edited = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    EditedBy = table.Column<int>(type: "integer", nullable: true),
                    EditReason = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    IsModeratorChanged = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    Flags = table.Column<int>(type: "integer", nullable: false, defaultValue: 23)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{yafq}messagehistory_pkey", x => new { x.MessageID, x.Edited });
                    table.ForeignKey(
                        name: "FK_{YafQ}MessageHistory_{YafQ}Message_MessageID",
                        column: x => x.MessageID,
                        principalTable: "{YafQ}Message",
                        principalColumn: "MessageID");
                });

            migrationBuilder.CreateIndex(
                name: "idx_achievement_boardid",
                table: "{YafQ}Achievement",
                column: "BoardID");

            migrationBuilder.CreateIndex(
                name: "idx_activity_userid_notification_created",
                table: "{YafQ}Activity",
                columns: new[] { "UserID", "Notification", "Created" });

            migrationBuilder.CreateIndex(
                name: "uidx_aspnetroles_name",
                table: "{YafQ}AspNetRoles",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uidx_aspnetusers_username",
                table: "{YafQ}AspNetUsers",
                column: "UserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uc_{yafq}bannedemail_boardid_mask",
                table: "{YafQ}BannedEmail",
                columns: new[] { "BoardID", "Mask" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uc_{yafq}bannedip_boardid_mask",
                table: "{YafQ}BannedIP",
                columns: new[] { "BoardID", "Mask" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uc_{yafq}bannedname_boardid_mask",
                table: "{YafQ}BannedName",
                columns: new[] { "BoardID", "Mask" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_buddy_fromuserid",
                table: "{YafQ}Buddy",
                column: "FromUserID");

            migrationBuilder.CreateIndex(
                name: "idx_buddy_touserid",
                table: "{YafQ}Buddy",
                column: "ToUserID");

            migrationBuilder.CreateIndex(
                name: "uc_{yafq}buddy_fromuserid_touserid",
                table: "{YafQ}Buddy",
                columns: new[] { "FromUserID", "ToUserID" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_category_boardid",
                table: "{YafQ}Category",
                column: "BoardID");

            migrationBuilder.CreateIndex(
                name: "idx_category_name",
                table: "{YafQ}Category",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "uc_{yafq}category_boardid_name",
                table: "{YafQ}Category",
                columns: new[] { "BoardID", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_checkemail_hash",
                table: "{YafQ}CheckEmail",
                column: "Hash");

            migrationBuilder.CreateIndex(
                name: "uc_{yafq}checkemail_hash",
                table: "{YafQ}CheckEmail",
                column: "Hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_devicesubscription_boardid",
                table: "{YafQ}DeviceSubscription",
                column: "BoardID");

            migrationBuilder.CreateIndex(
                name: "idx_devicesubscription_userid",
                table: "{YafQ}DeviceSubscription",
                column: "UserID");

            migrationBuilder.CreateIndex(
                name: "idx_externallink_topicid",
                table: "{YafQ}ExternalLink",
                column: "TopicID");

            migrationBuilder.CreateIndex(
                name: "uc_externallink_entity",
                table: "{YafQ}ExternalLink",
                columns: new[] { "ExtensionName", "EntityType", "EntityKey", "TopicID", "AttachmentID" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_forum_categoryid",
                table: "{YafQ}Forum",
                column: "CategoryID");

            migrationBuilder.CreateIndex(
                name: "idx_forum_flags",
                table: "{YafQ}Forum",
                column: "Flags");

            migrationBuilder.CreateIndex(
                name: "idx_forum_parentid",
                table: "{YafQ}Forum",
                column: "ParentID");

            migrationBuilder.CreateIndex(
                name: "uc_{yafq}forum_categoryid_name",
                table: "{YafQ}Forum",
                columns: new[] { "CategoryID", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_forumaccess_forumid",
                table: "{YafQ}ForumAccess",
                column: "ForumID");

            migrationBuilder.CreateIndex(
                name: "idx_group_sortorder",
                table: "{YafQ}Group",
                column: "SortOrder");

            migrationBuilder.CreateIndex(
                name: "idx_group_style",
                table: "{YafQ}Group",
                column: "Style");

            migrationBuilder.CreateIndex(
                name: "uc_{yafq}group_boardid_name",
                table: "{YafQ}Group",
                columns: new[] { "BoardID", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_message_flags",
                table: "{YafQ}Message",
                column: "Flags");

            migrationBuilder.CreateIndex(
                name: "idx_message_topicid",
                table: "{YafQ}Message",
                column: "TopicID");

            migrationBuilder.CreateIndex(
                name: "idx_message_userid",
                table: "{YafQ}Message",
                column: "UserID");

            migrationBuilder.CreateIndex(
                name: "idx_pollvote_pollid",
                table: "{YafQ}PollVote",
                column: "PollID");

            migrationBuilder.CreateIndex(
                name: "idx_pollvote_userid",
                table: "{YafQ}PollVote",
                column: "UserID");

            migrationBuilder.CreateIndex(
                name: "uc_{yafq}rank_boardid_name",
                table: "{YafQ}Rank",
                columns: new[] { "BoardID", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_registry_boardid",
                table: "{YafQ}Registry",
                column: "BoardID");

            migrationBuilder.CreateIndex(
                name: "idx_registry_name",
                table: "{YafQ}Registry",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "idx_thanks_messageid",
                table: "{YafQ}Thanks",
                column: "MessageID");

            migrationBuilder.CreateIndex(
                name: "idx_thanks_thanksfromuserid",
                table: "{YafQ}Thanks",
                column: "ThanksFromUserID");

            migrationBuilder.CreateIndex(
                name: "idx_thanks_thankstouserid",
                table: "{YafQ}Thanks",
                column: "ThanksToUserID");

            migrationBuilder.CreateIndex(
                name: "idx_topic_flags",
                table: "{YafQ}Topic",
                column: "Flags");

            migrationBuilder.CreateIndex(
                name: "idx_topic_lastposted",
                table: "{YafQ}Topic",
                column: "LastPosted");

            migrationBuilder.CreateIndex(
                name: "idx_topic_userid",
                table: "{YafQ}Topic",
                column: "UserID");

            migrationBuilder.CreateIndex(
                name: "idx_topictag_topicid",
                table: "{YafQ}TopicTag",
                column: "TopicID");

            migrationBuilder.CreateIndex(
                name: "idx_user_boardid",
                table: "{YafQ}User",
                column: "BoardID");

            migrationBuilder.CreateIndex(
                name: "idx_user_displayname",
                table: "{YafQ}User",
                column: "DisplayName");

            migrationBuilder.CreateIndex(
                name: "idx_user_joined",
                table: "{YafQ}User",
                column: "Joined");

            migrationBuilder.CreateIndex(
                name: "idx_user_name",
                table: "{YafQ}User",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "idx_user_userstyle",
                table: "{YafQ}User",
                column: "UserStyle");

            migrationBuilder.CreateIndex(
                name: "uc_{yafq}user_boardid_name",
                table: "{YafQ}User",
                columns: new[] { "BoardID", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uc_{yafq}watchforum_forumid_userid",
                table: "{YafQ}WatchForum",
                columns: new[] { "ForumID", "UserID" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uc_{yafq}watchtopic_topicid_userid",
                table: "{YafQ}WatchTopic",
                columns: new[] { "TopicID", "UserID" },
                unique: true);

            // the views (50-04: from PostgreSQLDbInformation.CreateViews)
            migrationBuilder.Sql(YafMigrationSql.Read(typeof(Baseline).Assembly, "Baseline.Views.sql"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(YafMigrationSql.Read(typeof(Baseline).Assembly, "Baseline.Drop.sql"));

            migrationBuilder.DropTable(
                name: "{YafQ}Active");

            migrationBuilder.DropTable(
                name: "{YafQ}ActiveAccess");

            migrationBuilder.DropTable(
                name: "{YafQ}Activity");

            migrationBuilder.DropTable(
                name: "{YafQ}AdminPageUserAccess");

            migrationBuilder.DropTable(
                name: "{YafQ}AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "{YafQ}AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "{YafQ}AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "{YafQ}BannedCountry");

            migrationBuilder.DropTable(
                name: "{YafQ}BannedEmail");

            migrationBuilder.DropTable(
                name: "{YafQ}BannedIP");

            migrationBuilder.DropTable(
                name: "{YafQ}BannedName");

            migrationBuilder.DropTable(
                name: "{YafQ}BannedUserAgent");

            migrationBuilder.DropTable(
                name: "{YafQ}BBCode");

            migrationBuilder.DropTable(
                name: "{YafQ}Buddy");

            migrationBuilder.DropTable(
                name: "{YafQ}CheckEmail");

            migrationBuilder.DropTable(
                name: "{YafQ}Choice");

            migrationBuilder.DropTable(
                name: "{YafQ}DeviceSubscription");

            migrationBuilder.DropTable(
                name: "{YafQ}EventLog");

            migrationBuilder.DropTable(
                name: "{YafQ}ExternalLink");

            migrationBuilder.DropTable(
                name: "{YafQ}ForumAccess");

            migrationBuilder.DropTable(
                name: "{YafQ}ForumReadTracking");

            migrationBuilder.DropTable(
                name: "{YafQ}GroupMedal");

            migrationBuilder.DropTable(
                name: "{YafQ}GroupPageAccess");

            migrationBuilder.DropTable(
                name: "{YafQ}IgnoreUser");

            migrationBuilder.DropTable(
                name: "{YafQ}MessageHistory");

            migrationBuilder.DropTable(
                name: "{YafQ}MessageReportedAudit");

            migrationBuilder.DropTable(
                name: "{YafQ}PollVote");

            migrationBuilder.DropTable(
                name: "{YafQ}PrivateMessage");

            migrationBuilder.DropTable(
                name: "{YafQ}ProfileCustom");

            migrationBuilder.DropTable(
                name: "{YafQ}Registry");

            migrationBuilder.DropTable(
                name: "{YafQ}Replace_Words");

            migrationBuilder.DropTable(
                name: "{YafQ}ReputationVote");

            migrationBuilder.DropTable(
                name: "{YafQ}Spam_Words");

            migrationBuilder.DropTable(
                name: "{YafQ}Thanks");

            migrationBuilder.DropTable(
                name: "{YafQ}TopicReadTracking");

            migrationBuilder.DropTable(
                name: "{YafQ}TopicTag");

            migrationBuilder.DropTable(
                name: "{YafQ}UserAchievement");

            migrationBuilder.DropTable(
                name: "{YafQ}UserAlbumImage");

            migrationBuilder.DropTable(
                name: "{YafQ}UserForum");

            migrationBuilder.DropTable(
                name: "{YafQ}UserGroup");

            migrationBuilder.DropTable(
                name: "{YafQ}UserMedal");

            migrationBuilder.DropTable(
                name: "{YafQ}UserNotificationPreference");

            migrationBuilder.DropTable(
                name: "{YafQ}WatchForum");

            migrationBuilder.DropTable(
                name: "{YafQ}WatchTopic");

            migrationBuilder.DropTable(
                name: "{YafQ}AspNetRoles");

            migrationBuilder.DropTable(
                name: "{YafQ}AspNetUsers");

            migrationBuilder.DropTable(
                name: "{YafQ}Attachment");

            migrationBuilder.DropTable(
                name: "{YafQ}Message");

            migrationBuilder.DropTable(
                name: "{YafQ}MessageReported");

            migrationBuilder.DropTable(
                name: "{YafQ}Poll");

            migrationBuilder.DropTable(
                name: "{YafQ}ProfileDefinition");

            migrationBuilder.DropTable(
                name: "{YafQ}Tag");

            migrationBuilder.DropTable(
                name: "{YafQ}Achievement");

            migrationBuilder.DropTable(
                name: "{YafQ}UserAlbum");

            migrationBuilder.DropTable(
                name: "{YafQ}AccessMask");

            migrationBuilder.DropTable(
                name: "{YafQ}Group");

            migrationBuilder.DropTable(
                name: "{YafQ}Medal");

            migrationBuilder.DropTable(
                name: "{YafQ}Topic");

            migrationBuilder.DropTable(
                name: "{YafQ}Forum");

            migrationBuilder.DropTable(
                name: "{YafQ}Category");

            migrationBuilder.DropTable(
                name: "{YafQ}User");

            migrationBuilder.DropTable(
                name: "{YafQ}Rank");

            migrationBuilder.DropTable(
                name: "{YafQ}Board");
        }
    }
}
