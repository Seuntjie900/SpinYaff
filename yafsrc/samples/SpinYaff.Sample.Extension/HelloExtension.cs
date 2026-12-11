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

namespace Sample.HelloExtension;

using Sample.HelloExtension.Data;

using SpinYaff.Core.Extensibility;
using SpinYaff.Data.EF;
using SpinYaff.Types.Interfaces;

/// <summary>
/// A small extension of the forum: three pages (for everyone, for members, for admins), an entry of the main menu,
/// its own texts and settings, and a notification type (a member waves at the admins). Registered in <c>Program.cs</c>:
/// <code>
/// builder.Services.AddYafCore(builder.Configuration, "/").AddForumExtension&lt;HelloExtension&gt;();
/// </code>
/// </summary>
public sealed class HelloExtension : IForumExtension
{
    /// <summary>
    /// The prefix of the embedded language files.
    /// </summary>
    public const string LanguagePrefix = "Sample.HelloExtension.Languages";

    /// <inheritdoc />
    public string Name => ExtensionName;

    /// <summary>
    /// The name of the extension (also the prefix of its tables).
    /// </summary>
    public const string ExtensionName = "Hello";

    /// <inheritdoc />
    public Version Version => new(1, 0);

    /// <inheritdoc />
    public void ConfigureForum(IForumExtensionBuilder forum)
    {
        forum.AddPages(typeof(HelloExtension).Assembly)
            .AddNavigation<HelloNavigation>()
            .AddLanguageResources(typeof(HelloExtension).Assembly, LanguagePrefix)
            .AddSettings<HelloSettings>()
            .AddNotificationTypes(HelloNotifications.Waved)
            .AddDbContext<HelloDbContext>();
    }

    /// <inheritdoc />
    public Task InstallAsync(IForumExtensionContext context)
    {
        // the first start for a board: store the default settings, an admin can change them
        context.Get<IExtensionSettingsService>().Save(new HelloSettings(), context.BoardId);

        return Task.CompletedTask;
    }
}
