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

namespace SpinYaff.Tests.Telemetry;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using OpenTelemetry.Trace;

using Serilog;

using SpinYaff.Core.Telemetry;

/// <summary>
/// The configuration of the export (the "OpenTelemetry" section): without an endpoint nothing is exported.
/// </summary>
[TestFixture]
public class TelemetrySetupTests
{
    [Test]
    public void Without_An_Endpoint_Nothing_Is_Exported()
    {
        var configuration = Configuration(new Dictionary<string, string> { ["OpenTelemetry:Endpoint"] = "" });

        var services = new ServiceCollection().AddYafTelemetry(configuration);

        services.Should().NotContain(d => d.ServiceType == typeof(TracerProvider));
        services.BuildServiceProvider().GetService<TracerProvider>().Should().BeNull();

        TelemetrySetup.ConfigureSerilog(new LoggerConfiguration(), configuration, out var exportsLogs);
        exportsLogs.Should().BeFalse();

        // no section at all is the same
        TelemetrySetup.ConfigureSerilog(new LoggerConfiguration(), Configuration([]), out exportsLogs);
        exportsLogs.Should().BeFalse();
        new ServiceCollection().AddYafTelemetry(Configuration([])).Should()
            .NotContain(d => d.ServiceType == typeof(TracerProvider));
    }

    [Test]
    public void With_An_Endpoint_The_Traces_And_The_Logs_Are_Exported()
    {
        var configuration = Configuration(
            new Dictionary<string, string> { ["OpenTelemetry:Endpoint"] = "http://localhost:4317" });

        using var provider = new ServiceCollection().AddLogging().AddYafTelemetry(configuration).BuildServiceProvider();

        provider.GetService<TracerProvider>().Should().NotBeNull();

        TelemetrySetup.ConfigureSerilog(new LoggerConfiguration(), configuration, out var exportsLogs);
        exportsLogs.Should().BeTrue();
    }

    [Test]
    public void The_Endpoints_And_Headers_Of_The_Protocols()
    {
        var grpc = new OpenTelemetryConfiguration { Endpoint = "http://localhost:4317" };

        grpc.IsHttp.Should().BeFalse();
        grpc.GetEndpoint("traces").Should().Be(new Uri("http://localhost:4317"));

        var http = new OpenTelemetryConfiguration
                       {
                           Endpoint = "https://ingest.eu.signoz.cloud:443/",
                           Protocol = "http/protobuf",
                           Headers = "signoz-ingestion-key=abc%3D, other = 1"
                       };

        http.IsHttp.Should().BeTrue();
        http.GetEndpoint("traces").Should().Be(new Uri("https://ingest.eu.signoz.cloud/v1/traces"));
        new OpenTelemetryConfiguration { Endpoint = "http://c:4318/v1/traces", Protocol = "http/protobuf" }
            .GetEndpoint("traces").Should().Be(new Uri("http://c:4318/v1/traces"));
        http.GetHeaders().Should().BeEquivalentTo(
            new Dictionary<string, string> { ["signoz-ingestion-key"] = "abc=", ["other"] = "1" });

        OpenTelemetryConfiguration.From(Configuration([])).Should()
            .BeEquivalentTo(new { Endpoint = (string)null, Protocol = "grpc", ServiceName = "SpinYaff", IsEnabled = false });
    }

    private static IConfiguration Configuration(Dictionary<string, string> values)
    {
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}
