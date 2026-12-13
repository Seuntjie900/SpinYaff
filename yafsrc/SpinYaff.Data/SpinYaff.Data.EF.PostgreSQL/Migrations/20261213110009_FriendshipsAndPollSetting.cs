using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;

#nullable disable

namespace SpinYaff.Data.EF.PostgreSQL.Migrations
{
    /// <summary>
    /// Data only (upstream YAF.NET 844f7abda4 and df569560ba, <c>Scripts/FriendshipsAndPollSetting.sql</c>): deletes the
    /// friendships that only one of the two members removed, and moves the value of the board setting "Allow Users
    /// Hide Poll Results" from its old registry name to its own name.
    /// </summary>
    internal partial class FriendshipsAndPollSetting : YafMigration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                YafMigrationSql.Read(typeof(FriendshipsAndPollSetting).Assembly, "FriendshipsAndPollSetting.sql"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // the deleted friendships and the old setting name are not restored
        }
    }
}
