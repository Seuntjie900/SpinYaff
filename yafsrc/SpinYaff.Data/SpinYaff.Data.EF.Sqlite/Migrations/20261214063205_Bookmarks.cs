using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;

#nullable disable

namespace SpinYaff.Data.EF.Sqlite.Migrations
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
                    BookmarkID = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserID = table.Column<int>(type: "INTEGER", nullable: false),
                    MessageID = table.Column<int>(type: "INTEGER", nullable: false),
                    Note = table.Column<string>(type: "NVARCHAR(255)", maxLength: 255, nullable: true),
                    Created = table.Column<string>(type: "VARCHAR(8000)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_{YafQ}Bookmark", x => x.BookmarkID);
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
                name: "UC_{YafQ}Bookmark_UserID_MessageID",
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
