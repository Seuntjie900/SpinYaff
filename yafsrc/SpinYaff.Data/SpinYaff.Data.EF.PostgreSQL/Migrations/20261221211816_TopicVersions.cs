using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;

#nullable disable

namespace SpinYaff.Data.EF.PostgreSQL.Migrations;

/// <inheritdoc />
/// <summary>
/// The versions of the product a forum is about and the version a topic applies to (upstream YAF.NET bd7208e134): Forum.Versions, Topic.Version, ScheduledTopic.Version.
/// </summary>
internal partial class TopicVersions : YafMigration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Version",
            table: "{YafQ}Topic",
            type: "character varying(50)",
            maxLength: 50,
            nullable: true)
            .Annotation("Relational:ColumnOrder", 28);

        migrationBuilder.AddColumn<string>(
            name: "Version",
            table: "{YafQ}ScheduledTopic",
            type: "character varying(50)",
            maxLength: 50,
            nullable: true)
            .Annotation("Relational:ColumnOrder", 15);

        migrationBuilder.AddColumn<string>(
            name: "Versions",
            table: "{YafQ}Forum",
            type: "character varying(255)",
            maxLength: 255,
            nullable: true)
            .Annotation("Relational:ColumnOrder", 26);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Version",
            table: "{YafQ}Topic");

        migrationBuilder.DropColumn(
            name: "Version",
            table: "{YafQ}ScheduledTopic");

        migrationBuilder.DropColumn(
            name: "Versions",
            table: "{YafQ}Forum");
    }
}
