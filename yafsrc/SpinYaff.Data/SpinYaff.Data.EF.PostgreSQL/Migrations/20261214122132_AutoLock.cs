using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;

#nullable disable

namespace SpinYaff.Data.EF.PostgreSQL.Migrations;

/// <inheritdoc />
/// <summary>
/// The auto-lock of topics (upstream YAF.NET 3cc170de7d): the columns AutoLockDays and AutoLockSolvedDays of the table Forum.
/// </summary>
internal partial class AutoLock : YafMigration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "AutoLockDays",
            table: "{YafQ}Forum",
            type: "integer",
            nullable: true)
            .Annotation("Relational:ColumnOrder", 24);

        migrationBuilder.AddColumn<int>(
            name: "AutoLockSolvedDays",
            table: "{YafQ}Forum",
            type: "integer",
            nullable: true)
            .Annotation("Relational:ColumnOrder", 25);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AutoLockDays",
            table: "{YafQ}Forum");

        migrationBuilder.DropColumn(
            name: "AutoLockSolvedDays",
            table: "{YafQ}Forum");
    }
}
