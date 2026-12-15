using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;

#nullable disable

namespace SpinYaff.Data.EF.PostgreSQL.Migrations;

/// <inheritdoc />
/// <summary>
/// The view permission of the custom profile fields (upstream YAF.NET dd9f936b63): ProfileDefinition.ViewPermission.
/// </summary>
internal partial class ProfileFieldVisibility : YafMigration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "ViewPermission",
            table: "{YafQ}ProfileDefinition",
            type: "integer",
            nullable: false,
            defaultValue: 2)
            .Annotation("Relational:ColumnOrder", 10);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ViewPermission",
            table: "{YafQ}ProfileDefinition");
    }
}
