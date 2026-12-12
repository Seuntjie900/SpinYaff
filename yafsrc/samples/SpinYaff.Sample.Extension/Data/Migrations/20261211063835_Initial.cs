using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sample.HelloExtension.Data.Migrations
{
    /// <inheritdoc />
    public partial class Initial : SpinYaff.Data.EF.YafExtensionMigration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "{YafQ}Hello_Greeting",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BoardID = table.Column<int>(type: "INTEGER", nullable: false),
                    UserID = table.Column<int>(type: "INTEGER", nullable: false),
                    Text = table.Column<string>(type: "NVARCHAR(255)", maxLength: 255, nullable: false),
                    Created = table.Column<string>(type: "VARCHAR(8000)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_{YafQ}Hello_Greeting", x => x.ID);
                    table.ForeignKey(
                        name: "FK_{YafQ}Hello_Greeting_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_{YafQ}Hello_Greeting_BoardID_Created",
                table: "{YafQ}Hello_Greeting",
                columns: new[] { "BoardID", "Created" });

            migrationBuilder.CreateIndex(
                name: "IX_{YafQ}Hello_Greeting_UserID",
                table: "{YafQ}Hello_Greeting",
                column: "UserID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "{YafQ}Hello_Greeting");
        }
    }
}
