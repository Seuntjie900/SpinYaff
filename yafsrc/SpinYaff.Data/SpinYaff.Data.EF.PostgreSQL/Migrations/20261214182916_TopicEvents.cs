using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SpinYaff.Data.EF.PostgreSQL.Migrations;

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
                TopicEventID = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                TopicID = table.Column<int>(type: "integer", nullable: false),
                StartDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                EndDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                AllDay = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                Location = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("{YafQ}TopicEvent_pkey", x => x.TopicEventID);
                table.ForeignKey(
                    name: "FK_{YafQ}TopicEvent_{YafQ}Topic_TopicID",
                    column: x => x.TopicID,
                    principalTable: "{YafQ}Topic",
                    principalColumn: "TopicID");
            });

        migrationBuilder.CreateTable(
            name: "{YafQ}EventAttendee",
            columns: table => new
            {
                EventAttendeeID = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                TopicEventID = table.Column<int>(type: "integer", nullable: false),
                UserID = table.Column<int>(type: "integer", nullable: false),
                Created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("{YafQ}EventAttendee_pkey", x => x.EventAttendeeID);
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
            });

        migrationBuilder.CreateIndex(
            name: "idx_eventattendee_userid",
            table: "{YafQ}EventAttendee",
            column: "UserID");

        migrationBuilder.CreateIndex(
            name: "uc_{yafq}eventattendee_topiceventid_userid",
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
