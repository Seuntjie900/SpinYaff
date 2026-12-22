using Microsoft.EntityFrameworkCore.Migrations;
using SpinYaff.Data.EF.Migrations;

#nullable disable

namespace SpinYaff.Data.EF.SqlServer.Migrations;

/// <inheritdoc />
/// <summary>
/// The indexes of the notifications of a topic and a post, the private messages and attachments of a user, the attachments of a post and the user of a sign-in (upstream YAF.NET b2507db91c); each query read the whole table.
/// </summary>
internal partial class LookupIndexes : YafMigration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // YAF.NET 1.x and 2.x created IX_{YafQ}User_ProviderUserKey: replaced by idx_user_provideruserkey, the column
        // isn't indexed twice
        migrationBuilder.Sql(
            "IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_{YafQ}User_ProviderUserKey' AND object_id = OBJECT_ID(N'[dbo].[{YafQ}User]')) DROP INDEX [IX_{YafQ}User_ProviderUserKey] ON [dbo].[{YafQ}User];");

        migrationBuilder.CreateIndex(
            name: "idx_user_provideruserkey",
            table: "{YafQ}User",
            column: "ProviderUserKey");

        migrationBuilder.CreateIndex(
            name: "idx_privatemessage_fromuserid",
            table: "{YafQ}PrivateMessage",
            column: "FromUserId");

        migrationBuilder.CreateIndex(
            name: "idx_privatemessage_touserid",
            table: "{YafQ}PrivateMessage",
            column: "ToUserId");

        migrationBuilder.CreateIndex(
            name: "idx_attachment_messageid",
            table: "{YafQ}Attachment",
            column: "MessageID");

        migrationBuilder.CreateIndex(
            name: "idx_attachment_userid",
            table: "{YafQ}Attachment",
            column: "UserID");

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
            name: "idx_privatemessage_fromuserid",
            table: "{YafQ}PrivateMessage");

        migrationBuilder.DropIndex(
            name: "idx_privatemessage_touserid",
            table: "{YafQ}PrivateMessage");

        migrationBuilder.DropIndex(
            name: "idx_attachment_messageid",
            table: "{YafQ}Attachment");

        migrationBuilder.DropIndex(
            name: "idx_attachment_userid",
            table: "{YafQ}Attachment");

        migrationBuilder.DropIndex(
            name: "idx_activity_messageid",
            table: "{YafQ}Activity");

        migrationBuilder.DropIndex(
            name: "idx_activity_topicid",
            table: "{YafQ}Activity");
    }
}
