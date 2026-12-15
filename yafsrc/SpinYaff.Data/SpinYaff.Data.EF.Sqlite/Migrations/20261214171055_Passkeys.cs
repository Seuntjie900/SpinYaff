using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;

#nullable disable

namespace SpinYaff.Data.EF.Sqlite.Migrations;

/// <inheritdoc />
/// <summary>
/// Passkeys (upstream YAF.NET 28beace164): the table AspNetUserPasskeys.
/// </summary>
internal partial class Passkeys : YafMigration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "{YafQ}AspNetUserPasskeys",
            columns: table => new
            {
                PasskeyID = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                UserId = table.Column<string>(type: "NVARCHAR(56)", maxLength: 56, nullable: false),
                CredentialHash = table.Column<string>(type: "NVARCHAR(64)", maxLength: 64, nullable: false),
                CredentialId = table.Column<string>(type: "NVARCHAR(2048)", maxLength: 2048, nullable: false),
                Name = table.Column<string>(type: "NVARCHAR(255)", maxLength: 255, nullable: true),
                Created = table.Column<string>(type: "VARCHAR(8000)", nullable: false),
                LastUsed = table.Column<string>(type: "VARCHAR(8000)", nullable: true),
                Data = table.Column<string>(type: "NVARCHAR(1000000)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_{YafQ}AspNetUserPasskeys", x => x.PasskeyID);
                table.ForeignKey(
                    name: "FK_{YafQ}AspNetUserPasskeys_{YafQ}AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "{YafQ}AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "idx_aspnetuserpasskeys_userid",
            table: "{YafQ}AspNetUserPasskeys",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "uidx_aspnetuserpasskeys_credentialhash",
            table: "{YafQ}AspNetUserPasskeys",
            column: "CredentialHash",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "{YafQ}AspNetUserPasskeys");
    }
}
