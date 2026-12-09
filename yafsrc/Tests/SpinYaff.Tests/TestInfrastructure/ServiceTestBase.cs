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

namespace SpinYaff.Tests.TestInfrastructure;

using Autofac;

using SpinYaff.Core.Services.Actors;
using SpinYaff.Types.Interfaces.Services;

/// <summary>
/// The base of the tests of the business services (<c>Tests/Services/&lt;Area&gt;</c>): a
/// <see cref="TestBoardContext"/> with a private SQLite database, a recording mail service,
/// a fake request, the real <see cref="IForumActorFactory"/> and the seeded <see cref="TestActors"/>.
/// </summary>
/// <remarks>
/// Register the service under test (and its dependencies) in <see cref="RegisterServices"/>.
/// The fake cache, search, event raiser and <see cref="ISendNotification"/> substitute of
/// <see cref="TestBoardContext"/> are registered as well.
/// </remarks>
[NonParallelizable]
public abstract class ServiceTestBase
{
    /// <summary>
    /// Gets the board context.
    /// </summary>
    protected TestBoardContext Board { get; private set; }

    /// <summary>
    /// Gets the test database.
    /// </summary>
    protected TestDatabase Database => this.Board.Database;

    /// <summary>
    /// Gets the mail service registered as <see cref="IMailService"/>.
    /// </summary>
    protected RecordingMailService Mail { get; private set; }

    /// <summary>
    /// Gets the request info registered as <see cref="IRequestInfo"/>.
    /// </summary>
    protected FakeRequestInfo RequestInfo { get; private set; }

    /// <summary>
    /// Gets the seeded actors.
    /// </summary>
    protected TestActors Actors { get; private set; }

    /// <summary>
    /// Creates the board context and seeds the actors.
    /// </summary>
    [SetUp]
    public void SetUpServiceTest()
    {
        this.Mail = new RecordingMailService();
        this.RequestInfo = new FakeRequestInfo();

        this.Board = new TestBoardContext(
            builder =>
            {
                builder.RegisterInstance(this.Mail).As<IMailService>();
                builder.RegisterInstance(this.RequestInfo).As<IRequestInfo>();
                builder.RegisterType<ForumActorFactory>().As<IForumActorFactory>().InstancePerLifetimeScope();

                this.RegisterServices(builder);
            },
            useDatabase: true);

        this.Actors = new TestActors(this.Database, this.Resolve<IForumActorFactory>());
    }

    /// <summary>
    /// Disposes the board context.
    /// </summary>
    [TearDown]
    public void TearDownServiceTest()
    {
        this.Board?.Dispose();
    }

    /// <summary>
    /// Registers the services under test.
    /// </summary>
    /// <param name="builder">The container builder.</param>
    protected abstract void RegisterServices(ContainerBuilder builder);

    /// <summary>
    /// Resolves a service from the test container.
    /// </summary>
    /// <typeparam name="T">The service type.</typeparam>
    /// <returns>The service.</returns>
    protected T Resolve<T>()
    {
        return this.Board.Resolve<T>();
    }
}
