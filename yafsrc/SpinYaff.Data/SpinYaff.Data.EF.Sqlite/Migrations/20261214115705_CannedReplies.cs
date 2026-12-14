using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;

#nullable disable

namespace SpinYaff.Data.EF.Sqlite.Migrations;

/// <inheritdoc />
/// <summary>
/// The canned replies of the moderators (upstream YAF.NET 067b7de12a): the table CannedReply.
/// </summary>
internal partial class CannedReplies : YafMigration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "{YafQ}CannedReply",
            columns: table => new
            {
                CannedReplyID = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                BoardID = table.Column<int>(type: "INTEGER", nullable: false),
                Title = table.Column<string>(type: "NVARCHAR(100)", maxLength: 100, nullable: false),
                Text = table.Column<string>(type: "NVARCHAR(4000)", maxLength: 4000, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_{YafQ}CannedReply", x => x.CannedReplyID);
                table.ForeignKey(
                    name: "FK_{YafQ}CannedReply_{YafQ}Board_BoardID",
                    column: x => x.BoardID,
                    principalTable: "{YafQ}Board",
                    principalColumn: "BoardID");
            });

        migrationBuilder.CreateIndex(
            name: "idx_cannedreply_boardid",
            table: "{YafQ}CannedReply",
            column: "BoardID");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "{YafQ}CannedReply");
    }
}
