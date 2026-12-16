# Telemetry and logging

SpinYaff writes its logs with [Serilog](https://serilog.net/) and can export traces and logs with
[OpenTelemetry](https://opentelemetry.io/) (OTLP), for example to [SigNoz](https://signoz.io/). Every web project and
every host application that calls `AddYafCore(...)` and `ConfigureYafLogging()` gets it.

Without an OpenTelemetry endpoint nothing is exported: the logs go to the console and to the event log of the forum,
like before.

## What is recorded

- **Traces.** A span for each call of a service method of the forum (the services in `SpinYaff.Core.Services`, see
  the services catalogue), named `IServiceName.MethodName`. The span of an async method ends when its task ends.
  Also a span for each request (ASP.NET Core), each outgoing `HttpClient` call and each database command
  (`SpinYaff.Data`, with the SQL text but not the parameter values). The activity sources are `SpinYaff` and
  `SpinYaff.Data`.
- **Background work.** Each run of a background task (`MailSendTask`, `DigestSendTask`, `UpdateSearchIndexTask`,
  ...) starts a trace of its own, with a root span named after the task (tags `spinyaff.background`,
  `spinyaff.task.name`, `spinyaff.board.id`) and the spans of its services and database commands below it. The mail
  queue sending that a new mail starts is a trace named `MailQueue`. A failed run gets the `Error` status and is
  logged in its trace. Runs of the periodic tasks are frequent: sample them at the collector if they are noise.
- **Errors.** When a service method throws, its span gets the status `Error` and an `exception` event (type, message,
  stack trace), which is what the Exceptions page of SigNoz lists. The exception is logged once at `Error` (category
  `SpinYaff.Services`). The spans of the calling services only get the `Error` status, so an exception is listed once.
  An unhandled exception of a request is recorded on the span of the request in the same way, unless a service span
  recorded it already.
- **Logs.** Everything logged through `ILogger` (including the forum's own error log entries) goes to Serilog, and
  with an endpoint also to OTLP, with the trace and span ids of the request: in SigNoz the logs of a trace are shown
  with it.
- **Event log.** The event log of the forum (Admin > Event Log) is written as before.

## Configuration

`appsettings.json`:

```json
"OpenTelemetry": {
  "Endpoint": "",            // e.g. http://localhost:4317 (grpc) or http://localhost:4318 (http/protobuf)
  "Protocol": "grpc",        // or "http/protobuf"
  "ServiceName": "SpinYaff",
  "Headers": ""              // name=value pairs separated by commas, e.g. signoz-ingestion-key=<key>
},
"Serilog": {
  "MinimumLevel": {
    "Default": "Information",
    "Override": { "Microsoft": "Warning", "Microsoft.Hosting.Lifetime": "Information" }
  },
  "WriteTo": [ { "Name": "Console" } ]
}
```

The `Serilog` section is read by [Serilog.Settings.Configuration](https://github.com/serilog/serilog-settings-configuration)
(the console and the OpenTelemetry sinks are available; other sinks need their package). Without a `Serilog` section
the logs go to the console. The `Logging:LogLevel` filters of ASP.NET Core still apply first.

Like every setting, the values can come from environment variables, e.g. `OpenTelemetry__Endpoint` and
`OpenTelemetry__Headers` (better for the ingestion key than the file).

## SigNoz

**Self-hosted** (e.g. the Docker Compose setup of SigNoz): the SigNoz OpenTelemetry collector listens on 4317 (gRPC)
and 4318 (HTTP).

```json
"OpenTelemetry": { "Endpoint": "http://localhost:4317", "Protocol": "grpc" }
```

**SigNoz Cloud:** the ingestion endpoint of your region and the ingestion key (Settings > Ingestion):

```json
"OpenTelemetry": {
  "Endpoint": "https://ingest.<region>.signoz.cloud:443",
  "Protocol": "grpc",
  "Headers": "signoz-ingestion-key=<your key>"
}
```

Then open the forum: the service `SpinYaff` shows up under Services, its traces under Traces, the exceptions under
Exceptions and the logs under Logs.

Any other OTLP backend (an OpenTelemetry collector, Jaeger, Grafana Tempo/Loki, Seq, ...) works the same way.

## Host applications and extensions

The tracing is registered with `services.AddOpenTelemetry()` (OpenTelemetry.Extensions.Hosting), so a host
application can add its own sources and instrumentations:

```csharp
builder.Services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddSource("MyExtension"));
```

The services of an extension (`[ExportService]` in the extension's assembly) get no spans of their own; an extension
can start activities on its own `ActivitySource` and add it like above.

## Overhead

Without an endpoint the service activities have no listener: a service call goes through a proxy, measured at about
40 to 90 ns per call. With an endpoint each service call creates a span; the cost is that of an `Activity` itself (measured at about
9 microseconds on the build server, the same as a bare `ActivitySource.StartActivity`), i.e. about 0.1 to 0.5 ms for
the 10 to 50 service calls of a page, small next to its 30 to 300 ms.
