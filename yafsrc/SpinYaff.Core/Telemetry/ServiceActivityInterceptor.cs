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
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using System.Threading.Tasks;

using Castle.DynamicProxy;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>
/// Starts an activity ("IServiceName.MethodName") for each call of a service method, and records and logs the
/// exception when the method fails. The activity of an async method ends when its task ends.
/// </summary>
internal sealed partial class ServiceActivityInterceptor : IInterceptor
{
    /// <summary>
    /// The service methods by method.
    /// </summary>
    private static readonly ConcurrentDictionary<MethodInfo, ServiceMethod> Methods = new();

    /// <summary>
    /// The logger of the failed service methods.
    /// </summary>
    private readonly ILogger logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ServiceActivityInterceptor"/> class.
    /// </summary>
    /// <param name="loggerFactory">The logger factory, <see langword="null"/> logs nothing.</param>
    public ServiceActivityInterceptor(ILoggerFactory loggerFactory = null)
    {
        this.logger = loggerFactory?.CreateLogger(ForumTelemetry.ServicesLoggerName) ?? NullLogger.Instance;
    }

    /// <summary>
    /// Calls the service method in its activity.
    /// </summary>
    /// <param name="invocation">The invocation.</param>
    public void Intercept(IInvocation invocation)
    {
        var method = invocation.Method;

        // property accessors and events
        if (method.IsSpecialName)
        {
            invocation.Proceed();
            return;
        }

        var serviceMethod = Methods.GetOrAdd(method, ServiceMethod.Create);

        var parent = Activity.Current;
        var activity = ForumTelemetry.Source.StartActivity(serviceMethod.Name);

        if (activity is { IsAllDataRequested: true })
        {
            activity.SetTag("code.function.name", serviceMethod.FullName);
        }

        try
        {
            invocation.Proceed();
        }
        catch (Exception exception)
        {
            this.Fail(activity, serviceMethod, exception);
            activity?.Dispose();
            throw;
        }

        var task = serviceMethod.GetTask(invocation);

        if (task is null)
        {
            activity?.Dispose();
            return;
        }

        if (task.IsCompleted)
        {
            this.Complete(task, activity, serviceMethod);
            return;
        }

        // the caller awaits a task that awaits the one of the method and then ends the activity: nothing runs on the
        // thread that completes the task of the method (no continuation of its own)
        invocation.ReturnValue = serviceMethod.Wrap(task, new Pending(this, activity, serviceMethod));

        // the caller goes on in its own activity, the activity of the method ends with its task
        if (activity is not null)
        {
            Activity.Current = parent;
        }
    }

    /// <summary>
    /// Logs that a service method failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="serviceMethod">The service method.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 1, Level = LogLevel.Error, Message = "The service method {ServiceMethod} failed")]
    private static partial void LogFailed(ILogger logger, string serviceMethod, Exception exception);

    /// <summary>
    /// Ends the activity of a completed task.
    /// </summary>
    /// <param name="task">The task.</param>
    /// <param name="activity">The activity.</param>
    /// <param name="serviceMethod">The service method.</param>
    private void Complete(Task task, Activity activity, ServiceMethod serviceMethod)
    {
        if (task.IsFaulted)
        {
            var exception = task.Exception!.InnerExceptions.Count == 1
                                ? task.Exception.InnerException!
                                : task.Exception;

            this.Fail(activity, serviceMethod, exception);
        }

        activity?.Dispose();
    }

    /// <summary>
    /// Records the exception on the activity and logs it, once for the calls of nested services.
    /// </summary>
    /// <param name="activity">The activity.</param>
    /// <param name="serviceMethod">The service method.</param>
    /// <param name="exception">The exception.</param>
    private void Fail(Activity activity, ServiceMethod serviceMethod, Exception exception)
    {
        // a cancelled request is no error
        if (exception is OperationCanceledException)
        {
            return;
        }

        if (ForumTelemetry.RecordException(activity, exception))
        {
            LogFailed(this.logger, serviceMethod.Name, exception);
        }
    }

    /// <summary>
    /// A pending async call: ends its activity when its task ends.
    /// </summary>
    /// <param name="Interceptor">The interceptor.</param>
    /// <param name="Activity">The activity, <see langword="null"/> when nothing listens.</param>
    /// <param name="Method">The service method.</param>
    private sealed record Pending(ServiceActivityInterceptor Interceptor, Activity Activity, ServiceMethod Method)
    {
        /// <summary>
        /// Awaits the task of the method.
        /// </summary>
        /// <param name="task">The task.</param>
        /// <returns>The task of the caller.</returns>
        public async Task AwaitAsync(Task task)
        {
            try
            {
                await task;
            }
            catch (Exception exception)
            {
                this.Interceptor.Fail(this.Activity, this.Method, exception);
                throw;
            }
            finally
            {
                this.Activity?.Dispose();
            }
        }

        /// <summary>
        /// Awaits the task of the method.
        /// </summary>
        /// <param name="task">The task.</param>
        /// <typeparam name="T">The type of the result.</typeparam>
        /// <returns>The task of the caller.</returns>
        public async Task<T> AwaitAsync<T>(Task<T> task)
        {
            try
            {
                return await task;
            }
            catch (Exception exception)
            {
                this.Interceptor.Fail(this.Activity, this.Method, exception);
                throw;
            }
            finally
            {
                this.Activity?.Dispose();
            }
        }
    }

    /// <summary>
    /// A service method: its span name and how it returns.
    /// </summary>
    private sealed class ServiceMethod
    {
        /// <summary>
        /// The helper that converts a <see cref="ValueTask{TResult}"/>.
        /// </summary>
        private static readonly MethodInfo ValueTaskOfTMethod =
            typeof(ServiceMethod).GetMethod(nameof(ValueTaskOfT), BindingFlags.Public | BindingFlags.Static)!;

        /// <summary>
        /// The helper that wraps a <see cref="Task{TResult}"/>.
        /// </summary>
        private static readonly MethodInfo WrapTaskOfTMethod =
            typeof(ServiceMethod).GetMethod(nameof(WrapTaskOfT), BindingFlags.Public | BindingFlags.Static)!;

        /// <summary>
        /// The helper that wraps a <see cref="ValueTask{TResult}"/>.
        /// </summary>
        private static readonly MethodInfo WrapValueTaskOfTMethod =
            typeof(ServiceMethod).GetMethod(nameof(WrapValueTaskOfT), BindingFlags.Public | BindingFlags.Static)!;

        /// <summary>
        /// Gets the span name, "IServiceName.MethodName".
        /// </summary>
        public required string Name { get; init; }

        /// <summary>
        /// Gets the full name of the method.
        /// </summary>
        public required string FullName { get; init; }

        /// <summary>
        /// Gets the task of the return value, <see langword="null"/> for a method that is not async.
        /// </summary>
        public required Func<IInvocation, Task> GetTask { get; init; }

        /// <summary>
        /// Gets the return value for the caller of a pending task: a task of the same type that awaits it.
        /// </summary>
        public required Func<Task, Pending, object> Wrap { get; init; }

        /// <summary>
        /// Creates the service method of a method.
        /// </summary>
        /// <param name="method">The method of the service interface.</param>
        /// <returns>The service method.</returns>
        public static ServiceMethod Create(MethodInfo method)
        {
            var type = method.DeclaringType!;
            var typeName = type.Name;
            var tick = typeName.IndexOf('`');

            if (tick > 0)
            {
                typeName = typeName[..tick];
            }

            return new ServiceMethod
                       {
                           Name = $"{typeName}.{method.Name}",
                           FullName = $"{type.FullName}.{method.Name}",
                           GetTask = TaskOf(method.ReturnType),
                           Wrap = WrapOf(method.ReturnType)
                       };
        }

        /// <summary>
        /// Gets how to read the task of a return type.
        /// </summary>
        /// <param name="returnType">The return type.</param>
        /// <returns>The function that returns the task.</returns>
        private static Func<IInvocation, Task> TaskOf(Type returnType)
        {
            if (returnType == typeof(Task) || IsGeneric(returnType, typeof(Task<>)))
            {
                return static invocation => invocation.ReturnValue as Task;
            }

            if (returnType == typeof(ValueTask))
            {
                return ValueTask;
            }

            if (IsGeneric(returnType, typeof(ValueTask<>)))
            {
                return ValueTaskOfTMethod.MakeGenericMethod(returnType.GetGenericArguments())
                    .CreateDelegate<Func<IInvocation, Task>>();
            }

            return static _ => null;
        }

        /// <summary>
        /// Gets the task of the caller of a pending task.
        /// </summary>
        /// <param name="task">The task of the method.</param>
        /// <param name="pending">The pending call.</param>
        /// <typeparam name="T">The type of the result.</typeparam>
        /// <returns>The task of the caller.</returns>
        public static object WrapTaskOfT<T>(Task task, Pending pending) => pending.AwaitAsync((Task<T>)task);

        /// <summary>
        /// Gets the value task of the caller of a pending task.
        /// </summary>
        /// <param name="task">The task of the method.</param>
        /// <param name="pending">The pending call.</param>
        /// <typeparam name="T">The type of the result.</typeparam>
        /// <returns>The value task of the caller.</returns>
        public static object WrapValueTaskOfT<T>(Task task, Pending pending) =>
            new ValueTask<T>(pending.AwaitAsync((Task<T>)task));

        /// <summary>
        /// Whether a type is a constructed generic type.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <param name="definition">The generic type definition.</param>
        /// <returns><see langword="true"/> when the type is of the definition.</returns>
        private static bool IsGeneric(Type type, Type definition) =>
            type.IsGenericType && type.GetGenericTypeDefinition() == definition;

        /// <summary>
        /// Gets how to wrap the pending task of a return type.
        /// </summary>
        /// <param name="returnType">The return type.</param>
        /// <returns>The function that returns the value of the caller.</returns>
        private static Func<Task, Pending, object> WrapOf(Type returnType)
        {
            if (IsGeneric(returnType, typeof(Task<>)))
            {
                return WrapTaskOfTMethod.MakeGenericMethod(returnType.GetGenericArguments())
                    .CreateDelegate<Func<Task, Pending, object>>();
            }

            if (IsGeneric(returnType, typeof(ValueTask<>)))
            {
                return WrapValueTaskOfTMethod.MakeGenericMethod(returnType.GetGenericArguments())
                    .CreateDelegate<Func<Task, Pending, object>>();
            }

            if (returnType == typeof(ValueTask))
            {
                return static (task, pending) => new ValueTask(pending.AwaitAsync(task));
            }

            return static (task, pending) => pending.AwaitAsync(task);
        }

        /// <summary>
        /// Gets the task of a pending or failed <see cref="ValueTask"/>, which is replaced by one of the task (a
        /// value task can only be awaited once).
        /// </summary>
        /// <param name="invocation">The invocation.</param>
        /// <returns>The task, a completed task when the value task succeeded.</returns>
        private static Task ValueTask(IInvocation invocation)
        {
            var valueTask = (ValueTask)invocation.ReturnValue;

            if (valueTask.IsCompletedSuccessfully)
            {
                return Task.CompletedTask;
            }

            var task = valueTask.AsTask();
            invocation.ReturnValue = new ValueTask(task);

            return task;
        }

        /// <summary>
        /// Gets the task of a pending or failed <see cref="ValueTask{TResult}"/>.
        /// </summary>
        /// <typeparam name="T">The type of the result.</typeparam>
        /// <param name="invocation">The invocation.</param>
        /// <returns>The task, a completed task when the value task succeeded.</returns>
        public static Task ValueTaskOfT<T>(IInvocation invocation)
        {
            var valueTask = (ValueTask<T>)invocation.ReturnValue;

            if (valueTask.IsCompletedSuccessfully)
            {
                return Task.CompletedTask;
            }

            var task = valueTask.AsTask();
            invocation.ReturnValue = new ValueTask<T>(task);

            return task;
        }
    }
}
