using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace SpinYaff.Data.EF.MySql.Migrations;

/// <inheritdoc />
/// <summary>
/// The warnings of the members (upstream YAF.NET 3c56264a94): the table UserWarning.
/// </summary>
internal partial class UserWarnings : YafMigration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "{YafQ}UserWarning",
            columns: table => new
            {
                UserWarningID = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                UserID = table.Column<int>(type: "int", nullable: false),
                MessageID = table.Column<int>(type: "int", nullable: true),
                WarnedBy = table.Column<int>(type: "int", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                Points = table.Column<int>(type: "int", nullable: false),
                Created = table.Column<DateTime>(type: "datetime", nullable: false),
                Expires = table.Column<DateTime>(type: "datetime", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_{YafQ}UserWarning", x => x.UserWarningID);
                table.ForeignKey(
                    name: "FK_{YafQ}UserWarning_{YafQ}User_UserID",
                    column: x => x.UserID,
                    principalTable: "{YafQ}User",
                    principalColumn: "UserID");
            })
            .Annotation("MySQL:Charset", "utf8mb4");

        migrationBuilder.CreateIndex(
            name: "idx_userwarning_messageid",
            table: "{YafQ}UserWarning",
            column: "MessageID");

        migrationBuilder.CreateIndex(
            name: "idx_userwarning_userid",
            table: "{YafQ}UserWarning",
            column: "UserID");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "{YafQ}UserWarning");
    }
}
