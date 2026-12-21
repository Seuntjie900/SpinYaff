using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;

#nullable disable

namespace SpinYaff.Data.EF.MySql.Migrations;

/// <inheritdoc />
/// <summary>
/// The indexes of the notifications of a topic and a post, the private messages and attachments of a user, the attachments of a post and the user of a sign-in (upstream YAF.NET b2507db91c); each query read the whole table. MySQL keeps its index of a foreign key instead of another index on the same column.
/// </summary>
internal partial class LookupIndexes : YafMigration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "idx_user_provideruserkey",
            table: "{YafQ}User",
            column: "ProviderUserKey");

        migrationBuilder.CreateIndex(
            name: "idx_attachment_messageid",
            table: "{YafQ}Attachment",
            column: "MessageID");

        migrationBuilder.CreateIndex(
            name: "idx_activity_messageid",
            table: "{YafQ}Activity",
            column: "MessageID");

        migrationBuilder.CreateIndex(
            name: "idx_activity_topicid",
            table: "{YafQ}Activity",
            column: "TopicID");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "idx_user_provideruserkey",
            table: "{YafQ}User");

        migrationBuilder.DropIndex(
            name: "idx_attachment_messageid",
            table: "{YafQ}Attachment");

        migrationBuilder.DropIndex(
            name: "idx_activity_messageid",
            table: "{YafQ}Activity");

        migrationBuilder.DropIndex(
            name: "idx_activity_topicid",
            table: "{YafQ}Activity");
    }
}
