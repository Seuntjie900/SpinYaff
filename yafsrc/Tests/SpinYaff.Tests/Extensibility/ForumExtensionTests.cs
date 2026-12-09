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

namespace SpinYaff.Tests.Extensibility;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using SpinYaff.Core.Extensibility;
using SpinYaff.Core.Extensions;
using SpinYaff.Core.Model;
using SpinYaff.Core.Services.Actors;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Services;
using SpinYaff.Types.Models;

/// <summary>
/// The extensions of the forum: the registration, the settings and the install and upgrade per board.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ForumExtensionTests
{
    [SetUp]
    public void SetUp()
    {
        ForumExtensionRegistry.Default.Clear();
        SampleExtension.Calls.Clear();
        SampleExtension.Fail = false;
    }

    [TearDown]
    public void TearDown()
    {
        ForumExtensionRegistry.Default.Clear();
    }

    [Test]
    [Description("An extension adds its services, its assembly, its texts, its policies and its settings")]
    public void Registration_Test()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string> { ["Sample:Greeting"] = "Hello" }).Build());

        services.AddForumExtension<SampleExtension>();
        services.AddForumExtension<SampleExtension>();

        var registry = ForumExtensionRegistry.Default;

        registry.Extensions.Should().ContainSingle().Which.Should().BeOfType<SampleExtension>();
        registry.Assemblies.Should().ContainSingle().Which.Should().BeSameAs(typeof(SampleExtension).Assembly);
        registry.GetSettingsOwner(typeof(SampleSettings)).Should().BeSameAs(registry.Extensions[0]);

        using var provider = services.BuildServiceProvider();

        provider.GetServices<IForumExtension>().Should().ContainSingle("the extension is added once");
        provider.GetRequiredService<SampleGreeting>().Text.Should().Be("Hello", "the extension gets the configuration");
        provider.GetServices<ILanguageResourceSource>().Should().ContainSingle().Which.Name.Should().Be("Sample");
        provider.GetRequiredService<IOptions<AuthorizationOptions>>().Value.GetPolicy("Sample.Review").Should().NotBeNull();

        var act = () => services.AddForumExtension(new OtherSampleExtension());

        act.Should().Throw<InvalidOperationException>("another extension has the same name");
    }

    [Test]
    [Description("The settings of an extension are stored in the registry, a value of the board overrides the value of all boards")]
    public void Settings_Test()
    {
        new ServiceCollection().AddForumExtension<SampleExtension>();

        using var board = new TestBoardContext(
            b => b.RegisterType<ExtensionSettingsService>().As<IExtensionSettingsService>().InstancePerLifetimeScope(),
            useDatabase: true);

        var service = board.Resolve<IExtensionSettingsService>();

        var settings = service.Get<SampleSettings>();
        settings.Title.Should().Be("Default", "nothing is stored");
        settings.Limit.Should().Be(10);

        board.Current.GetRepository<Registry>().Save("sample.limit", "25");
        board.Current.GetRepository<Registry>().Save("sample.title", "Global");
        board.Current.GetRepository<Registry>().Save("sample.mode", "not a mode");

        settings = service.Get<SampleSettings>();
        settings.Limit.Should().Be(25, "the value of all boards");
        settings.Mode.Should().Be(SampleMode.Open, "a value that can't be converted keeps the default");

        service.Save(new SampleSettings { Title = "Board", Limit = 5, Enabled = true, Mode = SampleMode.Closed, Rate = 1.5m });

        settings = service.Get<SampleSettings>();
        settings.Title.Should().Be("Board", "the value of the board overrides the value of all boards");
        settings.Limit.Should().Be(5);
        settings.Enabled.Should().BeTrue();
        settings.Mode.Should().Be(SampleMode.Closed);
        settings.Rate.Should().Be(1.5m);
        settings.Ignored.Should().BeNull("a property of another type is not stored");

        board.Current.GetRepository<Registry>().GetSingle(r => r.Name == "sample.limit" && r.BoardID == TestDatabase.BoardId)
            .Value.Should().Be("5");

        service.Get<SampleSettings>(TestDatabase.BoardId + 1).Title.Should().Be("Global", "another board");
    }

    [Test]
    [Description("An extension is installed once for each board, upgraded when its version is higher, tried again after an error")]
    public async Task Install_Upgrade_Test()
    {
        using var board = new TestBoardContext(
            b =>
            {
                b.RegisterType<ForumActorFactory>().As<IForumActorFactory>().InstancePerLifetimeScope();
                b.RegisterType<ForumExtensionInstaller>().AsSelf().InstancePerLifetimeScope();
            },
            useDatabase: true);

        var installer = board.Resolve<ForumExtensionInstaller>();
        var extension = new SampleExtension();

        SampleExtension.Fail = true;

        (await installer.RunAsync([extension])).Should().Be(0);
        StoredVersion(board).Should().BeNull("the install failed");

        SampleExtension.Fail = false;

        (await installer.RunAsync([extension])).Should().Be(1);
        (await installer.RunAsync([extension])).Should().Be(0, "installed");
        StoredVersion(board).Should().Be("1.0");

        extension.Version = new Version(1, 2);

        (await installer.RunAsync([extension])).Should().Be(1);
        StoredVersion(board).Should().Be("1.2");

        SampleExtension.Calls.Should().Equal("install 1 (fail)", "install 1", "upgrade 1 from 1.0");

        (await installer.RunAsync()).Should().Be(0, "no extension is registered");
    }

    private static string StoredVersion(TestBoardContext board) =>
        board.Current.GetRepository<Registry>()
            .GetSingle(r => r.Name == "ext.sample.version" && r.BoardID == TestDatabase.BoardId)?.Value;

    public enum SampleMode
    {
        Open,
        Closed
    }

    public class SampleSettings
    {
        public string Title { get; set; } = "Default";

        public int Limit { get; set; } = 10;

        public bool Enabled { get; set; }

        public SampleMode Mode { get; set; }

        public decimal Rate { get; set; }

        public List<string> Ignored { get; set; }
    }

    public record SampleGreeting(string Text);

    private sealed class SampleExtension : IForumExtension
    {
        public static List<string> Calls { get; } = [];

        public static bool Fail { get; set; }

        public string Name => "Sample";

        public Version Version { get; set; } = new(1, 0);

        public void ConfigureServices(IServiceCollection services, IConfiguration configuration) =>
            services.AddSingleton(new SampleGreeting(configuration?["Sample:Greeting"]));

        public void ConfigureForum(IForumExtensionBuilder forum) =>
            forum.AddPages(typeof(SampleExtension).Assembly)
                .AddLanguageResources(typeof(SampleExtension).Assembly, "YafTests.languages")
                .AddPolicies(o => o.AddPolicy("Sample.Review", p => p.RequireAuthenticatedUser()))
                .AddSettings<SampleSettings>();

        public Task InstallAsync(IForumExtensionContext context)
        {
            context.SystemActor.Should().NotBeNull();
            Calls.Add($"install {context.BoardId}{(Fail ? " (fail)" : string.Empty)}");

            return Fail ? throw new InvalidOperationException("failed") : Task.CompletedTask;
        }

        public Task UpgradeAsync(IForumExtensionContext context, Version from)
        {
            Calls.Add($"upgrade {context.BoardId} from {from}");
            return Task.CompletedTask;
        }
    }

    private sealed class OtherSampleExtension : IForumExtension
    {
        public string Name => "Sample";

        public Version Version => new(1, 0);

        public void ConfigureForum(IForumExtensionBuilder forum)
        {
        }
    }
}
