using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SpinYaff.Data.EF.PostgreSQL.Migrations
{
    /// <summary>
    /// The bookmarked posts of the members (upstream YAF.NET 25432c704c): the table Bookmark.
    /// </summary>
    internal partial class Bookmarks : YafMigration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "{YafQ}Bookmark",
                columns: table => new
                {
                    BookmarkID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    MessageID = table.Column<int>(type: "integer", nullable: false),
                    Note = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Bookmark_pkey", x => x.BookmarkID);
                    table.ForeignKey(
                        name: "FK_{YafQ}Bookmark_{YafQ}Message_MessageID",
                        column: x => x.MessageID,
                        principalTable: "{YafQ}Message",
                        principalColumn: "MessageID");
                    table.ForeignKey(
                        name: "FK_{YafQ}Bookmark_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateIndex(
                name: "idx_bookmark_messageid",
                table: "{YafQ}Bookmark",
                column: "MessageID");

            migrationBuilder.CreateIndex(
                name: "uc_{yafq}bookmark_userid_messageid",
                table: "{YafQ}Bookmark",
                columns: new[] { "UserID", "MessageID" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "{YafQ}Bookmark");
        }
    }
}
