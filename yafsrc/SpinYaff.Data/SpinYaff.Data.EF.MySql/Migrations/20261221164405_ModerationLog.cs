using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace SpinYaff.Data.EF.MySql.Migrations;

/// <inheritdoc />
/// <summary>
/// The moderation log with the appeals of the members (upstream YAF.NET d143930f7e): table ModerationAction.
/// </summary>
internal partial class ModerationLog : YafMigration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "{YafQ}ModerationAction",
            columns: table => new
            {
                ModerationActionID = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                BoardID = table.Column<int>(type: "int", nullable: false),
                Action = table.Column<int>(type: "int", nullable: false),
                ModeratorID = table.Column<int>(type: "int", nullable: false),
                UserID = table.Column<int>(type: "int", nullable: true),
                ForumID = table.Column<int>(type: "int", nullable: true),
                TopicID = table.Column<int>(type: "int", nullable: true),
                MessageID = table.Column<int>(type: "int", nullable: true),
                ItemID = table.Column<int>(type: "int", nullable: true),
                Subject = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true),
                Reason = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true),
                Details = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true),
                Created = table.Column<DateTime>(type: "datetime", nullable: false),
                AppealStatus = table.Column<int>(type: "int", nullable: false, defaultValueSql: "0"),
                AppealText = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: true),
                Appealed = table.Column<DateTime>(type: "datetime", nullable: true),
                DecidedBy = table.Column<int>(type: "int", nullable: true),
                Decided = table.Column<DateTime>(type: "datetime", nullable: true),
                Answer = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_{YafQ}ModerationAction", x => x.ModerationActionID);
                table.ForeignKey(
                    name: "FK_{YafQ}ModerationAction_{YafQ}Board_BoardID",
                    column: x => x.BoardID,
                    principalTable: "{YafQ}Board",
                    principalColumn: "BoardID");
            })
            .Annotation("MySQL:Charset", "utf8mb4");

        migrationBuilder.CreateIndex(
            name: "idx_moderationaction_boardid",
            table: "{YafQ}ModerationAction",
            column: "BoardID");

        migrationBuilder.CreateIndex(
            name: "idx_moderationaction_userid",
            table: "{YafQ}ModerationAction",
            column: "UserID");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "{YafQ}ModerationAction");
    }
}
