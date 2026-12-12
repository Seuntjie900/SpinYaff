using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SpinYaff.UI.Chat.Migrations
{
    /// <inheritdoc />
    public partial class Initial : SpinYaff.Data.EF.YafExtensionMigration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "{YafQ}Chat_Message",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    BoardId = table.Column<int>(type: "INTEGER", nullable: false),
                    Created = table.Column<string>(type: "VARCHAR(8000)", nullable: false),
                    Message = table.Column<string>(type: "NVARCHAR(8000)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_{YafQ}Chat_Message", x => x.ID);
                });

            migrationBuilder.CreateIndex(
                name: "IX_{YafQ}Chat_Message_BoardId_Created",
                table: "{YafQ}Chat_Message",
                columns: new[] { "BoardId", "Created" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "{YafQ}Chat_Message");
        }
    }
}
