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

namespace SpinYaff.Tests.EfParity.TestInfrastructure;

using System.Collections.Generic;
using System.IO;

using Autofac;
using Autofac.Extensions.DependencyInjection;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using SpinYaff.Configuration;
using SpinYaff.Core.Context;
using SpinYaff.Core.Extensions;
using SpinYaff.Core.Identity;
using SpinYaff.Core.Services;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Models.Identity;

/// <summary>
/// The forum on a PostgreSQL database, in process (like the host-integration tests): installed through the installer
/// of the forum, so the schema is the one a new forum gets.
/// </summary>
public sealed class ForumApplication : IAsyncDisposable
{
    /// <summary>
    /// The name of the administrator.
    /// </summary>
    public const string AdminName = "ParityAdmin";

    /// <summary>
    /// The password of the users.
    /// </summary>
    public const string Password = "Parity-Password-1234";

    /// <summary>
    /// The object qualifier of the forum tables.
    /// </summary>
    public const string Qualifier = "yaf_";

    private readonly string contentRoot;

    private ForumApplication(WebApplication app, string contentRoot, string connectionString)
    {
        this.App = app;
        this.contentRoot = contentRoot;
        this.ConnectionString = connectionString;
    }

    /// <summary>
    /// Gets the application.
    /// </summary>
    public WebApplication App { get; }

    /// <summary>
    /// Gets the connection string of the database.
    /// </summary>
    public string ConnectionString { get; }

    /// <summary>
    /// Starts the forum on the database and installs it.
    /// </summary>
    /// <param name="connectionString">The connection string of an empty database.</param>
    /// <param name="configure">Registrations of the test, after the ones of the forum.</param>
    /// <returns>The application.</returns>
    public async static Task<ForumApplication> InstallAsync(string connectionString, Action<ContainerBuilder> configure = null)
    {
        var forum = await StartAsync(connectionString, configure);

        using var client = forum.App.GetTestServer().CreateClient();

        // the banned user agents check refuses a request without a user agent once the (process wide) cache holds the
        // list of an installed forum
        client.DefaultRequestHeaders.UserAgent.ParseAdd("YAF-Parity-Tests/1.0");

        using var response = await client.PostAsync("/parity/Install", null);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();

            throw new InvalidOperationException($"The install failed: {response.StatusCode} {body[..Math.Min(body.Length, 4000)]}");
        }

        return forum;
    }

    /// <summary>
    /// Starts the forum on the database, without installing it.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <param name="configure">Registrations of the test, after the ones of the forum.</param>
    /// <returns>The application.</returns>
    public async static Task<ForumApplication> StartAsync(string connectionString, Action<ContainerBuilder> configure = null)
    {
        var contentRoot = Directory.CreateTempSubdirectory("yaf-parity-").FullName;

        var builder = WebApplication.CreateBuilder(
            new WebApplicationOptions
            {
                ApplicationName = "SpinYaff",
                ContentRootPath = contentRoot,
                WebRootPath = FindWebRoot(),
                EnvironmentName = Environments.Development
            });

        builder.WebHost.UseTestServer();

        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string>
            {
                ["ConnectionStrings:DefaultConnection"] = connectionString,
                ["BoardConfiguration:BoardID"] = "1",
                ["BoardConfiguration:CategoryID"] = "0",
                ["BoardConfiguration:ConnectionProviderName"] = DatabaseServer.Current.ProviderName,
                ["BoardConfiguration:DatabaseObjectQualifier"] = Qualifier,
                ["BoardConfiguration:DatabaseOwner"] = "dbo",
                ["BoardConfiguration:SqlCommandTimeout"] = "99999",
                ["BoardConfiguration:URLRewritingMode"] = "Unicode",
                ["BoardConfiguration:UseHttpsRedirection"] = "false"
            });

        builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
        builder.Host.ConfigureYafLogging();
        builder.Host.ConfigureContainer<ContainerBuilder>(
            containerBuilder =>
            {
                containerBuilder.RegisterYafModules();

                // all data providers of the test project register their factory, the last one wins
                containerBuilder.RegisterInstance(DatabaseServer.Current.Factory).As<System.Data.Common.DbProviderFactory>().ExternallyOwned();
                configure?.Invoke(containerBuilder);
            });

        builder.Services.AddRazorPages();
        builder.Services.AddYafCore(builder.Configuration, "/");

        var app = builder.Build();

        app.UseDeveloperExceptionPage();

        app.RegisterAutofac();
        app.UseYafCore(BoardContext.Current.ServiceLocator);

        app.MapPost(
            "/parity/Install",
            async (HttpContext httpContext) =>
            {
                BoardContext.Current.BoardSettings = new BoardSettings();

                var users = httpContext.RequestServices.GetRequiredService<UserManager<AspNetUsers>>();
                var roles = httpContext.RequestServices.GetRequiredService<RoleManager<AspNetRoles>>();

                var installService = BoardContext.Current.Get<InstallService>();

                installService.InitializeDatabase();

                ThrowIfFailed(
                    await users.CreateAsync(
                        new AspNetUsers
                        {
                            UserName = AdminName,
                            Email = "parityadmin@example.com",
                            EmailConfirmed = true,
                            IsApproved = true
                        },
                        Password));
                ThrowIfFailed(await roles.CreateAsync(new AspNetRoles("Administrators")));
                ThrowIfFailed(await roles.CreateAsync(new AspNetRoles("Registered Users")));
                ThrowIfFailed(await users.AddToRoleAsync(await users.FindByNameAsync(AdminName), "Administrators"));

                var admin = await BoardContext.Current.Get<AspNetUsersManager>().FindByNameAsync(AdminName);

                await installService.InitializeForumAsync(
                    Guid.NewGuid(),
                    "Parity Forum",
                    "The forum of the EF parity tests",
                    "en-US",
                    "forum@example.com",
                    "YAFLogo.svg",
                    "https://localhost",
                    admin.UserName,
                    admin.Email,
                    admin.Id);

                return Results.Ok();
            });

        await app.StartAsync();

        return new ForumApplication(app, contentRoot, connectionString);
    }

    /// <summary>
    /// Runs an action in a scope of the forum (with the board context of a request).
    /// </summary>
    /// <param name="action">The action.</param>
    /// <returns>The task.</returns>
    public Task RunAsync(Func<IServiceLocator, Task> action)
    {
        return action(BoardContext.Current.ServiceLocator);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await this.App.StopAsync();

        try
        {
            Directory.Delete(this.contentRoot, true);
        }
        catch (IOException)
        {
            // still in use
        }
    }

    private static void ThrowIfFailed(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));
        }
    }

    private static string FindWebRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory != null)
        {
            var webRoot = Path.Combine(directory.FullName, "SpinYaff", "wwwroot");

            if (Directory.Exists(webRoot))
            {
                return webRoot;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("The wwwroot folder of the SpinYaff web project was not found.");
    }
}
