using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace SpinYaff.Data.EF.MySql.Migrations;

/// <inheritdoc />
/// <summary>
/// Events and calendar (upstream YAF.NET 84ebda62ac): the tables TopicEvent and EventAttendee.
/// </summary>
internal partial class TopicEvents : YafMigration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "{YafQ}TopicEvent",
            columns: table => new
            {
                TopicEventID = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                TopicID = table.Column<int>(type: "int", nullable: false),
                StartDate = table.Column<DateTime>(type: "datetime", nullable: false),
                EndDate = table.Column<DateTime>(type: "datetime", nullable: true),
                AllDay = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValueSql: "0"),
                Location = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_{YafQ}TopicEvent", x => x.TopicEventID);
                table.ForeignKey(
                    name: "FK_{YafQ}TopicEvent_{YafQ}Topic_TopicID",
                    column: x => x.TopicID,
                    principalTable: "{YafQ}Topic",
                    principalColumn: "TopicID");
            })
            .Annotation("MySQL:Charset", "utf8mb4");

        migrationBuilder.CreateTable(
            name: "{YafQ}EventAttendee",
            columns: table => new
            {
                EventAttendeeID = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                TopicEventID = table.Column<int>(type: "int", nullable: false),
                UserID = table.Column<int>(type: "int", nullable: false),
                Created = table.Column<DateTime>(type: "datetime", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_{YafQ}EventAttendee", x => x.EventAttendeeID);
                table.ForeignKey(
                    name: "FK_{YafQ}EventAttendee_{YafQ}TopicEvent_TopicEventID",
                    column: x => x.TopicEventID,
                    principalTable: "{YafQ}TopicEvent",
                    principalColumn: "TopicEventID");
                table.ForeignKey(
                    name: "FK_{YafQ}EventAttendee_{YafQ}User_UserID",
                    column: x => x.UserID,
                    principalTable: "{YafQ}User",
                    principalColumn: "UserID");
            })
            .Annotation("MySQL:Charset", "utf8mb4");

        migrationBuilder.CreateIndex(
            name: "idx_eventattendee_userid",
            table: "{YafQ}EventAttendee",
            column: "UserID");

        migrationBuilder.CreateIndex(
            name: "UC_{YafQ}EventAttendee_TopicEventID_UserID",
            table: "{YafQ}EventAttendee",
            columns: new[] { "TopicEventID", "UserID" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "idx_topicevent_startdate",
            table: "{YafQ}TopicEvent",
            column: "StartDate");

        migrationBuilder.CreateIndex(
            name: "uidx_topicevent_topicid",
            table: "{YafQ}TopicEvent",
            column: "TopicID",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "{YafQ}EventAttendee");

        migrationBuilder.DropTable(
            name: "{YafQ}TopicEvent");
    }
}
