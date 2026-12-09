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

namespace SpinYaff.Core.Security.Authorization;

using System;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>
/// Registers the authorization of the forum.
/// </summary>
public static class ForumAuthorizationServiceCollectionExtensions
{
    /// <summary>
    /// Registers the authorization of the forum: the policies of <see cref="ForumPolicies"/>, the handler of the
    /// requirements of the forum and the claims of the forum (unless the host has its own claims transformation).
    /// <see cref="ServiceCollectionExtensionsExtensions.AddYafCore(IServiceCollection, Microsoft.Extensions.Configuration.IConfiguration, string)"/>
    /// calls it; a host or an extension calls it again to add its policies.
    /// </summary>
    /// <example>
    /// <code>
    /// services.AddForumAuthorization(o => o.AddPolicy(
    ///     "Content.ViewDeclined",
    ///     p => p.AddRequirements(new OwnerOrRoleRequirement("Moderators", "Editors"))));
    /// </code>
    /// </example>
    /// <param name="services">The services.</param>
    /// <param name="configure">Adds policies, may be null.</param>
    /// <returns>The services.</returns>
    public static IServiceCollection AddForumAuthorization(
        this IServiceCollection services,
        Action<AuthorizationOptions> configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddAuthorization(
            options =>
            {
                options.AddPolicy(ForumPolicies.Registered, p => p.AddRequirements(new ForumRegisteredRequirement()));
                options.AddPolicy(ForumPolicies.Admin, p => p.AddRequirements(new ForumAdminRequirement()));
                options.AddPolicy(ForumPolicies.HostAdmin, p => p.AddRequirements(new HostAdminRequirement()));
                options.AddPolicy(ForumPolicies.Moderator, p => p.AddRequirements(new ForumModeratorRequirement()));
            });

        if (configure is not null)
        {
            services.Configure(configure);
        }

        services.TryAddEnumerable(ServiceDescriptor.Scoped<IAuthorizationHandler, ForumAuthorizationHandler>());

        // the default transformation (of AddAuthentication) is replaced, the transformation of a host stays
        var transformation = services.LastOrDefault(d => d.ServiceType == typeof(IClaimsTransformation));

        if (transformation is null || transformation.ImplementationType == typeof(NoopClaimsTransformation))
        {
            services.RemoveAll<IClaimsTransformation>();
            services.AddScoped<IClaimsTransformation, ForumClaimsTransformation>();
        }

        return services;
    }
}
