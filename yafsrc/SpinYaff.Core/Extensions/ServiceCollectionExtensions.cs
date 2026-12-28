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

using System;
using System.IO.Compression;
using System.Threading.RateLimiting;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using OEmbed.Core.Extensions;

using UAParser.Extensions;

using WebEssentials.AspNetCore.Pwa;

using SpinYaff.Core.Extensibility;
using SpinYaff.Core.Hubs;
using SpinYaff.Core.Security.Authorization;
using SpinYaff.Core.Telemetry;
using SpinYaff.Types.Objects;

namespace SpinYaff.Core.Extensions;

/// <summary>
///     The Service Collection extensions.
/// </summary>
public static class ServiceCollectionExtensionsExtensions
{
    /// <param name="services">The services.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds SpinYaff core service extensions.
        /// </summary>
        /// <returns>IServiceCollection.</returns>
        public IServiceCollection AddYafExtensions()
        {
            services.AddMemoryCache();

            services.AddUserAgentParser();
            services.AddOEmbed();

            services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromHours(4);
                options.Cookie.Name = ".YAFNET.Session";
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.HttpOnly = true;
            });

            services.AddHttpContextAccessor();

            // pooled handlers for the web services (spam checks, ip info, latest version)
            services.AddHttpClient();

            services.AddOutputCache();

            // the short routes of the pages, also of the custom pages (from the page registry in the container)
            services.AddSingleton<IConfigureOptions<RazorPagesOptions>, ShortRouteConventionSetup>();

            return services;
        }

        /// <summary>
        /// Adds SpinYaff core service Identity Options.
        /// </summary>
        /// <returns>IServiceCollection.</returns>
        public IServiceCollection AddYafIdentityOptions()
        {
            services.Configure<IdentityOptions>(
                options =>
                {
                    // Password settings.
                    options.Password.RequireDigit = BoardContext.Current.BoardSettings.PasswordRequireDigit;
                    options.Password.RequireLowercase = BoardContext.Current.BoardSettings.PasswordRequireLowercase;
                    options.Password.RequireNonAlphanumeric =
                        BoardContext.Current.BoardSettings.PasswordRequireNonLetterOrDigit;
                    options.Password.RequireUppercase = BoardContext.Current.BoardSettings.PasswordRequireUppercase;
                    options.Password.RequiredLength = BoardContext.Current.BoardSettings.MinRequiredPasswordLength;

                    // Lockout settings.
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.AllowedForNewUsers = true;

                    // User settings.
                    options.User.AllowedUserNameCharacters =
                        BoardContext.Current.BoardSettings.AllowedUserNameCharacters;
                    options.User.RequireUniqueEmail = true;
                });

            // the same as AddDefaultIdentity but without its default UI: its pages (/Identity/Account/Register...) know
            // neither the settings nor the checks of the forum, a guest could register with registrations turned off
            services.AddAuthentication(
                options =>
                {
                    options.DefaultScheme = IdentityConstants.ApplicationScheme;
                    options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
                }).AddIdentityCookies();

            services.AddIdentityCore<AspNetUsers>(
                    options =>
                    {
                        options.Stores.MaxLengthForKeys = 128;
                        options.SignIn.RequireConfirmedAccount = true;
                    })
                .AddSignInManager()
                .AddUserManager<AspNetUserManager<AspNetUsers>>().AddRoles<AspNetRoles>().AddDefaultTokenProviders();

            services.AddYafLoginPaths(IdentityConstants.ApplicationScheme);

            // the login cookie of a database that is gone (e.g. a new install on the same host) is not valid:
            // the check of the user failed with "no such table" and every page (also the install) showed an error
            services.ConfigureApplicationCookie(
                options =>
                {
                    options.Events.OnValidatePrincipal = async context =>
                    {
                        try
                        {
                            await SecurityStampValidator.ValidatePrincipalAsync(context);
                        }
                        catch (DbException)
                        {
                            context.RejectPrincipal();
                            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                        }
                    };
                });

            return services;
        }

        /// <summary>
        /// Adds the identity services for the SpinYaff identity models (managers, validators, password hasher),
        /// without identity options, token providers and authentication schemes. Services that are registered
        /// already are kept.
        /// </summary>
        /// <returns>IServiceCollection.</returns>
        public IServiceCollection AddYafIdentityCore()
        {
            // with the role claims, before the default without them is added
            services.TryAddScoped<IUserClaimsPrincipalFactory<AspNetUsers>,
                UserClaimsPrincipalFactory<AspNetUsers, AspNetRoles>>();

            services.AddIdentityCore<AspNetUsers>();

            services.TryAddScoped<IRoleValidator<AspNetRoles>, RoleValidator<AspNetRoles>>();
            services.TryAddScoped<RoleManager<AspNetRoles>>();
            services.TryAddScoped<SignInManager<AspNetUsers>>();

            return services;
        }

        /// <summary>
        ///  Adds SpinYaff core services to the specified services collection.
        /// </summary>
        /// <param name="configuration"></param>
        /// <param name="routesToPreCache">A comma separated list of routes to pre-cache when service worker installs in the browser.</param>
        /// <returns>IServiceCollection.</returns>
        public IServiceCollection AddYafCore(IConfiguration configuration, string routesToPreCache)
        {
            return services.AddYafCore(configuration, routesToPreCache, useHostIdentity: false);
        }

        /// <summary>
        ///  Adds SpinYaff core services to the specified services collection.
        /// </summary>
        /// <param name="configuration"></param>
        /// <param name="routesToPreCache">A comma separated list of routes to pre-cache when service worker installs in the browser.</param>
        /// <param name="useHostIdentity">
        /// True if the host application sets up ASP.NET Core Identity itself (usually together with
        /// <see cref="BoardConfiguration.HostManagesAccounts"/>): the forum then does not add the default identity,
        /// the identity options from the board settings and its authentication cookie, only the identity services
        /// it needs (<see cref="AddYafIdentityCore"/>). The identity options keep their defaults unless the host
        /// application sets them. The host application must add the
        /// <see cref="IdentityConstants.ApplicationScheme"/> cookie, for example with <c>AddIdentity</c>, because
        /// the forum refreshes and ends sign-ins with it. The IUserStore&lt;AspNetUsers&gt; and
        /// IRoleStore&lt;AspNetRoles&gt; of the host application replace the forum stores.
        /// </param>
        /// <returns>IServiceCollection.</returns>
        public IServiceCollection AddYafCore(IConfiguration configuration, string routesToPreCache, bool useHostIdentity)
        {
            var boardConfig = configuration.GetSection("BoardConfiguration").Get<BoardConfiguration>();

            services.AddControllers();

            // the dates of the date fields of the browser are gregorian (the persian culture read them as persian dates)
            services.Configure<MvcOptions>(options => options.ModelBinderProviders.Insert(0, new HtmlDateTimeModelBinderProvider()));

            // the hub methods of a long polling connection get the http context of the connection
            services.AddSignalR(options => options.AddFilter<HubHttpContextFilter>());

            // compress text responses (html, css, js, json, svg), the forum css and js files are several hundred KB
            services.AddResponseCompression(options =>
            {
                options.EnableForHttps = true;
                options.Providers.Add<BrotliCompressionProvider>();
                options.Providers.Add<GzipCompressionProvider>();
                options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["image/svg+xml"]);
            });

            // optimal is brotli quality 4 and gzip level 6, a lot smaller than fastest and still fast enough for dynamic pages
            services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal);
            services.Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal);

            services.AddYafExtensions();

            var pwaOptions = new PwaOptions
            {
                CacheId = "YAF.NET",
                BaseRoute =  "/",
                Strategy = ServiceWorkerStrategy.CustomStrategy,
                RoutesToPreCache = routesToPreCache,
                RegisterServiceWorker = true,
                RegisterWebmanifest = true,
                CustomServiceWorkerStrategyFileName = "/js/serviceWorker.min.js"
            };

            services.AddProgressiveWebApp(pwaOptions);

            // inside of a host application that manages the accounts the forum is no app of its own: it does not
            // register its service worker (its scope would be the whole site) and its web manifest. The service
            // worker stays available for the push notifications. Read from the options, the host application can
            // set HostManagesAccounts in code.
            services.AddSingleton(
                sp =>
                {
                    var hostManagesAccounts = sp.GetRequiredService<IOptions<BoardConfiguration>>().Value
                        .HostManagesAccounts;

                    pwaOptions.RegisterServiceWorker = !hostManagesAccounts;
                    pwaOptions.RegisterWebmanifest = !hostManagesAccounts;

                    return pwaOptions;
                });

            // the host application sets up the identity options and the authentication cookie
            if (useHostIdentity)
            {
                services.AddYafIdentityCore();
            }
            else
            {
                services.AddYafIdentityOptions();

                services.AddYafAuthentication();
            }

            // the policies and the requirements of the forum, the claims of the forum (the groups as roles)
            services.AddForumAuthorization();

            services.AddYafInstallLanguages();

            // the application maps the address of the health checks (e.g. /health)
            services.AddHealthChecks().AddCheck<DatabaseHealthCheck>(DatabaseHealthCheck.Name, timeout: TimeSpan.FromSeconds(10));

            // Mail Configuration
            services.Configure<MailConfiguration>(configuration.GetSection("MailConfiguration"));

            // Board Configuration
            services.Configure<BoardConfiguration>(configuration.GetSection("BoardConfiguration"));

            // VAPID Configuration
            services.Configure<VapidConfiguration>(configuration.GetSection("VapidConfiguration"));

            services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>().AddScoped(x => x
                .GetRequiredService<IUrlHelperFactory>()
                .GetUrlHelper(x.GetRequiredService<IHttpContextAccessor>().HttpContext.GetActionContext()));

            services.AddSingleton<IUserIdProvider, NameUserIdProvider>();

            if (boardConfig.UseRateLimiter)
            {
                services.AddRateLimiter(rateOptions =>
                {
                    rateOptions.AddPolicy("fixed", context =>
                    {
                        var isAuthenticated = context.User.Identity?.IsAuthenticated;

                        if (BoardContext.Current.IsAdmin || (isAuthenticated.HasValue && isAuthenticated.Value &&
                                                             BoardContext.Current.PageUser.NumPosts >=
                                                             context.RequestServices.GetService<BoardSettings>()
                                                                 .IgnoreSpamWordCheckPostCount))
                        {
                            return RateLimitPartition.GetNoLimiter(IPAddress.None);
                        }

                        return RateLimitPartition.GetFixedWindowLimiter(
                            partitionKey: context.Connection.RemoteIpAddress,
                            factory: _ => new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = boardConfig.RateLimiterPermitLimit,
                                Window = TimeSpan.FromSeconds(60),
                                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                                QueueLimit = 2
                            });
                    });

                    rateOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                    // tells the browser (and scripts) when to try again; the response has no body, so the
                    // status code page of the forum (Error page) is shown
                    rateOptions.OnRejected = (context, _) =>
                    {
                        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                        {
                            context.HttpContext.Response.Headers.RetryAfter =
                                ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                        }

                        return System.Threading.Tasks.ValueTask.CompletedTask;
                    };
                });
            }

            // the traces of the services, the database, ASP.NET Core and the HttpClient (OpenTelemetry:Endpoint)
            services.AddYafTelemetry(configuration);

            services.AddOptions();

            // the plugins folder: the extensions of the class libraries in the folder (upstream YAF.NET ff0d0bc077)
            ForumPlugins.Load(ForumPlugins.GetFolder(configuration[HostDefaults.ContentRootKey], boardConfig?.PluginsFolder));

            foreach (var extension in ForumPlugins.CreateExtensions())
            {
                services.AddForumExtension(extension);
            }

            return services;
        }

        /// <summary>
        /// Adds the yaf Authentication.
        /// </summary>
        /// <returns>IServiceCollection.</returns>
        public IServiceCollection AddYafAuthentication()
        {
            var authenticationBuilder = services.AddAuthentication();

            authenticationBuilder.AddCookie(
                options =>
                {
                    options.Cookie.Expiration = TimeSpan.FromDays(7);
                    options.ExpireTimeSpan = TimeSpan.FromDays(7);
                    options.SlidingExpiration = true;
                });

            services.AddYafLoginPaths(CookieAuthenticationDefaults.AuthenticationScheme);

            return services;
        }

        /// <summary>
        /// Sets the login, logout and access denied pages of a login cookie: the pages of the forum, below its area
        /// if it has one (<see cref="BoardConfiguration.Area"/>).
        /// </summary>
        /// <param name="scheme">The authentication scheme of the cookie.</param>
        private void AddYafLoginPaths(string scheme)
        {
            services.AddOptions<CookieAuthenticationOptions>(scheme).Configure<IOptions<BoardConfiguration>>(
                (options, boardConfiguration) =>
                {
                    var area = boardConfiguration.Value.Area;
                    var root = area.IsSet() ? $"/{area}" : string.Empty;

                    options.LoginPath = $"{root}/Account/Login";
                    options.LogoutPath = $"{root}/Account/Logout";
                    options.AccessDeniedPath = $"{root}/Info";
                });
        }

        /// <summary>
        /// Adds the yaf install languages.
        /// </summary>
        /// <returns>IServiceCollection.</returns>
        public IServiceCollection AddYafInstallLanguages()
        {
            services.Configure<RequestLocalizationOptions>(
                options => RequestLocalizationHelper.SetForumCultures(options));

            return services;
        }
    }
}