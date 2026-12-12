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

using System;

using Microsoft.Extensions.Configuration;

/// <summary>
/// The "OpenTelemetry" section of the configuration: where the traces and the logs are exported to (OTLP). Without
/// an endpoint nothing is exported.
/// </summary>
internal sealed class OpenTelemetryConfiguration
{
    /// <summary>
    /// The name of the configuration section.
    /// </summary>
    public const string SectionName = "OpenTelemetry";

    /// <summary>
    /// Gets or sets the OTLP endpoint, e.g. <c>http://localhost:4317</c> (gRPC) or <c>http://localhost:4318</c>
    /// (HTTP). Empty: nothing is exported.
    /// </summary>
    public string Endpoint { get; set; }

    /// <summary>
    /// Gets or sets the protocol: <c>grpc</c> (the default) or <c>http/protobuf</c>.
    /// </summary>
    public string Protocol { get; set; } = "grpc";

    /// <summary>
    /// Gets or sets the service name of the traces and logs.
    /// </summary>
    public string ServiceName { get; set; } = "SpinYaff";

    /// <summary>
    /// Gets or sets the headers sent with the exports, as <c>name=value</c> pairs separated by commas, e.g.
    /// <c>signoz-ingestion-key=...</c> for SigNoz Cloud.
    /// </summary>
    public string Headers { get; set; }

    /// <summary>
    /// Gets a value indicating whether the traces and logs are exported.
    /// </summary>
    public bool IsEnabled => !string.IsNullOrWhiteSpace(this.Endpoint);

    /// <summary>
    /// Gets a value indicating whether the protocol is HTTP (protobuf).
    /// </summary>
    public bool IsHttp =>
        this.Protocol?.StartsWith("http", StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>
    /// Reads the section of the configuration.
    /// </summary>
    /// <param name="configuration">The configuration.</param>
    /// <returns>The telemetry configuration, the defaults when the section is missing.</returns>
    public static OpenTelemetryConfiguration From(IConfiguration configuration)
    {
        return configuration?.GetSection(SectionName).Get<OpenTelemetryConfiguration>() ??
               new OpenTelemetryConfiguration();
    }

    /// <summary>
    /// Gets the endpoint of a signal: gRPC uses the endpoint, HTTP its path (e.g. <c>/v1/traces</c>).
    /// </summary>
    /// <param name="signal">The signal, <c>traces</c> or <c>logs</c>.</param>
    /// <returns>The endpoint.</returns>
    public Uri GetEndpoint(string signal)
    {
        var endpoint = this.Endpoint.Trim();

        if (!this.IsHttp)
        {
            return new Uri(endpoint);
        }

        var path = $"/v1/{signal}";

        return new Uri(endpoint.EndsWith(path, StringComparison.OrdinalIgnoreCase)
                           ? endpoint
                           : endpoint.TrimEnd('/') + path);
    }

    /// <summary>
    /// Gets the headers as name and value.
    /// </summary>
    /// <returns>The headers.</returns>
    public System.Collections.Generic.Dictionary<string, string> GetHeaders()
    {
        var headers = new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(this.Headers))
        {
            return headers;
        }

        foreach (var pair in this.Headers.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var separator = pair.IndexOf('=');

            if (separator > 0)
            {
                headers[pair[..separator].Trim()] = Uri.UnescapeDataString(pair[(separator + 1)..].Trim());
            }
        }

        return headers;
    }
}
