using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

using SpinYaff.Data.EF.Migrations;

#nullable disable

namespace SpinYaff.Data.EF.MySql.Migrations;

/// <inheritdoc />
/// <summary>
/// Texts with emoji in every column (upstream YAF.NET d3ab899959): the columns OrmLite created as NVARCHAR are utf8mb3, the
/// national character set of MySQL and MariaDB, which can not store an emoji (e.g. a mail about a topic with an emoji in its
/// name failed with "Incorrect string value"). The tables with such columns are converted to utf8mb4, the character set of
/// the other columns. The foreign keys on text columns are dropped before and added again after (MySQL and MariaDB don't
/// change a key column, also not with the foreign key checks off), like upstream's Migration01.ConvertToUtf8Mb4.
/// </summary>
internal partial class Utf8Mb4 : YafMigration
{
    /// <summary>
    /// The tables that have NVARCHAR columns in version 1026.
    /// </summary>
    private readonly static string[] Tables =
    [
        "{YafQ}AccessMask",
        "{YafQ}Achievement",
        "{YafQ}Active",
        "{YafQ}Activity",
        "{YafQ}AdminPageUserAccess",
        "{YafQ}AspNetRoles",
        "{YafQ}AspNetUserClaims",
        "{YafQ}AspNetUserLogins",
        "{YafQ}AspNetUserPasskeys",
        "{YafQ}AspNetUserRoles",
        "{YafQ}AspNetUsers",
        "{YafQ}Attachment",
        "{YafQ}BBCode",
        "{YafQ}BannedCountry",
        "{YafQ}BannedEmail",
        "{YafQ}BannedIP",
        "{YafQ}BannedName",
        "{YafQ}Board",
        "{YafQ}Bookmark",
        "{YafQ}CannedReply",
        "{YafQ}Category",
        "{YafQ}CheckEmail",
        "{YafQ}Choice",
        "{YafQ}DeviceSubscription",
        "{YafQ}Draft",
        "{YafQ}EventLog",
        "{YafQ}ExternalLink",
        "{YafQ}Forum",
        "{YafQ}Group",
        "{YafQ}GroupMedal",
        "{YafQ}GroupPageAccess",
        "{YafQ}MailQueue",
        "{YafQ}Medal",
        "{YafQ}Message",
        "{YafQ}MessageHistory",
        "{YafQ}Poll",
        "{YafQ}ProfileDefinition",
        "{YafQ}Rank",
        "{YafQ}Registry",
        "{YafQ}Replace_Words",
        "{YafQ}ScheduledTopic",
        "{YafQ}Spam_Words",
        "{YafQ}TopicEvent",
        "{YafQ}User",
        "{YafQ}UserAlbum",
        "{YafQ}UserAlbumImage",
        "{YafQ}UserMedal",
        "{YafQ}UserNote",
        "{YafQ}UserNotificationPreference",
        "{YafQ}UserWarning"
    ];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        var tables = new HashSet<string>(Tables, StringComparer.Ordinal);

        // the foreign keys on text columns of the converted tables (their names are the ones of the databases, also of
        // the upgraded ones)
        var keys = this.TargetModel.GetEntityTypes()
            .SelectMany(entityType => entityType.GetDeclaredForeignKeys())
            .Where(
                key => key.Properties.Any(property => property.ClrType == typeof(string))
                       && (tables.Contains(key.DeclaringEntityType.GetTableName())
                           || tables.Contains(key.PrincipalEntityType.GetTableName())))
            .ToList();

        foreach (var key in keys)
        {
            migrationBuilder.DropForeignKey(key.GetConstraintName(), key.DeclaringEntityType.GetTableName());
        }

        var sql = new StringBuilder("SET FOREIGN_KEY_CHECKS = 0;\n");

        foreach (var table in Tables)
        {
            sql.Append($"ALTER TABLE `{table}` CONVERT TO CHARACTER SET utf8mb4;\n");
        }

        sql.Append("SET FOREIGN_KEY_CHECKS = 1;");

        migrationBuilder.Sql(sql.ToString());

        foreach (var key in keys)
        {
            migrationBuilder.AddForeignKey(
                key.GetConstraintName(),
                key.DeclaringEntityType.GetTableName(),
                [.. key.Properties.Select(property => property.GetColumnName())],
                key.PrincipalEntityType.GetTableName(),
                principalColumns: [.. key.PrincipalKey.Properties.Select(property => property.GetColumnName())],
                onDelete: ToReferentialAction(key.DeleteBehavior));
        }
    }

    /// <summary>
    /// The action of the database when the referenced row is deleted, as EF Core creates it.
    /// </summary>
    /// <param name="deleteBehavior">The delete behavior of the key.</param>
    /// <returns>The referential action.</returns>
    private static ReferentialAction ToReferentialAction(DeleteBehavior deleteBehavior)
    {
        return deleteBehavior switch
        {
            DeleteBehavior.Cascade => ReferentialAction.Cascade,
            DeleteBehavior.SetNull => ReferentialAction.SetNull,
            DeleteBehavior.Restrict => ReferentialAction.Restrict,
            _ => ReferentialAction.NoAction
        };
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // the texts are kept in utf8mb4: a text with an emoji could not be converted back
    }
}
