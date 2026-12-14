using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace SpinYaff.Data.EF.MySql.Migrations;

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
                CannedReplyID = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                BoardID = table.Column<int>(type: "int", nullable: false),
                Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Text = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_{YafQ}CannedReply", x => x.CannedReplyID);
                table.ForeignKey(
                    name: "FK_{YafQ}CannedReply_{YafQ}Board_BoardID",
                    column: x => x.BoardID,
                    principalTable: "{YafQ}Board",
                    principalColumn: "BoardID");
            })
            .Annotation("MySQL:Charset", "utf8mb4");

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
