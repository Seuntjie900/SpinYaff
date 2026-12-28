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

namespace SpinYaff.Core.Events;

using System;
using System.Collections.Generic;
using System.Threading;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Microsoft.Extensions.Logging;

using SpinYaff.Types.Attributes;

/// <summary>
/// Initializes the Application task manager.
/// </summary>
[ExportService(ServiceLifetimeScope.Singleton)]
internal class AppInitTaskManager : BaseTaskModuleManager, IHandleEvent<HttpContextInitEvent>, IHaveServiceLocator
{
    /// <summary>
    ///   The app instance.
    /// </summary>
    private HttpContext appInstance;

    /// <summary>
    /// Whether the tasks are stopped when the application stops, then no task starts again.
    /// </summary>
    private volatile bool stopped;

    /// <summary>
    /// Whether the tasks are stopped with the application.
    /// </summary>
    private int stopRegistered;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppInitTaskManager"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    /// <param name="logger">
    /// The logger.
    /// </param>
    public AppInitTaskManager(IServiceLocator serviceLocator, ILogger<AppInitTaskManager> logger)
    {
        this.ServiceLocator = serviceLocator;
        this.Logger = logger;
    }

    /// <summary>
    /// Gets or sets Logger.
    /// </summary>
    public ILogger Logger { get; set; }

    /// <summary>
    ///   Gets Order.
    /// </summary>
    public int Order => 5;

    /// <summary>
    /// Gets or sets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Only one request starts a task.
    /// </summary>
    private readonly System.Threading.Lock startLock = new();

    /// <summary>
    /// Start a non-running task (a finished task that was not cleaned up yet is replaced) -- will set the <see cref="HttpContext"/> instance.
    /// </summary>
    /// <param name="instanceName">
    /// Unique name of this task
    /// </param>
    /// <param name="startTask">
    /// Task to run
    /// </param>
    /// <returns>
    /// The <see cref="bool"/>.
    /// </returns>
    public override bool StartTask(string instanceName, Func<IBackgroundTask> startTask)
    {
        ArgumentNullException.ThrowIfNull(instanceName);
        ArgumentNullException.ThrowIfNull(startTask);

        if (this.appInstance == null || this.stopped)
        {
            return false;
        }

        lock (this.startLock)
        {
            // a finished task stays in the list until the clean up task removes it, it does not block a new one
            if (this.TryGetTask(instanceName, out var finished) && finished.IsRunning)
            {
                return false;
            }

            var task = startTask();

            this.Get<IInjectServices>().Inject(task);

            // added when it runs: the clean up task removes the tasks that are not running
            task.Run();
            this.TaskManager[instanceName] = task;

            finished?.Dispose();

            return true;
        }
    }

    /// <summary>
    /// The handle.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(HttpContextInitEvent @event)
    {
        this.appInstance = @event.HttpContext;

        // the tasks run with the services of this application, they stop with it
        if (Interlocked.Exchange(ref this.stopRegistered, 1) == 0)
        {
            @event.HttpContext.RequestServices?.GetService<IHostApplicationLifetime>()?.ApplicationStopping.Register(
                () =>
                    {
                        this.stopped = true;
                        this.StopAllTasks();
                    });
        }

        // create intermittent cleanup task...
        this.StartTask(nameof(CleanUpTask), () => new CleanUpTask { TaskManager = this });

        this.Get<IEnumerable<IStartTasks>>().ForEach(
            instance =>
                {
                    try
                    {
                        instance.Start(this);
                    }
                    catch (Exception ex)
                    {
                        this.Logger.Error(ex, $"Failed to start: {instance.GetType().Name}");
                    }
                });
    }
}