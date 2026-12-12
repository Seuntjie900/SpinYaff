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

namespace SpinYaff.Core.Telemetry;

using System.Collections.Generic;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

using Serilog;
using Serilog.Settings.Configuration;
using Serilog.Sinks.OpenTelemetry;

/// <summary>
/// The OpenTelemetry traces and the Serilog logs of the forum. Without an OpenTelemetry endpoint nothing is
/// exported, and the activities of the services have no listener.
/// </summary>
internal static class TelemetrySetup
{
    /// <summary>
    /// The name of the Serilog section of the configuration.
    /// </summary>
    public const string SerilogSectionName = "Serilog";

    /// <summary>
    /// Gets the version of the forum (the service version of the traces and logs).
    /// </summary>
    private static string Version => typeof(TelemetrySetup).Assembly.GetName().Version?.ToString();

    /// <summary>
    /// Adds the tracing: the activities of the services and the database commands, ASP.NET Core and the
    /// HttpClient, exported with OTLP. Nothing when the endpoint is empty.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="configuration">The configuration.</param>
    /// <returns>The services.</returns>
    public static IServiceCollection AddYafTelemetry(this IServiceCollection services, IConfiguration configuration)
    {
        var telemetry = OpenTelemetryConfiguration.From(configuration);

        if (!telemetry.IsEnabled)
        {
            return services;
        }

        // the unhandled exceptions of the requests (the error page handles them)
        services.AddExceptionHandler<TelemetryExceptionHandler>();

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(telemetry.ServiceName, serviceVersion: Version))
            .WithTracing(
                tracing => tracing
                    .AddSource(ForumTelemetry.ActivitySourceName, ForumTelemetry.DataActivitySourceName)
                    .AddAspNetCoreInstrumentation(
                        options =>
                        {
                            // recorded once: not again when a service span recorded the exception
                            options.RecordException = false;
                            options.EnrichWithException = (activity, exception) =>
                                ForumTelemetry.RecordException(activity, exception);
                        })
                    .AddHttpClientInstrumentation(options => options.RecordException = true)
                    .AddOtlpExporter(
                        options =>
                        {
                            options.Endpoint = telemetry.GetEndpoint("traces");
                            options.Protocol = telemetry.IsHttp
                                                   ? OtlpExportProtocol.HttpProtobuf
                                                   : OtlpExportProtocol.Grpc;
                            options.Headers = telemetry.Headers;
                        }));

        return services;
    }

    /// <summary>
    /// Creates the Serilog logger: the "Serilog" section of the configuration (the console when there is none), and
    /// the OTLP export of the logs (with the trace and span ids) when there is an OpenTelemetry endpoint.
    /// </summary>
    /// <param name="configuration">The configuration.</param>
    /// <returns>The logger.</returns>
    public static Serilog.Core.Logger CreateSerilogLogger(IConfiguration configuration)
    {
        return ConfigureSerilog(new LoggerConfiguration(), configuration, out _).CreateLogger();
    }

    /// <summary>
    /// Configures the Serilog logger.
    /// </summary>
    /// <param name="logger">The logger configuration.</param>
    /// <param name="configuration">The configuration.</param>
    /// <param name="exportsLogs">Whether the logs are exported with OTLP.</param>
    /// <returns>The logger configuration.</returns>
    public static LoggerConfiguration ConfigureSerilog(
        LoggerConfiguration logger,
        IConfiguration configuration,
        out bool exportsLogs)
    {
        if (configuration?.GetSection(SerilogSectionName).Exists() == true)
        {
            logger.ReadFrom.Configuration(
                configuration,
                new ConfigurationReaderOptions(
                    typeof(ConsoleLoggerConfigurationExtensions).Assembly,
                    typeof(OpenTelemetryLoggerConfigurationExtensions).Assembly)
                    {
                        SectionName = SerilogSectionName
                    });
        }
        else
        {
            logger.WriteTo.Console();
        }

        logger.Enrich.FromLogContext();

        var telemetry = OpenTelemetryConfiguration.From(configuration);

        exportsLogs = telemetry.IsEnabled;

        if (exportsLogs)
        {
            logger.WriteTo.OpenTelemetry(
                options =>
                {
                    // the sink adds the path of the logs (/v1/logs) for HTTP
                    options.Endpoint = telemetry.Endpoint.Trim();
                    options.Protocol = telemetry.IsHttp ? OtlpProtocol.HttpProtobuf : OtlpProtocol.Grpc;
                    options.Headers = telemetry.GetHeaders();
                    options.ResourceAttributes = new Dictionary<string, object>
                                                     {
                                                         ["service.name"] = telemetry.ServiceName,
                                                         ["service.version"] = Version
                                                     };

                    // the export is no HttpClient span of its own
                    options.OnBeginSuppressInstrumentation = SuppressInstrumentationScope.Begin;
                });
        }

        return logger;
    }
}
