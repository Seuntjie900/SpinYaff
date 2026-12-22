using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;

#nullable disable

namespace SpinYaff.Data.EF.Sqlite.Migrations;

/// <inheritdoc />
/// <summary>
/// The history of the settings (upstream YAF.NET b865506df9): tables SettingsVersion and SettingsChange.
/// </summary>
internal partial class SettingsHistory : YafMigration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "{YafQ}SettingsVersion",
            columns: table => new
            {
                SettingsVersionID = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                BoardID = table.Column<int>(type: "INTEGER", nullable: false),
                UserID = table.Column<int>(type: "INTEGER", nullable: true),
                Created = table.Column<string>(type: "VARCHAR(8000)", nullable: false),
                Source = table.Column<string>(type: "NVARCHAR(50)", maxLength: 50, nullable: true),
                RevertOf = table.Column<int>(type: "INTEGER", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_{YafQ}SettingsVersion", x => x.SettingsVersionID);
                table.ForeignKey(
                    name: "FK_{YafQ}SettingsVersion_{YafQ}Board_BoardID",
                    column: x => x.BoardID,
                    principalTable: "{YafQ}Board",
                    principalColumn: "BoardID");
            });

        migrationBuilder.CreateTable(
            name: "{YafQ}SettingsChange",
            columns: table => new
            {
                SettingsChangeID = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                SettingsVersionID = table.Column<int>(type: "INTEGER", nullable: false),
                Name = table.Column<string>(type: "NVARCHAR(255)", maxLength: 255, nullable: false),
                IsBoard = table.Column<bool>(type: "INTEGER", nullable: false),
                OldValue = table.Column<string>(type: "NVARCHAR(1000000)", nullable: true),
                NewValue = table.Column<string>(type: "NVARCHAR(1000000)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_{YafQ}SettingsChange", x => x.SettingsChangeID);
                table.ForeignKey(
                    name: "FK_{YafQ}SettingsChange_{YafQ}SettingsVersion_SettingsVersionID",
                    column: x => x.SettingsVersionID,
                    principalTable: "{YafQ}SettingsVersion",
                    principalColumn: "SettingsVersionID");
            });

        migrationBuilder.CreateIndex(
            name: "idx_settingschange_settingsversionid",
            table: "{YafQ}SettingsChange",
            column: "SettingsVersionID");

        migrationBuilder.CreateIndex(
            name: "idx_settingsversion_boardid",
            table: "{YafQ}SettingsVersion",
            column: "BoardID");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "{YafQ}SettingsChange");

        migrationBuilder.DropTable(
            name: "{YafQ}SettingsVersion");
    }
}
