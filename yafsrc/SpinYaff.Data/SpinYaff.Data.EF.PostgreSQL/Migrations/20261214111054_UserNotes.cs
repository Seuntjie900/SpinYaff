using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SpinYaff.Data.EF.PostgreSQL.Migrations;

/// <inheritdoc />
/// <summary>
/// The notes of admins and moderators about members (upstream YAF.NET 95f716ea0b): the table UserNote.
/// </summary>
internal partial class UserNotes : YafMigration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "{YafQ}UserNote",
            columns: table => new
            {
                UserNoteID = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                UserID = table.Column<int>(type: "integer", nullable: false),
                AuthorID = table.Column<int>(type: "integer", nullable: false),
                Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                Created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("{YafQ}UserNote_pkey", x => x.UserNoteID);
                table.ForeignKey(
                    name: "FK_{YafQ}UserNote_{YafQ}User_UserID",
                    column: x => x.UserID,
                    principalTable: "{YafQ}User",
                    principalColumn: "UserID");
            });

        migrationBuilder.CreateIndex(
            name: "idx_usernote_userid",
            table: "{YafQ}UserNote",
            column: "UserID");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "{YafQ}UserNote");
    }
}
