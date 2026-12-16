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
using System.Diagnostics;

/// <summary>
/// The activity source of the forum and the recording of the errors on the spans.
/// </summary>
internal static class ForumTelemetry
{
    /// <summary>
    /// The name of the activity source of the services.
    /// </summary>
    public const string ActivitySourceName = "SpinYaff";

    /// <summary>
    /// The name of the activity source of the database commands (SpinYaff.Data.EF).
    /// </summary>
    public const string DataActivitySourceName = "SpinYaff.Data";

    /// <summary>
    /// The category of the log entries of the failed service methods.
    /// </summary>
    public const string ServicesLoggerName = "SpinYaff.Services";

    /// <summary>
    /// The key in <see cref="Exception.Data"/> that marks an exception as recorded and logged.
    /// </summary>
    private const string RecordedKey = "SpinYaff.Telemetry.Recorded";

    /// <summary>
    /// Gets the activity source of the services.
    /// </summary>
    public static ActivitySource Source { get; } =
        new(ActivitySourceName, typeof(ForumTelemetry).Assembly.GetName().Version?.ToString());

    /// <summary>
    /// Starts the span of a background run (a task, the mail queue) as the root of a trace of its own: not a child
    /// of the request that started the background work, which ended long before.
    /// </summary>
    /// <remarks>
    /// Clears <see cref="Activity.Current"/> of the caller, so call it at the start of an async method (its changes
    /// of the execution context do not flow back to its caller) or on a thread of the background work.
    /// </remarks>
    /// <param name="name">The name of the span (the name of the task).</param>
    /// <returns>The span, <see langword="null"/> when nothing listens.</returns>
    public static Activity StartBackgroundActivity(string name)
    {
        Activity.Current = null;

        var activity = Source.StartActivity(name, ActivityKind.Internal);

        activity?.SetTag("spinyaff.background", true);

        return activity;
    }

    /// <summary>
    /// Marks the exception as recorded: the first span it passes records it and logs it, the spans of the callers
    /// only get the error status.
    /// </summary>
    /// <param name="exception">The exception.</param>
    /// <returns><see langword="true"/> the first time, <see langword="false"/> when it was recorded already.</returns>
    public static bool MarkRecorded(Exception exception)
    {
        try
        {
            if (exception.Data[RecordedKey] is true)
            {
                return false;
            }

            exception.Data[RecordedKey] = true;

            return true;
        }
        catch (Exception e) when (e is NotSupportedException or ArgumentException)
        {
            // an exception with read-only data is recorded each time
            return true;
        }
    }

    /// <summary>
    /// Records the exception on the span: the error status, and the "exception" event (the exceptions page of
    /// SigNoz) unless a span of a called service recorded it already.
    /// </summary>
    /// <param name="activity">The span, <see langword="null"/> when nothing listens.</param>
    /// <param name="exception">The exception.</param>
    /// <returns><see langword="true"/> when the exception was recorded the first time (to log it once).</returns>
    public static bool RecordException(Activity activity, Exception exception)
    {
        activity?.SetStatus(ActivityStatusCode.Error, exception.Message);

        if (!MarkRecorded(exception))
        {
            return false;
        }

        activity?.AddException(exception);

        return true;
    }
}
