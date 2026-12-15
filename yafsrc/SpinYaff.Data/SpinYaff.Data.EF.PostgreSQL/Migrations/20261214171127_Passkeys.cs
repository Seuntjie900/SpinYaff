using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SpinYaff.Data.EF.PostgreSQL.Migrations;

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
                PasskeyID = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                UserId = table.Column<string>(type: "character varying(56)", maxLength: 56, nullable: false),
                CredentialHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                CredentialId = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                Name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                Created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                LastUsed = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                Data = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("{YafQ}AspNetUserPasskeys_pkey", x => x.PasskeyID);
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
