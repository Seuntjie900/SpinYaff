using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;

#nullable disable

namespace SpinYaff.Data.EF.PostgreSQL.Migrations
{
    /// <summary>
    /// The full-text search of the database (50-11): the generated tsvector columns of the posts and the topics with
    /// their GIN indexes (<c>Scripts/FullTextSearch.sql</c>). Not in the model: the forum's queries never read them.
    /// </summary>
    internal partial class FullTextSearch : YafMigration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(YafMigrationSql.Read(typeof(FullTextSearch).Assembly, "FullTextSearch.sql"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(YafMigrationSql.Read(typeof(FullTextSearch).Assembly, "FullTextSearch.Drop.sql"));
        }
    }
}
