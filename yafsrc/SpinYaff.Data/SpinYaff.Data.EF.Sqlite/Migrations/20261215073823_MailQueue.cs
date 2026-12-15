using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;

#nullable disable

namespace SpinYaff.Data.EF.Sqlite.Migrations;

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
                MailQueueID = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Created = table.Column<string>(type: "VARCHAR(8000)", nullable: false),
                Status = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                NextAttempt = table.Column<string>(type: "VARCHAR(8000)", nullable: false),
                LockedUntil = table.Column<string>(type: "VARCHAR(8000)", nullable: true),
                Tries = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                ToEmail = table.Column<string>(type: "NVARCHAR(255)", maxLength: 255, nullable: false),
                Subject = table.Column<string>(type: "NVARCHAR(255)", maxLength: 255, nullable: true),
                Message = table.Column<string>(type: "NVARCHAR(1000000)", nullable: true),
                LastError = table.Column<string>(type: "NVARCHAR(1000)", maxLength: 1000, nullable: true),
                SentOn = table.Column<string>(type: "VARCHAR(8000)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_{YafQ}MailQueue", x => x.MailQueueID);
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
