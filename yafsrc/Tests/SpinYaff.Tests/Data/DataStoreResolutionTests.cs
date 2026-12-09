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

namespace SpinYaff.Tests.Data;

using System.Threading.Tasks;

using SpinYaff.Core.Data;
using SpinYaff.Data.Legacy.Stores;
using SpinYaff.Core.Data.Stores;
using SpinYaff.Data.EF.Stores;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Interfaces;
using SpinYaff.Types.Interfaces.Data.Stores;
using SpinYaff.Types.Models;

/// <summary>
/// The data stores of the repositories (50-14): the EF stores, and the OrmLite stores of the legacy upgrade inside a
/// <see cref="DataEngineScope"/> (50-04).
/// </summary>
[TestFixture]
[NonParallelizable]
public class DataStoreResolutionTests
{
    [Test]
    public void The_Repository_Uses_The_EF_Stores()
    {
        using var board = new TestBoardContext(useDatabase: true);

        board.Current.GetRepository<Topic>().Stores.Get<ITopicStore>().Should().BeOfType<EfTopicStore>();
        board.Current.GetRepository<Topic>().Stores.Get<IKeyedEntityStore<Topic>>().Should()
            .BeOfType<EfKeyedEntityStore<Topic>>();

        // a store over the generic operations of the repository
        board.Current.GetRepository<Tag>().Stores.Get<ITagStore>().Should().BeOfType<TagStore>();
    }

    [Test]
    [Description("The legacy upgrade (50-04) runs on OrmLite")]
    public async Task A_Legacy_Scope_Uses_The_OrmLite_Stores()
    {
        using var board = new TestBoardContext(useDatabase: true);

        var repository = board.Current.GetRepository<Registry>();

        repository.Stores.Get<IRegistryStore>().Should().BeOfType<EfRegistryStore>();

        using (DataEngineScope.Use(DataEngines.OrmLite))
        {
            // the scope flows into the async calls
            await Task.Yield();

            DataEngineScope.Engine.Should().Be(DataEngines.OrmLite);
            repository.Stores.Get<IRegistryStore>().Should().BeOfType<OrmLiteRegistryStore>();
            repository.Stores.Get<IKeyedEntityStore<Registry>>().Should()
                .BeOfType<OrmLiteKeyedEntityStore<Registry>>();
        }

        DataEngineScope.Engine.Should().BeNull();
        repository.Stores.Get<IRegistryStore>().Should().BeOfType<EfRegistryStore>();
    }
}
