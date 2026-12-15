using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace SpinYaff.Data.EF.MySql.Migrations;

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
                MailQueueID = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                Created = table.Column<DateTime>(type: "datetime", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false, defaultValueSql: "0"),
                NextAttempt = table.Column<DateTime>(type: "datetime", nullable: false),
                LockedUntil = table.Column<DateTime>(type: "datetime", nullable: true),
                Tries = table.Column<int>(type: "int", nullable: false, defaultValueSql: "0"),
                ToEmail = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                Subject = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                Message = table.Column<string>(type: "longtext", nullable: true),
                LastError = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                SentOn = table.Column<DateTime>(type: "datetime", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_{YafQ}MailQueue", x => x.MailQueueID);
            })
            .Annotation("MySQL:Charset", "utf8mb4");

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
