using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace SpinYaff.Data.EF.MySql.Migrations;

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
                SettingsVersionID = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                BoardID = table.Column<int>(type: "int", nullable: false),
                UserID = table.Column<int>(type: "int", nullable: true),
                Created = table.Column<DateTime>(type: "datetime", nullable: false),
                Source = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true),
                RevertOf = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_{YafQ}SettingsVersion", x => x.SettingsVersionID);
                table.ForeignKey(
                    name: "FK_{YafQ}SettingsVersion_{YafQ}Board_BoardID",
                    column: x => x.BoardID,
                    principalTable: "{YafQ}Board",
                    principalColumn: "BoardID");
            })
            .Annotation("MySQL:Charset", "utf8mb4");

        migrationBuilder.CreateTable(
            name: "{YafQ}SettingsChange",
            columns: table => new
            {
                SettingsChangeID = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                SettingsVersionID = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                IsBoard = table.Column<bool>(type: "tinyint(1)", nullable: false),
                OldValue = table.Column<string>(type: "longtext", nullable: true),
                NewValue = table.Column<string>(type: "longtext", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_{YafQ}SettingsChange", x => x.SettingsChangeID);
                table.ForeignKey(
                    name: "FK_{YafQ}SettingsChange_{YafQ}SettingsVersion_SettingsVersionID",
                    column: x => x.SettingsVersionID,
                    principalTable: "{YafQ}SettingsVersion",
                    principalColumn: "SettingsVersionID");
            })
            .Annotation("MySQL:Charset", "utf8mb4");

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
