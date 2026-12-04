/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed to the Apache Software Foundation (ASF) under one
 * or more contributor license agreements.  See the NOTICE file
 * distributed with this work for additional information
 * regarding copyright ownership.  The ASF licenses this file
 * to you under the Apache License, Version 2.0 (the
 * "License"); you may not use this file except in compliance
 * with the License.  You may obtain a copy of the License at

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

// One-off generator (refactor plan 50-02): writes YAFNET.Data.EF/Configurations/*Configuration.cs from the OrmLite
// model definitions of the tables Migration01 creates and of the access views.
// Usage: dotnet run --project Tools/EfModelGenerator -- <output folder>
// The output is committed. After that the configurations are maintained by hand: do not run it again over them.

using System.Reflection;
using System.Text;

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;

using YAF.Types.Models;
using YAF.Types.Models.Identity;

var output = args.Length > 0 ? args[0] : "Configurations";
Directory.CreateDirectory(output);

// the tables in the order of Migration01
Type[] tables =
[
    typeof(Board), typeof(Rank), typeof(User), typeof(Category), typeof(Forum), typeof(Topic), typeof(Message),
    typeof(Thanks), typeof(Buddy), typeof(UserAlbum), typeof(UserAlbumImage), typeof(Active), typeof(ActiveAccess),
    typeof(Activity), typeof(AdminPageUserAccess), typeof(Group), typeof(BannedIP), typeof(BannedName),
    typeof(BannedEmail), typeof(BannedUserAgent), typeof(BannedCountry), typeof(CheckEmail), typeof(Poll),
    typeof(Choice), typeof(PollVote), typeof(AccessMask), typeof(ForumAccess), typeof(MessageHistory),
    typeof(MessageReported), typeof(MessageReportedAudit), typeof(WatchForum), typeof(WatchTopic), typeof(Attachment),
    typeof(UserGroup), typeof(GroupPageAccess), typeof(ExternalLink), typeof(UserNotificationPreference),
    typeof(UserForum), typeof(PrivateMessage), typeof(ReplaceWords), typeof(SpamWords), typeof(Registry),
    typeof(EventLog), typeof(BBCode), typeof(Medal), typeof(GroupMedal), typeof(UserMedal), typeof(Achievement),
    typeof(UserAchievement), typeof(IgnoreUser), typeof(TopicReadTracking), typeof(ForumReadTracking),
    typeof(ReputationVote), typeof(Tag), typeof(TopicTag), typeof(ProfileDefinition), typeof(ProfileCustom),
    typeof(DeviceSubscription), typeof(AspNetUsers), typeof(AspNetRoles), typeof(AspNetUserClaims),
    typeof(AspNetUserLogins), typeof(AspNetUserRoles)
];

Type[] views = [typeof(VAccess), typeof(VaccessGroup), typeof(VaccessNull), typeof(VaccessUser), typeof(VAccessFull)];

var header = FindHeaderSource();

var list = new StringBuilder();

foreach (var type in tables)
{
    Write(type, isView: false);
}

foreach (var type in views)
{
    Write(type, isView: true);
}

Console.WriteLine(list);
return;

void Write(Type type, bool isView)
{
    var modelDef = type.GetModelMetadata();
    var modelName = modelDef.ModelName;
    var className = $"{type.Name}Configuration";
    var sb = new StringBuilder();

    sb.Append(header);
    sb.AppendLine("namespace YAF.Data.EF.Configurations;");
    sb.AppendLine();
    sb.AppendLine("using Microsoft.EntityFrameworkCore;");
    sb.AppendLine("using Microsoft.EntityFrameworkCore.Metadata.Builders;");
    sb.AppendLine();
    sb.AppendLine(type.Namespace == "YAF.Types.Models.Identity" ? "using YAF.Types.Models.Identity;" : "using YAF.Types.Models;");
    sb.AppendLine();
    sb.AppendLine("/// <summary>");
    sb.AppendLine($"/// The mapping of <see cref=\"{type.Name}\"/> ({(isView ? "view" : "table")} <c>{modelName}</c>), generated from the OrmLite model definition (50-02).");
    sb.AppendLine("/// </summary>");
    sb.AppendLine("/// <param name=\"names\">The names of the database objects.</param>");
    sb.AppendLine($"public sealed class {className}(YafDbNames names) : IEntityTypeConfiguration<{type.Name}>");
    sb.AppendLine("{");
    sb.AppendLine("    /// <inheritdoc />");
    sb.AppendLine($"    public void Configure(EntityTypeBuilder<{type.Name}> builder)");
    sb.AppendLine("    {");

    if (isView)
    {
        sb.AppendLine($"        builder.HasNoKey().ToView(names.Table(\"{modelName}\"), names.Schema);");
    }
    else
    {
        sb.AppendLine($"        builder.ToTable(names.Table(\"{modelName}\"), names.Schema);");

        // primary key
        if (modelDef.CompositePrimaryKeys.Count > 0)
        {
            var keys = modelDef.CompositePrimaryKeys[0].FieldNames.Select(f => $"x.{f}");
            sb.AppendLine($"        builder.HasKey(x => new {{ {string.Join(", ", keys)} }}).HasName(names.CompositePrimaryKey(\"{modelName}\"));");
        }
        else
        {
            var pk = modelDef.PrimaryKey;
            sb.AppendLine($"        builder.HasKey(x => x.{pk.Name}).HasName(names.PrimaryKey(\"{modelName}\"));");
        }
    }

    sb.AppendLine();

    var compositeKeyFields = modelDef.CompositePrimaryKeys.SelectMany(c => c.FieldNames).ToHashSet();

    // columns
    foreach (var fieldDef in modelDef.FieldDefinitions)
    {
        var calls = new List<string>();

        if (fieldDef.Alias != null && fieldDef.Alias != fieldDef.Name)
        {
            calls.Add($"HasColumnName(\"{fieldDef.Alias}\")");
        }

        var isKey = !isView && (fieldDef.IsPrimaryKey && modelDef.CompositePrimaryKeys.Count == 0 || compositeKeyFields.Contains(fieldDef.Name));

        if (!isView && fieldDef.AutoIncrement)
        {
            calls.Add("ValueGeneratedOnAdd()");
        }
        else if (isKey && (fieldDef.FieldType == typeof(int) || fieldDef.FieldType == typeof(long) || fieldDef.FieldType == typeof(short)))
        {
            // OrmLite does not generate the value of a key without [AutoIncrement]
            calls.Add("ValueGeneratedNever()");
        }

        var underlying = Nullable.GetUnderlyingType(fieldDef.FieldType);
        var isRefType = !fieldDef.FieldType.IsValueType;

        if (isRefType && !fieldDef.IsNullable)
        {
            calls.Add("IsRequired()");
        }
        else if (underlying == null && !isRefType)
        {
            // a value type is required anyway
        }

        if (fieldDef.CustomFieldDefinition == OrmLiteVariables.MaxTextUnicode)
        {
            calls.Add("IsMaxText()");
        }
        else if (fieldDef.CustomFieldDefinition != null)
        {
            calls.Add($"HasColumnType(\"{fieldDef.CustomFieldDefinition}\") /* TODO: custom field definition */");
        }
        else if (fieldDef.FieldType == typeof(string))
        {
            var length = fieldDef.PropertyInfo.GetCustomAttribute<StringLengthAttribute>()?.MaximumLength;
            calls.Add(length.HasValue ? $"HasMaxLength({length.Value})" : "IsDefaultLengthText()");
        }

        if (!string.IsNullOrEmpty(fieldDef.DefaultValue))
        {
            calls.Add($"HasDefaultValue({DefaultLiteral(fieldDef)})");
        }

        if (fieldDef.IsComputed)
        {
            calls.Add($"/* TODO: computed {fieldDef.ComputeExpression} */");
        }

        if (calls.Count > 0)
        {
            sb.AppendLine($"        builder.Property(x => x.{fieldDef.Name}).{string.Join(".", calls)};");
        }
        else
        {
            sb.AppendLine($"        builder.Property(x => x.{fieldDef.Name});");
        }
    }

    // ignored properties: [Ignore] and the navigations
    var mapped = modelDef.FieldDefinitions.Select(f => f.Name).ToHashSet();
    var navigations = new List<(PropertyInfo Navigation, string ForeignKey)>();

    foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
    {
        if (mapped.Contains(property.Name))
        {
            continue;
        }

        if (property.GetCustomAttribute<ReferenceAttribute>() != null)
        {
            var fk = new[] { $"{property.Name}ID", $"{property.Name}Id" }.FirstOrDefault(mapped.Contains)
                     ?? modelDef.FieldDefinitions.FirstOrDefault(f => f.ForeignKey?.ReferenceType == property.PropertyType)?.Name;

            if (fk != null && !typeof(System.Collections.IEnumerable).IsAssignableFrom(property.PropertyType))
            {
                navigations.Add((property, fk));
                continue;
            }
        }

        if (property.CanWrite && property.CanRead || property.GetCustomAttribute<IgnoreAttribute>() != null)
        {
            sb.AppendLine($"        builder.Ignore(x => x.{property.Name});");
        }
    }

    if (!isView)
    {
        // foreign keys
        foreach (var fieldDef in modelDef.FieldDefinitions.Where(f => f.ForeignKey != null))
        {
            var refType = fieldDef.ForeignKey.ReferenceType;
            var refModelName = refType.GetModelMetadata().ModelName;
            var navigation = navigations.FirstOrDefault(n => n.ForeignKey == fieldDef.Name);
            var hasOne = navigation.Navigation != null ? $"HasOne(x => x.{navigation.Navigation.Name})" : $"HasOne<{refType.Name}>()";
            var onDelete = fieldDef.ForeignKey.OnDelete?.ToUpperInvariant() switch
            {
                "CASCADE" => "DeleteBehavior.Cascade",
                "SET NULL" => "DeleteBehavior.SetNull",
                "RESTRICT" => "DeleteBehavior.Restrict",
                null or "" or "NO ACTION" => "DeleteBehavior.NoAction",
                var other => $"DeleteBehavior.NoAction /* TODO: {other} */"
            };

            sb.AppendLine();
            sb.AppendLine($"        builder.{hasOne}.WithMany().HasForeignKey(x => x.{fieldDef.Name})");
            sb.AppendLine($"            .HasConstraintName(names.ForeignKey(\"{modelName}\", \"{refModelName}\", \"{fieldDef.FieldName}\"))");
            sb.AppendLine($"            .OnDelete({onDelete});");
        }

        // indexes
        foreach (var fieldDef in modelDef.FieldDefinitions.Where(f => f.IsIndexed))
        {
            var name = fieldDef.IndexName != null ? $"\"{fieldDef.IndexName}\"" : $"names.Index(\"{modelName}\", \"{fieldDef.FieldName}\", {(fieldDef.IsUniqueIndex ? "true" : "false")})";
            sb.AppendLine();
            sb.AppendLine($"        builder.HasIndex(x => x.{fieldDef.Name}, {name}){(fieldDef.IsUniqueIndex ? ".IsUnique()" : "")};");
        }

        foreach (var index in modelDef.CompositeIndexes)
        {
            var fields = index.FieldNames.Select(f => f.Split(' ')[0]).ToList();
            var name = index.Name != null ? $"\"{index.Name}\"" : $"names.Index(\"{modelName}\", \"{string.Join("_", fields.Select(f => modelDef.GetFieldDefinition(f).FieldName))}\", {(index.Unique ? "true" : "false")})";
            sb.AppendLine();
            sb.AppendLine($"        builder.HasIndex(x => new {{ {string.Join(", ", fields.Select(f => $"x.{f}"))} }}, {name}){(index.Unique ? ".IsUnique()" : "")};");
        }

        // unique constraints, mapped as unique indexes with the constraint name
        foreach (var fieldDef in modelDef.FieldDefinitions.Where(f => f.IsUniqueConstraint))
        {
            sb.AppendLine();
            sb.AppendLine($"        builder.HasIndex(x => x.{fieldDef.Name}, names.UniqueConstraint(\"{modelName}\", \"{fieldDef.FieldName}\")).IsUnique();");
        }

        foreach (var constraint in modelDef.UniqueConstraints)
        {
            var fields = constraint.FieldNames.ToList();
            var name = constraint.Name != null ? $"names.NamedConstraint(\"{constraint.Name}\")" : $"names.UniqueConstraint(\"{modelName}\", {string.Join(", ", fields.Select(f => $"\"{f}\""))})";
            sb.AppendLine();
            sb.AppendLine($"        builder.HasIndex(x => new {{ {string.Join(", ", fields.Select(f => $"x.{modelDef.GetFieldDefinition(f)?.Name ?? f}"))} }}, {name}).IsUnique();");
        }
    }

    sb.AppendLine("    }");
    sb.AppendLine("}");

    var text = sb.ToString().Replace("\r\n", "\n").Replace("\n", "\r\n");
    File.WriteAllText(Path.Combine(output, $"{className}.cs"), text, new UTF8Encoding(false));

    list.AppendLine($"        modelBuilder.ApplyConfiguration(new {className}(names));");
}

static string DefaultLiteral(FieldDefinition fieldDef)
{
    var type = Nullable.GetUnderlyingType(fieldDef.FieldType) ?? fieldDef.FieldType;
    var value = fieldDef.DefaultValue.Trim('\'');

    if (type == typeof(bool))
    {
        return value is "1" or "true" or "True" ? "true" : "false";
    }

    if (type == typeof(string))
    {
        return $"\"{value}\"";
    }

    if (type == typeof(short))
    {
        return $"(short){value}";
    }

    return value;
}

static string FindHeaderSource()
{
    // the license header of this file
    var dir = AppContext.BaseDirectory;
    while (dir != null && !File.Exists(Path.Combine(dir, "Program.cs")))
    {
        dir = Path.GetDirectoryName(dir);
    }

    var text = File.ReadAllText(Path.Combine(dir!, "Program.cs"));
    return text[..(text.IndexOf("*/", StringComparison.Ordinal) + 2)] + Environment.NewLine + Environment.NewLine;
}
