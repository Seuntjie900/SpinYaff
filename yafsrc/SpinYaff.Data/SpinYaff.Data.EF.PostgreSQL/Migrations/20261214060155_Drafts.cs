using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SpinYaff.Data.EF.PostgreSQL.Migrations
{
    /// <summary>
    /// The drafts of new topics and replies (upstream YAF.NET 368e55a89b): the table Draft.
    /// </summary>
    internal partial class Drafts : YafMigration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "{YafQ}Draft",
                columns: table => new
                {
                    DraftID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    ForumID = table.Column<int>(type: "integer", nullable: true),
                    TopicID = table.Column<int>(type: "integer", nullable: true),
                    Subject = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Message = table.Column<string>(type: "text", nullable: true),
                    Updated = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("{YafQ}Draft_pkey", x => x.DraftID);
                    table.ForeignKey(
                        name: "FK_{YafQ}Draft_{YafQ}Forum_ForumID",
                        column: x => x.ForumID,
                        principalTable: "{YafQ}Forum",
                        principalColumn: "ForumID");
                    table.ForeignKey(
                        name: "FK_{YafQ}Draft_{YafQ}Topic_TopicID",
                        column: x => x.TopicID,
                        principalTable: "{YafQ}Topic",
                        principalColumn: "TopicID");
                    table.ForeignKey(
                        name: "FK_{YafQ}Draft_{YafQ}User_UserID",
                        column: x => x.UserID,
                        principalTable: "{YafQ}User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateIndex(
                name: "idx_draft_userid",
                table: "{YafQ}Draft",
                column: "UserID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "{YafQ}Draft");
        }
    }
}
