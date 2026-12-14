using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace SpinYaff.Data.EF.MySql.Migrations;

/// <inheritdoc />
/// <summary>
/// Scheduled topics and timed sticky topics (upstream YAF.NET 5f1fe5b0c6): the table ScheduledTopic and the column PriorityEnd of the table Topic.
/// </summary>
internal partial class ScheduledTopics : YafMigration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "PriorityEnd",
            table: "{YafQ}Topic",
            type: "datetime",
            nullable: true)
            .Annotation("Relational:ColumnOrder", 27);

        migrationBuilder.CreateTable(
            name: "{YafQ}ScheduledTopic",
            columns: table => new
            {
                ScheduledTopicID = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                UserID = table.Column<int>(type: "int", nullable: false),
                ForumID = table.Column<int>(type: "int", nullable: false),
                Subject = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                Styles = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                Message = table.Column<string>(type: "longtext", nullable: true),
                Priority = table.Column<int>(type: "int", nullable: false, defaultValueSql: "0"),
                PriorityEnd = table.Column<DateTime>(type: "datetime", nullable: true),
                Tags = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                Persistent = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValueSql: "0"),
                Watch = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValueSql: "0"),
                IP = table.Column<string>(type: "nvarchar(39)", maxLength: 39, nullable: true),
                PublishAt = table.Column<DateTime>(type: "datetime", nullable: false),
                Created = table.Column<DateTime>(type: "datetime", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_{YafQ}ScheduledTopic", x => x.ScheduledTopicID);
                table.ForeignKey(
                    name: "FK_{YafQ}ScheduledTopic_{YafQ}Forum_ForumID",
                    column: x => x.ForumID,
                    principalTable: "{YafQ}Forum",
                    principalColumn: "ForumID");
                table.ForeignKey(
                    name: "FK_{YafQ}ScheduledTopic_{YafQ}User_UserID",
                    column: x => x.UserID,
                    principalTable: "{YafQ}User",
                    principalColumn: "UserID");
            })
            .Annotation("MySQL:Charset", "utf8mb4");

        migrationBuilder.CreateIndex(
            name: "idx_scheduledtopic_publishat",
            table: "{YafQ}ScheduledTopic",
            column: "PublishAt");

        migrationBuilder.CreateIndex(
            name: "idx_scheduledtopic_userid",
            table: "{YafQ}ScheduledTopic",
            column: "UserID");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "{YafQ}ScheduledTopic");

        migrationBuilder.DropColumn(
            name: "PriorityEnd",
            table: "{YafQ}Topic");
    }
}
