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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */


namespace YAF.Tests.Data;

using Autofac;

using Microsoft.Extensions.Configuration;

using NSubstitute;

using YAF.Core.Data;
using YAF.Types.Interfaces;
using YAF.Core.Data.OrmLite;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces.Data.Stores;
using YAF.Types.Models;

/// <summary>
/// The engine switch of the data stores (50-05): the configuration selects the engine per store, a store without an
/// implementation of the engine uses OrmLite.
/// </summary>
[TestFixture]
[NonParallelizable]
public class DataEngineSelectorTests
{
    [Test]
    public void OrmLite_Is_The_Default()
    {
        var selector = new DataEngineSelector(Configuration());

        selector.EngineOf(typeof(ITopicStore)).Should().Be(DataEngines.OrmLite);
        selector.EngineOf(typeof(IKeyedEntityStore<Topic>)).Should().Be(DataEngines.OrmLite);
    }

    [Test]
    public void The_Engine_Applies_To_Every_Store()
    {
        var selector = new DataEngineSelector(Configuration(("Data:Engine", "ef")));

        selector.EngineOf(typeof(ITopicStore)).Should().Be(DataEngines.EF);
        selector.EngineOf(typeof(IKeyedEntityStore<Topic>)).Should().Be(DataEngines.EF);
    }

    [Test]
    public void A_Store_Has_Its_Own_Engine()
    {
        var selector = new DataEngineSelector(
            Configuration(("Data:Engine", "EF"), ("Data:Stores:ITopicStore", "OrmLite"), ("Data:Stores:IEntityStore", "EF")));

        selector.EngineOf(typeof(ITopicStore)).Should().Be(DataEngines.OrmLite);
        selector.EngineOf(typeof(IMessageStore)).Should().Be(DataEngines.EF);
        selector.EngineOf(typeof(IEntityStore<Topic>)).Should().Be(DataEngines.EF);

        new DataEngineSelector(Configuration(("Data:Stores:ITopicStore", "EF"))).EngineOf(typeof(IMessageStore))
            .Should().Be(DataEngines.OrmLite);
    }

    [Test]
    public void The_Repository_Uses_The_Store_Of_The_Engine_Or_OrmLite()
    {
        var efRegistryStore = Substitute.For<IRegistryStore>();

        using var board = new TestBoardContext(
            builder =>
            {
                builder.RegisterInstance(new DataEngineSelector(Configuration(("Data:Engine", "EF"))))
                    .As<IDataEngineSelector>();
                builder.RegisterInstance(efRegistryStore).Keyed<IRegistryStore>(DataEngines.EF);
            },
            useDatabase: true);

        board.Current.GetRepository<Registry>().Stores.Get<IRegistryStore>().Should().BeSameAs(efRegistryStore);

        // no EF store: OrmLite
        board.Current.GetRepository<Topic>().Stores.Get<ITopicStore>().Should().BeOfType<OrmLiteTopicStore>();
    }

    private static IConfiguration Configuration(params (string Key, string Value)[] values)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string>(v.Key, v.Value)))
            .Build();
    }
}
