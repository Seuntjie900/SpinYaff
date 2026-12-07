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


namespace YAF.Data.EF.Infrastructure;

using System;

using Autofac;
using Autofac.Core;

using YAF.Core.Data;
using YAF.Types.Interfaces.Data.Stores;

/// <summary>
/// The EF data layer (50-05): the context factory, and the EF stores of <c>YAF.Data.EF.Stores</c>, registered with
/// the key <see cref="DataEngines.EF"/> as their store interfaces. The repositories pick them when the configuration
/// selects the EF engine (<see cref="DataEngineSelector"/>). The EF providers (<see cref="IYafDbProvider"/>) are
/// registered by the modules of their assemblies.
/// </summary>
internal class EfDataModule : Module
{
    /// <inheritdoc />
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterType<YafDbContextFactory>().As<IYafDbContextFactory>().SingleInstance();

        builder.RegisterAssemblyTypes(typeof(EfDataModule).Assembly)
            .Where(
                t => t.Namespace == "YAF.Data.EF.Stores" && t.Name.StartsWith("Ef", StringComparison.Ordinal) &&
                     t.Name.EndsWith("Store", StringComparison.Ordinal) && !t.IsAbstract && !t.IsGenericTypeDefinition)
            .As(t => Array.ConvertAll(t.GetInterfaces(), i => (Service)new KeyedService(DataEngines.EF, i)))
            .InstancePerDependency();

        // the generic operations (50-06)
        builder.RegisterGeneric(typeof(Stores.EfEntityStore<>)).Keyed(DataEngines.EF, typeof(IEntityStore<>))
            .InstancePerDependency();
        builder.RegisterGeneric(typeof(Stores.EfKeyedEntityStore<>)).Keyed(DataEngines.EF, typeof(IKeyedEntityStore<>))
            .InstancePerDependency();
    }
}
