using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SpinYaff.Data.EF.PostgreSQL.Migrations;

/// <inheritdoc />
/// <summary>
/// The mail queue (upstream YAF.NET ae02dfc2ee): the table MailQueue.
/// </summary>
internal partial class MailQueue : YafMigration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "{YafQ}MailQueue",
            columns: table => new
            {
                MailQueueID = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                Created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                NextAttempt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                LockedUntil = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                Tries = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                ToEmail = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                Subject = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                Message = table.Column<string>(type: "text", nullable: true),
                LastError = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                SentOn = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("{YafQ}MailQueue_pkey", x => x.MailQueueID);
            });

        migrationBuilder.CreateIndex(
            name: "idx_mailqueue_nextattempt",
            table: "{YafQ}MailQueue",
            column: "NextAttempt");

        migrationBuilder.CreateIndex(
            name: "idx_mailqueue_status",
            table: "{YafQ}MailQueue",
            column: "Status");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "{YafQ}MailQueue");
    }
}
