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

namespace SpinYaff.Data.Legacy;

using System.Reflection;

using ServiceStack.OrmLite.Base.Text;

/// <summary>
/// The OrmLite attributes of the models of SpinYaff.Types (their table and column names, keys, indexes, defaults and
/// references): the models have no ServiceStack attributes since 50-14, the legacy upgrade adds them at runtime before
/// OrmLite reads a model. Generated once from the attributes the models had (see the 50-14 notes);
/// a change of a model that the upgrade steps use is made here too.
/// </summary>
internal static class LegacyModelAttributes
{
    private static readonly System.Threading.Lock Sync = new();

    private static bool registered;

    /// <summary>
    /// Adds the attributes, once.
    /// </summary>
    public static void Register()
    {
        lock (Sync)
        {
            if (registered)
            {
                return;
            }

            registered = true;
        }

        // the static constructor of JsConfig clears the runtime attributes (JsConfig.Reset): it runs first
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(
            typeof(global::ServiceStack.OrmLite.Base.Text.JsConfig).TypeHandle);

        Property(typeof(global::SpinYaff.Types.Models.AccessMask), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"AccessMaskID"));
        Property(typeof(global::SpinYaff.Types.Models.AccessMask), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.AccessMask), "Flags").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.AccessMask), "AccessFlags").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.AccessMask), "Name").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.AccessMask), "SortOrder").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.Achievement), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Achievement), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"AchievementID"),
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.PrimaryKeyAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Achievement), "Name").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100));
        Property(typeof(global::SpinYaff.Types.Models.Achievement), "Description").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Achievement), "TextKey").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.Achievement), "Icon").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.Achievement), "Type").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Achievement), "Threshold").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Achievement), "Points").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.Achievement), "Rarity").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.Achievement), "IsActive").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(typeof(bool), @"1"));
        Property(typeof(global::SpinYaff.Types.Models.Achievement), "AchievementType").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Achievement), "AchievementRarity").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Achievement), "AchievementExtraType").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Achievement), "HasExtraGoal").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        typeof(global::SpinYaff.Types.Models.Active).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"SessionID", @"BoardID"));
        Property(typeof(global::SpinYaff.Types.Models.Active), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Active), "Browser").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.Active), "ActiveFlags").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Active), "ForumID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Forum)));
        Property(typeof(global::SpinYaff.Types.Models.Active), "ForumPage").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(1024));
        Property(typeof(global::SpinYaff.Types.Models.Active), "IP").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(39));
        Property(typeof(global::SpinYaff.Types.Models.Active), "LastActive").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Active), "Referer").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(500));
        Property(typeof(global::SpinYaff.Types.Models.Active), "Path").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(500));
        Property(typeof(global::SpinYaff.Types.Models.Active), "Country").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100));
        Property(typeof(global::SpinYaff.Types.Models.Active), "Login").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Active), "Platform").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.Active), "UserAgent").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(300));
        Property(typeof(global::SpinYaff.Types.Models.Active), "SessionID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.Active), "TopicID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Topic)));
        Property(typeof(global::SpinYaff.Types.Models.Active), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.ActiveAccess).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"UserID", @"ForumID"));
        Property(typeof(global::SpinYaff.Types.Models.ActiveAccess), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ActiveAccess), "DeleteAccess").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ActiveAccess), "ForumID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ActiveAccess), "IsAdmin").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ActiveAccess), "IsForumModerator").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ActiveAccess), "IsGuestX").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(typeof(bool), @"1"));
        Property(typeof(global::SpinYaff.Types.Models.ActiveAccess), "IsModerator").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ActiveAccess), "ModeratorAccess").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ActiveAccess), "PollAccess").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ActiveAccess), "PostAccess").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ActiveAccess), "PriorityAccess").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ActiveAccess), "ReadAccess").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ActiveAccess), "ReplyAccess").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ActiveAccess), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ActiveAccess), "VoteAccess").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.Activity).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositeIndexAttribute(@"UserID", @"Notification", @"Created"));
        Property(typeof(global::SpinYaff.Types.Models.Activity), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Activity), "ActivityFlags").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Activity), "Notification").AddAttributes(
            new global::ServiceStack.DataAnnotations.DefaultAttribute(typeof(bool), @"0"));
        Property(typeof(global::SpinYaff.Types.Models.Activity), "TypeKey").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(128));
        Property(typeof(global::SpinYaff.Types.Models.Activity), "EntityType").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(64));
        Property(typeof(global::SpinYaff.Types.Models.Activity), "EntityKey").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(128));
        Property(typeof(global::SpinYaff.Types.Models.Activity), "Url").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(1024));
        Property(typeof(global::SpinYaff.Types.Models.Activity), "Data").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        typeof(global::SpinYaff.Types.Models.AdminPageUserAccess).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"UserID", @"PageName"));
        Property(typeof(global::SpinYaff.Types.Models.AdminPageUserAccess), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)));
        Property(typeof(global::SpinYaff.Types.Models.AdminPageUserAccess), "PageName").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(128));
        Property(typeof(global::SpinYaff.Types.Models.AdminPageUserAccess), "ReadAccess").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Attachment), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"AttachmentID"));
        Property(typeof(global::SpinYaff.Types.Models.Attachment), "FileName").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Attachment), "Bytes").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Attachment), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.Attachment), "ContentType").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.Attachment), "Downloads").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Attachment), "Selected").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.BBCode), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"BBCodeID"));
        Property(typeof(global::SpinYaff.Types.Models.BBCode), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.BBCode), "Name").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.BBCode), "Description").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(4000));
        Property(typeof(global::SpinYaff.Types.Models.BBCode), "OnClickJS").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(1000));
        Property(typeof(global::SpinYaff.Types.Models.BBCode), "DisplayJS").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.BBCode), "EditJS").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.BBCode), "DisplayCSS").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.BBCode), "SearchRegex").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.BBCode), "ReplaceRegex").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.BBCode), "Variables").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(1000));
        Property(typeof(global::SpinYaff.Types.Models.BBCode), "ModuleClass").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.BBCode), "ExecOrder").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.BBCode), "Selected").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.BannedCountry), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"ID"));
        Property(typeof(global::SpinYaff.Types.Models.BannedCountry), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.BannedCountry), "Country").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(4));
        typeof(global::SpinYaff.Types.Models.BannedEmail).AddAttributes(
            new global::ServiceStack.DataAnnotations.UniqueConstraintAttribute(@"BoardID", @"Mask"));
        Property(typeof(global::SpinYaff.Types.Models.BannedEmail), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"ID"));
        Property(typeof(global::SpinYaff.Types.Models.BannedEmail), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.BannedEmail), "Mask").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.BannedEmail), "Since").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.BannedEmail), "Reason").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(128));
        typeof(global::SpinYaff.Types.Models.BannedIP).AddAttributes(
            new global::ServiceStack.DataAnnotations.UniqueConstraintAttribute(@"BoardID", @"Mask"));
        Property(typeof(global::SpinYaff.Types.Models.BannedIP), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"ID"));
        Property(typeof(global::SpinYaff.Types.Models.BannedIP), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.BannedIP), "Mask").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(56));
        Property(typeof(global::SpinYaff.Types.Models.BannedIP), "Since").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.BannedIP), "Reason").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(128));
        typeof(global::SpinYaff.Types.Models.BannedName).AddAttributes(
            new global::ServiceStack.DataAnnotations.UniqueConstraintAttribute(@"BoardID", @"Mask"));
        Property(typeof(global::SpinYaff.Types.Models.BannedName), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"ID"));
        Property(typeof(global::SpinYaff.Types.Models.BannedName), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.BannedName), "Mask").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.BannedName), "Since").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.BannedName), "Reason").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(128));
        Property(typeof(global::SpinYaff.Types.Models.BannedUserAgent), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"ID"));
        Property(typeof(global::SpinYaff.Types.Models.BannedUserAgent), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.BannedUserAgent), "UserAgent").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.Board), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"BoardID"));
        Property(typeof(global::SpinYaff.Types.Models.Board), "Name").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.Board), "Description").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        typeof(global::SpinYaff.Types.Models.Buddy).AddAttributes(
            new global::ServiceStack.DataAnnotations.UniqueConstraintAttribute(@"FromUserID", @"ToUserID"));
        Property(typeof(global::SpinYaff.Types.Models.Buddy), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Buddy), "FromUserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Buddy), "ToUserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Buddy), "Approved").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Buddy), "Requested").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.Category).AddAttributes(
            new global::ServiceStack.DataAnnotations.UniqueConstraintAttribute(@"BoardID", @"Name"));
        Property(typeof(global::SpinYaff.Types.Models.Category), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"CategoryID"));
        Property(typeof(global::SpinYaff.Types.Models.Category), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Category), "Name").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(128));
        Property(typeof(global::SpinYaff.Types.Models.Category), "SortOrder").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Category), "CategoryImage").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Category), "Flags").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(1));
        Property(typeof(global::SpinYaff.Types.Models.Category), "CategoryFlags").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        typeof(global::SpinYaff.Types.Models.CheckEmail).AddAttributes(
            new global::ServiceStack.DataAnnotations.UniqueConstraintAttribute(@"Hash"));
        Property(typeof(global::SpinYaff.Types.Models.CheckEmail), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"CheckEmailID"));
        Property(typeof(global::SpinYaff.Types.Models.CheckEmail), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.CheckEmail), "Email").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.CheckEmail), "Created").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.CheckEmail), "Hash").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Choice), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"ChoiceID"));
        Property(typeof(global::SpinYaff.Types.Models.Choice), "PollID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Poll)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Choice), "ChoiceName").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"Choice"),
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.Choice), "Votes").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Choice), "ObjectPath").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        typeof(global::SpinYaff.Types.Models.DeviceSubscription).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"UserID", @"Device"));
        Property(typeof(global::SpinYaff.Types.Models.DeviceSubscription), "Device").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.DeviceSubscription), "UserAgent").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.DeviceSubscription), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.DeviceSubscription), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.DeviceSubscription), "EndPoint").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.DeviceSubscription), "P256dh").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.DeviceSubscription), "Auth").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.EventLog), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"EventLogID"));
        Property(typeof(global::SpinYaff.Types.Models.EventLog), "EventTime").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.EventLog), "Source").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.EventLog), "Description").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.EventLog), "Type").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.EventLog), "EventType").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.EventLog), "Exception").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        typeof(global::SpinYaff.Types.Models.ExternalLink).AddAttributes(
            new global::ServiceStack.DataAnnotations.UniqueConstraintAttribute(@"ExtensionName", @"EntityType", @"EntityKey", @"TopicID", @"AttachmentID") { Name = @"UC_ExternalLink_Entity" });
        Property(typeof(global::SpinYaff.Types.Models.ExternalLink), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"ExternalLinkID"));
        Property(typeof(global::SpinYaff.Types.Models.ExternalLink), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ExternalLink), "ExtensionName").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(64));
        Property(typeof(global::SpinYaff.Types.Models.ExternalLink), "EntityType").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(64));
        Property(typeof(global::SpinYaff.Types.Models.ExternalLink), "EntityKey").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(128));
        Property(typeof(global::SpinYaff.Types.Models.ExternalLink), "TopicID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Topic)),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ExternalLink), "AttachmentID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Attachment)));
        Property(typeof(global::SpinYaff.Types.Models.ExternalLink), "Created").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ExternalLink), "Entity").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        typeof(global::SpinYaff.Types.Models.FileExtension).AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"Extension"));
        Property(typeof(global::SpinYaff.Types.Models.FileExtension), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"ExtensionID"));
        Property(typeof(global::SpinYaff.Types.Models.FileExtension), "BoardId").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(1));
        Property(typeof(global::SpinYaff.Types.Models.FileExtension), "Extension").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(10));
        typeof(global::SpinYaff.Types.Models.Forum).AddAttributes(
            new global::ServiceStack.DataAnnotations.UniqueConstraintAttribute(@"CategoryID", @"Name"));
        Property(typeof(global::SpinYaff.Types.Models.Forum), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"ForumID"));
        Property(typeof(global::SpinYaff.Types.Models.Forum), "Category").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferenceAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Forum), "CategoryID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Category)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Forum), "ParentID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Forum)),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Forum), "Name").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.Forum), "Description").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Forum), "SortOrder").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Forum), "LastUserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)));
        Property(typeof(global::SpinYaff.Types.Models.Forum), "LastUserName").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Forum), "LastUserDisplayName").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Forum), "NumTopics").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Forum), "NumPosts").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Forum), "RemoteURL").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100));
        Property(typeof(global::SpinYaff.Types.Models.Forum), "Flags").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.Forum), "ForumFlags").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());

        // the view permission of the custom profile fields is added by the EF migration ProfileFieldVisibility
        Property(typeof(global::SpinYaff.Types.Models.ProfileDefinition), "ViewPermission").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        // the auto-lock columns are added by the EF migration AutoLock after the legacy upgrade (upstream fixed the
        // same failure in 7953d72c16: the old upgrade steps read the forums before the columns existed)
        Property(typeof(global::SpinYaff.Types.Models.Forum), "AutoLockDays").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        // the versions of the product (Forum.Versions, Topic.Version) are added by the EF migration TopicVersions after
        // the legacy upgrade
        Property(typeof(global::SpinYaff.Types.Models.Forum), "Versions").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Topic), "Version").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Forum), "AutoLockSolvedDays").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Forum), "ThemeURL").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.Forum), "ImageURL").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(128));
        Property(typeof(global::SpinYaff.Types.Models.Forum), "Styles").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Forum), "IsModeratedNewTopicOnly").AddAttributes(
            new global::ServiceStack.DataAnnotations.DefaultAttribute(typeof(bool), @"0"));
        typeof(global::SpinYaff.Types.Models.ForumAccess).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"GroupID", @"ForumID"));
        Property(typeof(global::SpinYaff.Types.Models.ForumAccess), "GroupID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Group)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ForumAccess), "ForumID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Forum)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ForumAccess), "AccessMaskID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.AccessMask)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.ForumReadTracking).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"UserID", @"ForumID"));
        Property(typeof(global::SpinYaff.Types.Models.ForumReadTracking), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ForumReadTracking), "ForumID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Forum)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ForumReadTracking), "LastAccessDate").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.Group).AddAttributes(
            new global::ServiceStack.DataAnnotations.UniqueConstraintAttribute(@"BoardID", @"Name"));
        Property(typeof(global::SpinYaff.Types.Models.Group), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"GroupID"));
        Property(typeof(global::SpinYaff.Types.Models.Group), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Group), "Name").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Group), "GroupFlags").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Group), "Flags").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.Group), "Style").AddAttributes(
            new global::ServiceStack.DataAnnotations.IndexAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Group), "SortOrder").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.Group), "Description").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(128));
        Property(typeof(global::SpinYaff.Types.Models.Group), "UsrSigChars").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.Group), "UsrSigBBCodes").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Group), "UsrAlbums").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.Group), "UsrAlbumImages").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        typeof(global::SpinYaff.Types.Models.GroupMedal).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"MedalID", @"GroupID"));
        Property(typeof(global::SpinYaff.Types.Models.GroupMedal), "GroupID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Group)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.GroupMedal), "MedalID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Medal)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.GroupMedal), "Message").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100));
        Property(typeof(global::SpinYaff.Types.Models.GroupMedal), "Hide").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(typeof(bool), @"0"));
        Property(typeof(global::SpinYaff.Types.Models.GroupMedal), "SortOrder").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(255));
        typeof(global::SpinYaff.Types.Models.GroupPageAccess).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"GroupID", @"PageName"));
        Property(typeof(global::SpinYaff.Types.Models.GroupPageAccess), "GroupID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Group)));
        Property(typeof(global::SpinYaff.Types.Models.GroupPageAccess), "PageName").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(128));
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetRoles<>), "Id").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(56));
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetRoles<>), "Name").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50),
            new global::ServiceStack.DataAnnotations.IndexAttribute() { Unique = true },
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetRoles<>), "NormalizedName").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUserClaims<>), "UserId").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(56),
            new global::ServiceStack.DataAnnotations.ForeignKeyAttribute(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers)) { OnDelete = @"CASCADE" },
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.Identity.AspNetUserLogins).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"UserId", @"LoginProvider", @"ProviderKey"));
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUserLogins<>), "UserId").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(56),
            new global::ServiceStack.DataAnnotations.ForeignKeyAttribute(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers)) { OnDelete = @"CASCADE" },
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUserLogins<>), "LoginProvider").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(128),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUserLogins<>), "ProviderKey").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(128),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.Identity.AspNetUserRoles).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"UserId", @"RoleId"));
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUserRoles<,>), "UserId").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(56),
            new global::ServiceStack.DataAnnotations.ForeignKeyAttribute(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers)) { OnDelete = @"CASCADE" },
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUserRoles<,>), "RoleId").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(56),
            new global::ServiceStack.DataAnnotations.PrimaryKeyAttribute(),
            new global::ServiceStack.DataAnnotations.ForeignKeyAttribute(typeof(global::SpinYaff.Types.Models.Identity.AspNetRoles)) { OnDelete = @"CASCADE" },
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers<>), "Id").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(56),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers<>), "UserName").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50),
            new global::ServiceStack.DataAnnotations.IndexAttribute() { Unique = true },
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers<>), "Email").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers<>), "PasswordHash").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100));
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers<>), "SecurityStamp").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100));
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers<>), "PhoneNumber").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(40));
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers<>), "NormalizedUserName").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers<>), "NormalizedEmail").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers<>), "Profile_Blog").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers<>), "Profile_Homepage").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers<>), "Profile_Interests").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(4000));
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers<>), "Profile_Location").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers<>), "Profile_Country").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(2));
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers<>), "Profile_Region").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers<>), "Profile_City").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers<>), "Profile_Occupation").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(400));
        Property(typeof(global::SpinYaff.Types.Models.Identity.AspNetUsers<>), "Profile_RealName").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        typeof(global::SpinYaff.Types.Models.IgnoreUser).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"UserID", @"IgnoredUserID"));
        Property(typeof(global::SpinYaff.Types.Models.IgnoreUser), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.IgnoreUser), "IgnoredUserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Medal), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Medal), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"MedalID"),
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.PrimaryKeyAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Medal), "Name").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100));
        Property(typeof(global::SpinYaff.Types.Models.Medal), "Description").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.Medal), "Message").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100));
        Property(typeof(global::SpinYaff.Types.Models.Medal), "Category").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.Medal), "MedalURL").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(250));
        Property(typeof(global::SpinYaff.Types.Models.Medal), "Flags").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.Medal), "MedalFlags").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Message), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"MessageID"));
        Property(typeof(global::SpinYaff.Types.Models.Message), "TopicName").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Message), "Topic").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferenceAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Message), "TopicID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Topic)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Message), "Position").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Message), "Indent").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Message), "User").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferenceAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Message), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Message), "UserName").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Message), "Posted").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Message), "MessageText").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"Message"),
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.Message), "IP").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(39));
        Property(typeof(global::SpinYaff.Types.Models.Message), "Flags").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(23),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Message), "MessageFlags").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Message), "EditReason").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100));
        Property(typeof(global::SpinYaff.Types.Models.Message), "Signature").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Message), "IsModeratorChanged").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(typeof(bool), @"0"));
        Property(typeof(global::SpinYaff.Types.Models.Message), "DeleteReason").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100));
        Property(typeof(global::SpinYaff.Types.Models.Message), "ExternalMessageId").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Message), "UserDisplayName").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Message), "AnswerMessageId").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        typeof(global::SpinYaff.Types.Models.MessageHistory).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"MessageID", @"Edited"));
        Property(typeof(global::SpinYaff.Types.Models.MessageHistory), "MessageID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Message)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.MessageHistory), "Message").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.MessageHistory), "IP").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(39));
        Property(typeof(global::SpinYaff.Types.Models.MessageHistory), "Edited").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.MessageHistory), "EditReason").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100));
        Property(typeof(global::SpinYaff.Types.Models.MessageHistory), "IsModeratorChanged").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(typeof(bool), @"0"));
        Property(typeof(global::SpinYaff.Types.Models.MessageHistory), "Flags").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(23));
        Property(typeof(global::SpinYaff.Types.Models.MessageReported), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"MessageID"),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.MessageReported), "Message").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.MessageReportedAudit), "LogID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.MessageReportedAudit), "MessageID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.MessageReported)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.MessageReportedAudit), "ReportedNumber").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(1));
        Property(typeof(global::SpinYaff.Types.Models.MessageReportedAudit), "ReportText").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.NntpForum), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"NntpForumID"),
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.NntpForum), "NntpServerID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.NntpServer)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.NntpForum), "GroupName").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100));
        Property(typeof(global::SpinYaff.Types.Models.NntpForum), "ForumID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Forum)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.NntpForum), "LastMessageNo").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.NntpForum), "LastUpdate").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.NntpForum), "Active").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(typeof(bool), @"1"));
        Property(typeof(global::SpinYaff.Types.Models.NntpServer), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"NntpServerID"),
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.NntpServer), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.NntpServer), "Name").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.NntpServer), "Address").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100));
        Property(typeof(global::SpinYaff.Types.Models.NntpServer), "UserName").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.NntpServer), "UserPass").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.NntpTopic), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"NntpTopicID"),
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.NntpTopic), "NntpForumID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.NntpForum)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.NntpTopic), "Thread").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(64));
        Property(typeof(global::SpinYaff.Types.Models.NntpTopic), "TopicID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Topic)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.PMessage), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"PMessageID"),
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.PMessage), "FromUserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.PMessage), "Created").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.PMessage), "Subject").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100));
        Property(typeof(global::SpinYaff.Types.Models.PMessage), "Body").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.PMessage), "Flags").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(23));
        Property(typeof(global::SpinYaff.Types.Models.PMessage), "ReplyTo").AddAttributes(
            new global::ServiceStack.DataAnnotations.DefaultAttribute(null));
        Property(typeof(global::SpinYaff.Types.Models.Poll), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"PollID"),
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Poll), "Question").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(256));
        Property(typeof(global::SpinYaff.Types.Models.Poll), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(1));
        Property(typeof(global::SpinYaff.Types.Models.Poll), "ObjectPath").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Poll), "Flags").AddAttributes(
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.Poll), "PollFlags").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.PollGroupCluster), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"PollGroupID"),
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.PollGroupCluster), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.PollGroupCluster), "Flags").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.PollGroupCluster), "IsBound").AddAttributes(
            new global::ServiceStack.DataAnnotations.ComputeAttribute());
        Property(typeof(global::SpinYaff.Types.Models.PollVote), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"PollVoteID"),
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.PollVote), "PollID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Poll)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.PollVote), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.PrivateMessage), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"PMessageID"),
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.PrivateMessage), "FromUserId").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.PrivateMessage), "ToUserId").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.PrivateMessage), "Created").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.PrivateMessage), "Body").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.PrivateMessage), "Flags").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(23));
        Property(typeof(global::SpinYaff.Types.Models.PrivateMessage), "PrivateMessageFlags").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.PrivateMessage), "DateTime").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        typeof(global::SpinYaff.Types.Models.ProfileCustom).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"ProfileDefinitionID", @"UserID"));
        Property(typeof(global::SpinYaff.Types.Models.ProfileCustom), "ProfileDefinitionID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.ProfileDefinition)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ProfileCustom), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ProfileCustom), "Value").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        typeof(global::SpinYaff.Types.Models.ProfileDefinition).AddAttributes(
            new global::ServiceStack.DataAnnotations.UniqueConstraintAttribute(@"ID"));
        Property(typeof(global::SpinYaff.Types.Models.ProfileDefinition), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"ProfileDefinitionID"),
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ProfileDefinition), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ProfileDefinition), "Name").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ProfileDefinition), "DataType").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ProfileDefinition), "DefaultValue").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ProfileDefinition), "Required").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ProfileDefinition), "Length").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ProfileDefinition), "ShowInUserInfo").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.ProfileDefinition), "ShowOnRegisterPage").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.ProfileDefinition), "Value").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        typeof(global::SpinYaff.Types.Models.Rank).AddAttributes(
            new global::ServiceStack.DataAnnotations.UniqueConstraintAttribute(@"BoardID", @"Name"));
        Property(typeof(global::SpinYaff.Types.Models.Rank), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"RankID"));
        Property(typeof(global::SpinYaff.Types.Models.Rank), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Rank), "Name").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.Rank), "Flags").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.Rank), "RankFlags").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Rank), "Style").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Rank), "SortOrder").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.Rank), "Description").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(128));
        Property(typeof(global::SpinYaff.Types.Models.Rank), "UsrSigChars").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.Rank), "UsrSigBBCodes").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Rank), "UsrAlbums").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.Rank), "UsrAlbumImages").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.Registry), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"RegistryID"));
        Property(typeof(global::SpinYaff.Types.Models.Registry), "Name").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100));
        Property(typeof(global::SpinYaff.Types.Models.Registry), "Value").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.Registry), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        typeof(global::SpinYaff.Types.Models.ReplaceWords).AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"Replace_Words"));
        Property(typeof(global::SpinYaff.Types.Models.ReplaceWords), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ReplaceWords), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(1));
        Property(typeof(global::SpinYaff.Types.Models.ReplaceWords), "BadWord").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.ReplaceWords), "GoodWord").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        typeof(global::SpinYaff.Types.Models.ReputationVote).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"ReputationFromUserID", @"ReputationToUserID"));
        Property(typeof(global::SpinYaff.Types.Models.ReputationVote), "ReputationFromUserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ReputationVote), "ReputationToUserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.ReputationVote), "VoteDate").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.SpamWords).AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"Spam_Words"));
        Property(typeof(global::SpinYaff.Types.Models.SpamWords), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.SpamWords), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.SpamWords), "SpamWord").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        typeof(global::SpinYaff.Types.Models.Tag).AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"Tag"));
        Property(typeof(global::SpinYaff.Types.Models.Tag), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"TagID"));
        Property(typeof(global::SpinYaff.Types.Models.Tag), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Tag), "TagName").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.Thanks), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"ThanksID"));
        Property(typeof(global::SpinYaff.Types.Models.Thanks), "ThanksFromUserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Thanks), "ThanksToUserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Thanks), "MessageID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Thanks), "ThanksDate").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Thanks), "Reaction").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(2));
        Property(typeof(global::SpinYaff.Types.Models.Topic), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"TopicID"));
        Property(typeof(global::SpinYaff.Types.Models.Topic), "Forum").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferenceAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Topic), "ForumID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Forum)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Topic), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Topic), "UserName").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Topic), "Posted").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Topic), "TopicName").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"Topic"),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100));
        Property(typeof(global::SpinYaff.Types.Models.Topic), "Views").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Topic), "Priority").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Topic), "TopicMovedID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Topic)));
        Property(typeof(global::SpinYaff.Types.Models.Topic), "LastPosted").AddAttributes(
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Topic), "LastUserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)));
        Property(typeof(global::SpinYaff.Types.Models.Topic), "LastUserName").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Topic), "NumPosts").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Topic), "TopicFlags").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());

        // the column PriorityEnd is added by the EF migration ScheduledTopics after the legacy upgrade (like the
        // auto-lock columns of the forums)
        Property(typeof(global::SpinYaff.Types.Models.Topic), "PriorityEnd").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Topic), "Flags").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.Topic), "TopicImage").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Topic), "Description").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Topic), "Status").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Topic), "Styles").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Topic), "UserDisplayName").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.Topic), "LastUserDisplayName").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        typeof(global::SpinYaff.Types.Models.TopicReadTracking).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"UserID", @"TopicID"));
        Property(typeof(global::SpinYaff.Types.Models.TopicReadTracking), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.TopicReadTracking), "TopicID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Topic)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.TopicReadTracking), "LastAccessDate").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.TopicTag).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"TagID", @"TopicID"));
        Property(typeof(global::SpinYaff.Types.Models.TopicTag), "TagID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Tag)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.TopicTag), "TopicID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Topic)),
            new global::ServiceStack.DataAnnotations.IndexAttribute(),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.User).AddAttributes(
            new global::ServiceStack.DataAnnotations.UniqueConstraintAttribute(@"BoardID", @"Name"));
        Property(typeof(global::SpinYaff.Types.Models.User), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"UserID"),
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.User), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.User), "ProviderUserKey").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.User), "Name").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.User), "DisplayName").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(@""));
        Property(typeof(global::SpinYaff.Types.Models.User), "Email").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.User), "Joined").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.User), "LastVisit").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.User), "IP").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(39));
        Property(typeof(global::SpinYaff.Types.Models.User), "NumPosts").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.User), "TimeZoneInfo").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.User), "Avatar").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.User), "Signature").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.User), "AvatarImageType").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.User), "RankID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Rank)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.User), "LanguageFile").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.User), "ThemeFile").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.User), "AutoWatchTopics").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(typeof(bool), @"1"));
        Property(typeof(global::SpinYaff.Types.Models.User), "DailyDigest").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(typeof(bool), @"0"));
        Property(typeof(global::SpinYaff.Types.Models.User), "Activity").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(typeof(bool), @"1"));
        Property(typeof(global::SpinYaff.Types.Models.User), "NotificationType").AddAttributes(
            new global::ServiceStack.DataAnnotations.DefaultAttribute(10));
        Property(typeof(global::SpinYaff.Types.Models.User), "NotificationSetting").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.User), "Flags").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.User), "UserFlags").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.User), "BlockFlags").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.User), "Block").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.User), "Points").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(1));
        Property(typeof(global::SpinYaff.Types.Models.User), "Culture").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(10));
        Property(typeof(global::SpinYaff.Types.Models.User), "UserStyle").AddAttributes(
            new global::ServiceStack.DataAnnotations.IndexAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(510));
        Property(typeof(global::SpinYaff.Types.Models.User), "SuspendedReason").AddAttributes(
            new global::ServiceStack.DataAnnotations.CustomFieldAttribute(@"{NMAX_TEXT}"));
        Property(typeof(global::SpinYaff.Types.Models.User), "SuspendedBy").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.User), "PageSize").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(5));
        Property(typeof(global::SpinYaff.Types.Models.User), "DarkMode").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Models.User), "Selected").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        typeof(global::SpinYaff.Types.Models.UserAchievement).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"AchievementID", @"UserID"));
        Property(typeof(global::SpinYaff.Types.Models.UserAchievement), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserAchievement), "AchievementID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Achievement)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserAchievement), "DateAwarded").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserAchievement), "Seen").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(typeof(bool), @"0"));
        Property(typeof(global::SpinYaff.Types.Models.UserAchievement), "Featured").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(typeof(bool), @"0"));
        Property(typeof(global::SpinYaff.Types.Models.UserAlbum), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"AlbumID"),
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserAlbum), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserAlbum), "Title").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.UserAlbum), "Updated").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserAlbumImage), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"ImageID"),
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserAlbumImage), "UserAlbum").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferenceAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserAlbumImage), "AlbumID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.UserAlbum)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserAlbumImage), "Caption").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.UserAlbumImage), "FileName").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.UserAlbumImage), "Bytes").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserAlbumImage), "ContentType").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(50));
        Property(typeof(global::SpinYaff.Types.Models.UserAlbumImage), "Uploaded").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserAlbumImage), "Downloads").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.UserForum).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"UserID", @"ForumID"));
        Property(typeof(global::SpinYaff.Types.Models.UserForum), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserForum), "ForumID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Forum)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserForum), "AccessMaskID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.AccessMask)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserForum), "Invited").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserForum), "Accepted").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.UserGroup).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"UserID", @"GroupID"));
        Property(typeof(global::SpinYaff.Types.Models.UserGroup), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserGroup), "GroupID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Group)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.UserMedal).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"MedalID", @"UserID"));
        Property(typeof(global::SpinYaff.Types.Models.UserMedal), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserMedal), "MedalID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Medal)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserMedal), "Message").AddAttributes(
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(100));
        Property(typeof(global::SpinYaff.Types.Models.UserMedal), "Hide").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(typeof(bool), @"0"));
        Property(typeof(global::SpinYaff.Types.Models.UserMedal), "SortOrder").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(255));
        Property(typeof(global::SpinYaff.Types.Models.UserMedal), "DateAwarded").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.UserNotificationPreference).AddAttributes(
            new global::ServiceStack.DataAnnotations.CompositePrimaryKeyAttribute(@"UserID", @"TypeKey"));
        Property(typeof(global::SpinYaff.Types.Models.UserNotificationPreference), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserNotificationPreference), "TypeKey").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.StringLengthAttribute(128));
        Property(typeof(global::SpinYaff.Types.Models.UserNotificationPreference), "Channels").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserPMessage), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"UserPMessageID"),
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserPMessage), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.IndexAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserPMessage), "PMessageID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.PMessage)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.UserPMessage), "Flags").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        Property(typeof(global::SpinYaff.Types.Models.UserPMessage), "IsReply").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute(),
            new global::ServiceStack.DataAnnotations.DefaultAttribute(0));
        typeof(global::SpinYaff.Types.Models.VAccess).AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"vaccess"));
        Property(typeof(global::SpinYaff.Types.Models.VAccess), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.VAccessFull).AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"vaccessfull"));
        Property(typeof(global::SpinYaff.Types.Models.VAccessFull), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.VaccessGroup).AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"vaccess_group"));
        Property(typeof(global::SpinYaff.Types.Models.VaccessGroup), "BoardID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Board)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.VaccessGroup), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.VaccessGroup), "ForumID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.VaccessGroup), "AccessMaskID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.VaccessGroup), "GroupID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.VaccessNull).AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"vaccess_null"));
        Property(typeof(global::SpinYaff.Types.Models.VaccessNull), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.VaccessNull), "ForumID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.VaccessNull), "AccessMaskID").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        typeof(global::SpinYaff.Types.Models.VaccessUser).AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"vaccess_user"));
        Property(typeof(global::SpinYaff.Types.Models.VaccessUser), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        typeof(global::SpinYaff.Types.Models.WatchForum).AddAttributes(
            new global::ServiceStack.DataAnnotations.UniqueConstraintAttribute(@"ForumID", @"UserID"));
        Property(typeof(global::SpinYaff.Types.Models.WatchForum), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"WatchForumID"),
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute());
        Property(typeof(global::SpinYaff.Types.Models.WatchForum), "ForumID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Forum)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.WatchForum), "Forum").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferenceAttribute());
        Property(typeof(global::SpinYaff.Types.Models.WatchForum), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.WatchForum), "Created").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.WatchForum), "Selected").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        typeof(global::SpinYaff.Types.Models.WatchTopic).AddAttributes(
            new global::ServiceStack.DataAnnotations.UniqueConstraintAttribute(@"TopicID", @"UserID"));
        Property(typeof(global::SpinYaff.Types.Models.WatchTopic), "ID").AddAttributes(
            new global::ServiceStack.DataAnnotations.AutoIncrementAttribute(),
            new global::ServiceStack.DataAnnotations.AliasAttribute(@"WatchTopicID"));
        Property(typeof(global::SpinYaff.Types.Models.WatchTopic), "TopicID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.Topic)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.WatchTopic), "Topic").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferenceAttribute());
        Property(typeof(global::SpinYaff.Types.Models.WatchTopic), "UserID").AddAttributes(
            new global::ServiceStack.DataAnnotations.ReferencesAttribute(typeof(global::SpinYaff.Types.Models.User)),
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.WatchTopic), "Created").AddAttributes(
            new global::ServiceStack.DataAnnotations.RequiredAttribute());
        Property(typeof(global::SpinYaff.Types.Models.WatchTopic), "Selected").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Objects.GroupMember), "IsMember").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Objects.GroupMember), "Selected").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Objects.Model.ActiveUser), "ActiveFlags").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Objects.Model.ForumRead), "ForumFlags").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Objects.Model.PagedTopic), "Selected").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
        Property(typeof(global::SpinYaff.Types.Objects.SimpleModerator), "SelectedForumId").AddAttributes(
            new global::ServiceStack.DataAnnotations.IgnoreAttribute());
    }

    /// <summary>
    /// The property of a model, declared by it.
    /// </summary>
    /// <param name="type">The model.</param>
    /// <param name="name">The property name.</param>
    /// <returns>The property.</returns>
    private static PropertyInfo Property(Type type, string name)
    {
        return type.GetProperty(
                   name,
                   BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
               ?? throw new MissingMemberException(type.FullName, name);
    }
}
