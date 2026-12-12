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

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading.Tasks;

using Autofac;

using Castle.DynamicProxy;

using Microsoft.Extensions.Logging;

using SpinYaff.Core.Modules;
using SpinYaff.Core.Telemetry;

/// <summary>
/// The activities of the service methods (OpenTelemetry): one span per call, named after the method, and the
/// exceptions recorded on the span (the "exception" event of the SigNoz exceptions page) and logged once.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ServiceActivityTests
{
    private readonly ConcurrentQueue<Activity> stopped = new();

    private ActivityListener listener;

    private ListLoggerProvider logs;

    private IContainer container;

    /// <summary>
    /// A service of the tests.
    /// </summary>
    public interface ITelemetryTestService
    {
        int Name { get; }

        int Add(int a, int b);

        void Fail();

        Task<int> AddLaterAsync(int a, TaskCompletionSource<bool> gate);

        Task FailLaterAsync();

        ValueTask<int> ValueLaterAsync(TaskCompletionSource<bool> gate);

        ValueTask<int> ValueFailAsync();

        Task CallFailingServiceAsync();
    }

    /// <summary>
    /// A second service, called by the first.
    /// </summary>
    public interface ITelemetryInnerService
    {
        Task FailAsync();
    }

    [SetUp]
    public void SetUp()
    {
        this.stopped.Clear();

        this.listener = new ActivityListener
                            {
                                ShouldListenTo = source => source.Name == ForumTelemetry.ActivitySourceName,
                                Sample = (ref ActivityCreationOptions<ActivityContext> _) =>
                                    ActivitySamplingResult.AllDataAndRecorded,
                                ActivityStopped = activity => this.stopped.Enqueue(activity)
                            };

        ActivitySource.AddActivityListener(this.listener);

        this.logs = new ListLoggerProvider();
        this.container = this.Build(new LoggerFactory([this.logs]));
    }

    [TearDown]
    public void TearDown()
    {
        this.container.Dispose();
        this.listener.Dispose();
    }

    [Test]
    public void A_Service_Call_Starts_An_Activity_Named_After_The_Method()
    {
        var service = this.container.Resolve<ITelemetryTestService>();

        ProxyUtil.IsProxy(service).Should().BeTrue();
        service.Add(2, 3).Should().Be(5);
        _ = service.Name;

        var activity = this.stopped.Should().ContainSingle().Subject;

        activity.DisplayName.Should().Be("ITelemetryTestService.Add");
        activity.Kind.Should().Be(ActivityKind.Internal);
        activity.Status.Should().Be(ActivityStatusCode.Unset);
        activity.GetTagItem("code.function.name").Should()
            .Be($"{typeof(ITelemetryTestService).FullName}.Add");
        this.logs.Errors.Should().BeEmpty();
    }

    [Test]
    public async Task The_Activity_Of_An_Async_Method_Ends_With_Its_Task()
    {
        var service = this.container.Resolve<ITelemetryTestService>();
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var parent = Activity.Current;
        var task = service.AddLaterAsync(1, gate);

        // the caller goes on in its own activity
        Activity.Current.Should().BeSameAs(parent);
        this.stopped.Should().BeEmpty();

        gate.SetResult(true);
        (await task).Should().Be(2);

        await WaitForAsync(() => !this.stopped.IsEmpty);

        var activity = this.stopped.Should().ContainSingle().Subject;
        activity.DisplayName.Should().Be("ITelemetryTestService.AddLaterAsync");
        activity.Status.Should().Be(ActivityStatusCode.Unset);
    }

    [Test]
    public async Task A_Pending_Value_Task_Is_Awaited_Once_And_Ends_The_Activity()
    {
        var service = this.container.Resolve<ITelemetryTestService>();
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var task = service.ValueLaterAsync(gate);
        gate.SetResult(true);

        (await task).Should().Be(7);

        await WaitForAsync(() => !this.stopped.IsEmpty);
        this.stopped.Should().ContainSingle().Which.DisplayName.Should().Be("ITelemetryTestService.ValueLaterAsync");
    }

    [Test]
    public void A_Throwing_Method_Records_The_Exception_And_Logs_It_Once()
    {
        var service = this.container.Resolve<ITelemetryTestService>();

        service.Invoking(s => s.Fail()).Should().Throw<InvalidOperationException>().WithMessage("sync failure");

        ShouldHaveRecorded(this.stopped.Should().ContainSingle().Subject, "sync failure");
        this.logs.Errors.Should().ContainSingle().Which.Should().Contain("ITelemetryTestService.Fail");
    }

    [Test]
    public async Task A_Failing_Async_Method_Records_The_Exception_And_Logs_It_Once()
    {
        var service = this.container.Resolve<ITelemetryTestService>();

        await service.Awaiting(s => s.FailLaterAsync()).Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("async failure");

        await WaitForAsync(() => !this.stopped.IsEmpty);

        ShouldHaveRecorded(this.stopped.Should().ContainSingle().Subject, "async failure");
        this.logs.Errors.Should().ContainSingle().Which.Should().Contain("ITelemetryTestService.FailLaterAsync");
    }

    [Test]
    public async Task A_Failing_Value_Task_Records_The_Exception()
    {
        var service = this.container.Resolve<ITelemetryTestService>();

        await service.Awaiting(s => s.ValueFailAsync().AsTask()).Should().ThrowAsync<InvalidOperationException>();

        await WaitForAsync(() => !this.stopped.IsEmpty);

        ShouldHaveRecorded(this.stopped.Should().ContainSingle().Subject, "value failure");
        this.logs.Errors.Should().ContainSingle();
    }

    [Test]
    public async Task An_Exception_Through_Nested_Services_Is_Recorded_And_Logged_Once()
    {
        var service = this.container.Resolve<ITelemetryTestService>();

        await service.Awaiting(s => s.CallFailingServiceAsync()).Should().ThrowAsync<InvalidOperationException>();

        await WaitForAsync(() => this.stopped.Count == 2);

        var inner = this.stopped.Single(a => a.DisplayName == "ITelemetryInnerService.FailAsync");
        var outer = this.stopped.Single(a => a.DisplayName == "ITelemetryTestService.CallFailingServiceAsync");

        inner.Parent.Should().BeSameAs(outer);
        ShouldHaveRecorded(inner, "inner failure");

        // the caller gets the error status, not the exception event again
        outer.Status.Should().Be(ActivityStatusCode.Error);
        outer.Events.Should().NotContain(e => e.Name == "exception");

        this.logs.Errors.Should().ContainSingle();
    }

    [Test]
    public void Without_A_Listener_There_Is_No_Activity_But_The_Exception_Is_Logged()
    {
        this.listener.Dispose();

        var service = this.container.Resolve<ITelemetryTestService>();

        service.Add(1, 1).Should().Be(2);
        service.Invoking(s => s.Fail()).Should().Throw<InvalidOperationException>();

        this.stopped.Should().BeEmpty();
        this.logs.Errors.Should().ContainSingle();
    }

    [Test]
    public async Task An_Unhandled_Request_Exception_Is_Recorded_On_The_Request_Span_Once()
    {
        var handler = new TelemetryExceptionHandler();
        var context = new Microsoft.AspNetCore.Http.DefaultHttpContext();

        using (var request = ForumTelemetry.Source.StartActivity("GET /topic"))
        {
            (await handler.TryHandleAsync(context, new InvalidOperationException("request failure"), default))
                .Should().BeFalse();
        }

        ShouldHaveRecorded(this.stopped.Should().ContainSingle().Subject, "request failure");

        // an exception that a service span recorded only sets the error status of the request
        var service = this.container.Resolve<ITelemetryTestService>();
        var exception = service.Invoking(s => s.Fail()).Should().Throw<InvalidOperationException>().Which;
        this.stopped.Clear();

        using (ForumTelemetry.Source.StartActivity("GET /other"))
        {
            await handler.TryHandleAsync(context, exception, default);
        }

        var other = this.stopped.Should().ContainSingle().Subject;
        other.Status.Should().Be(ActivityStatusCode.Error);
        other.Events.Should().BeEmpty();
    }

    [Test]
    public void The_Services_Of_The_Forum_Are_Traced_And_The_Infrastructure_Is_Not()
    {
        var core = typeof(ForumTelemetry).Assembly;

        DynamicServicesModule.IsTracedService(typeof(Core.Services.Moderation.ModerationService)).Should().BeTrue();
        DynamicServicesModule.IsTracedService(typeof(Core.Services.Queries.BoardStatisticsService)).Should().BeTrue();
        DynamicServicesModule.IsTracedService(core.GetType("SpinYaff.Core.Services.Admin.UserAdminService", true))
            .Should().BeTrue();

        DynamicServicesModule.IsTracedService(core.GetType("SpinYaff.Core.Services.Actors.CurrentForumUser", true))
            .Should().BeFalse();
        DynamicServicesModule.IsTracedService(core.GetType("SpinYaff.Core.Services.RequestInfo", true)).Should()
            .BeFalse();
        DynamicServicesModule.IsTracedService(typeof(TelemetryTestService)).Should().BeFalse();
    }

    /// <summary>
    /// Measures the cost of a call through the proxy, without and with a listener (run by hand).
    /// </summary>
    [Test]
    [Explicit("measures the overhead of the proxy")]
    public void Overhead_Of_A_Service_Call()
    {
        const int Calls = 1_000_000;

        var plain = new TelemetryTestService(null);
        var traced = this.container.Resolve<ITelemetryTestService>();

        static double Measure(Action call)
        {
            for (var i = 0; i < 10_000; i++)
            {
                call();
            }

            var watch = Stopwatch.StartNew();

            for (var i = 0; i < Calls; i++)
            {
                call();
            }

            return watch.Elapsed.TotalNanoseconds / Calls;
        }

        var direct = Measure(() => plain.Add(1, 2));

        this.listener.Dispose();
        var unlistened = Measure(() => traced.Add(1, 2));

        // a listener that records the spans and keeps none (the exporter of the SDK batches them)
        using var recording = new ActivityListener
                                  {
                                      ShouldListenTo = source => source.Name == ForumTelemetry.ActivitySourceName,
                                      Sample = (ref ActivityCreationOptions<ActivityContext> _) =>
                                          ActivitySamplingResult.AllDataAndRecorded
                                  };

        ActivitySource.AddActivityListener(recording);
        var listened = Measure(() => traced.Add(1, 2));
        var bare = Measure(() => ForumTelemetry.Source.StartActivity("bare")?.Dispose());

        TestContext.Out.WriteLine(
            $"direct {direct:F0} ns, proxy without listener {unlistened:F0} ns, proxy with a recorded span {listened:F0} ns, a bare activity {bare:F0} ns");

        unlistened.Should().BeLessThan(listened);
    }

    private static void ShouldHaveRecorded(Activity activity, string message)
    {
        activity.Status.Should().Be(ActivityStatusCode.Error);
        activity.StatusDescription.Should().Be(message);

        var exception = activity.Events.Should().ContainSingle(e => e.Name == "exception").Subject;
        exception.Tags.Should().Contain(
            new KeyValuePair<string, object>("exception.type", typeof(InvalidOperationException).FullName));
        exception.Tags.Should().Contain(new KeyValuePair<string, object>("exception.message", message));
    }

    private static async Task WaitForAsync(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++)
        {
            await Task.Delay(10);
        }
    }

    private IContainer Build(ILoggerFactory loggerFactory)
    {
        var builder = new ContainerBuilder();

        builder.RegisterInstance(loggerFactory).As<ILoggerFactory>();
        builder.RegisterType<ServiceActivityInterceptor>().AsSelf().SingleInstance();
        builder.RegisterType(typeof(TelemetryTestService)).As<ITelemetryTestService>()
            .WithServiceActivity(typeof(ITelemetryTestService));
        builder.RegisterType(typeof(TelemetryInnerService)).As<ITelemetryInnerService>()
            .WithServiceActivity(typeof(ITelemetryInnerService));

        return builder.Build();
    }

    /// <summary>
    /// The service of the tests.
    /// </summary>
    internal sealed class TelemetryTestService(ITelemetryInnerService inner) : ITelemetryTestService
    {
        public int Name => 1;

        public int Add(int a, int b) => a + b;

        public void Fail() => throw new InvalidOperationException("sync failure");

        public async Task<int> AddLaterAsync(int a, TaskCompletionSource<bool> gate)
        {
            await gate.Task;
            return a + 1;
        }

        public async Task FailLaterAsync()
        {
            await Task.Yield();
            throw new InvalidOperationException("async failure");
        }

        public async ValueTask<int> ValueLaterAsync(TaskCompletionSource<bool> gate)
        {
            await gate.Task;
            return 7;
        }

        public async ValueTask<int> ValueFailAsync()
        {
            await Task.Yield();
            throw new InvalidOperationException("value failure");
        }

        public Task CallFailingServiceAsync() => inner.FailAsync();
    }

    /// <summary>
    /// The inner service of the tests.
    /// </summary>
    internal sealed class TelemetryInnerService : ITelemetryInnerService
    {
        public async Task FailAsync()
        {
            await Task.Yield();
            throw new InvalidOperationException("inner failure");
        }
    }

    /// <summary>
    /// Keeps the error entries.
    /// </summary>
    private sealed class ListLoggerProvider : ILoggerProvider
    {
        public ConcurrentQueue<string> Errors { get; } = new();

        public ILogger CreateLogger(string categoryName) => new ListLogger(this, categoryName);

        public void Dispose()
        {
            // nothing to dispose
        }

        private sealed class ListLogger(ListLoggerProvider provider, string category) : ILogger
        {
            public IDisposable BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception exception,
                Func<TState, Exception, string> formatter)
            {
                if (logLevel >= LogLevel.Error)
                {
                    provider.Errors.Enqueue($"{category}: {formatter(state, exception)} ({exception?.Message})");
                }
            }
        }
    }
}
