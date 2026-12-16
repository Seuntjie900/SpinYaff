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

namespace SpinYaff.Core.Extensibility;

using System;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using SpinYaff.Types.Interfaces.Services;

/// <summary>
/// Replaces the mail provider of the forum. By default the mails are sent to the mail server of the
/// <c>MailConfiguration</c> section (SMTP); a provider of its own sends them another way, e.g. with the HTTP API of a
/// mail service. The mail queue, its retries, the limit per hour and the Host &gt; Mail Queue page stay the same.
/// </summary>
public static class MailSenderServiceCollectionExtensions
{
    /// <summary>
    /// Sends the mails of the forum with <typeparamref name="T"/> instead of SMTP. It is a single instance: it is
    /// created once with the services it needs (e.g. an <c>HttpClient</c> or <c>IOptions</c> of its own).
    /// </summary>
    /// <example>
    /// <code>
    /// builder.Services.AddYafCore(builder.Configuration, "/")
    ///        .AddForumMailSender&lt;MyApiMailSender&gt;();
    /// </code>
    /// </example>
    /// <typeparam name="T">The mail provider.</typeparam>
    /// <param name="services">The services.</param>
    /// <returns>The services.</returns>
    public static IServiceCollection AddForumMailSender<T>(this IServiceCollection services)
        where T : class, IMailSender
    {
        ArgumentNullException.ThrowIfNull(services);

        services.RemoveAll<IMailSender>();
        services.AddSingleton<IMailSender, T>();

        return services;
    }

    /// <summary>
    /// Sends the mails of the forum with the provider the factory creates (once) instead of SMTP.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="factory">Creates the mail provider.</param>
    /// <returns>The services.</returns>
    public static IServiceCollection AddForumMailSender(
        this IServiceCollection services,
        Func<IServiceProvider, IMailSender> factory)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(factory);

        services.RemoveAll<IMailSender>();
        services.AddSingleton(factory);

        return services;
    }
}
