using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SpinYaff.Data.EF.PostgreSQL.Migrations;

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
            type: "timestamp without time zone",
            nullable: true)
            .Annotation("Relational:ColumnOrder", 27);

        migrationBuilder.CreateTable(
            name: "{YafQ}ScheduledTopic",
            columns: table => new
            {
                ScheduledTopicID = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                UserID = table.Column<int>(type: "integer", nullable: false),
                ForumID = table.Column<int>(type: "integer", nullable: false),
                Subject = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                Styles = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                Message = table.Column<string>(type: "text", nullable: true),
                Priority = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                PriorityEnd = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                Tags = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                Persistent = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                Watch = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                IP = table.Column<string>(type: "character varying(39)", maxLength: 39, nullable: true),
                PublishAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                Created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("{YafQ}ScheduledTopic_pkey", x => x.ScheduledTopicID);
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
            });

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
