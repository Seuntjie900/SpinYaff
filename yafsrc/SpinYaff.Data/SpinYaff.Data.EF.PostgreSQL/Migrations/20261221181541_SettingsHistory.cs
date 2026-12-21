using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SpinYaff.Data.EF.PostgreSQL.Migrations;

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
                SettingsVersionID = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                BoardID = table.Column<int>(type: "integer", nullable: false),
                UserID = table.Column<int>(type: "integer", nullable: true),
                Created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                Source = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                RevertOf = table.Column<int>(type: "integer", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("{YafQ}SettingsVersion_pkey", x => x.SettingsVersionID);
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
                SettingsChangeID = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                SettingsVersionID = table.Column<int>(type: "integer", nullable: false),
                Name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                IsBoard = table.Column<bool>(type: "boolean", nullable: false),
                OldValue = table.Column<string>(type: "text", nullable: true),
                NewValue = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("{YafQ}SettingsChange_pkey", x => x.SettingsChangeID);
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
