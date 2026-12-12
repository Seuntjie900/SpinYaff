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

using System.Threading.Tasks;

using Autofac;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using OpenTelemetry.Trace;

using Serilog;

using SpinYaff.Core.Telemetry;

/// <summary>
/// Sends a failing service call to a running OTLP collector (e.g. SigNoz or the OpenTelemetry collector on
/// localhost:4317): the span with the "exception" event and the error log entry. Run by hand, the collector shows
/// what arrived.
/// </summary>
[TestFixture]
[Explicit("needs an OTLP collector, SPINYAFF_OTLP_ENDPOINT or http://localhost:4317")]
public class CollectorExportTests
{
    [Test]
    public async Task A_Failing_Service_Call_Is_Exported()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string>
                {
                    ["OpenTelemetry:Endpoint"] =
                        Environment.GetEnvironmentVariable("SPINYAFF_OTLP_ENDPOINT") ?? "http://localhost:4317",
                    ["OpenTelemetry:Protocol"] = Environment.GetEnvironmentVariable("SPINYAFF_OTLP_PROTOCOL") ?? "grpc",
                    ["OpenTelemetry:ServiceName"] = "SpinYaff.Tests"
                }).Build();

        var provider = new ServiceCollection()
            .AddLogging(logging => logging.AddSerilog(TelemetrySetup.CreateSerilogLogger(configuration), dispose: true))
            .AddYafTelemetry(configuration)
            .BuildServiceProvider();

        var tracerProvider = provider.GetRequiredService<TracerProvider>();

        var builder = new ContainerBuilder();
        builder.RegisterInstance(provider.GetRequiredService<ILoggerFactory>()).As<ILoggerFactory>();
        builder.RegisterType<ServiceActivityInterceptor>().AsSelf().SingleInstance();
        builder.RegisterType(typeof(ServiceActivityTests.TelemetryTestService)).As<ServiceActivityTests.ITelemetryTestService>()
            .WithServiceActivity(typeof(ServiceActivityTests.ITelemetryTestService));
        builder.RegisterType(typeof(ServiceActivityTests.TelemetryInnerService)).As<ServiceActivityTests.ITelemetryInnerService>()
            .WithServiceActivity(typeof(ServiceActivityTests.ITelemetryInnerService));

        await using (var container = builder.Build())
        {
            var service = container.Resolve<ServiceActivityTests.ITelemetryTestService>();

            service.Add(1, 2).Should().Be(3);
            service.Invoking(s => s.Fail()).Should().Throw<InvalidOperationException>();
            await service.Awaiting(s => s.CallFailingServiceAsync()).Should().ThrowAsync<InvalidOperationException>();
        }

        tracerProvider.ForceFlush().Should().BeTrue();

        // flushes the Serilog sink
        await provider.DisposeAsync();
    }
}
