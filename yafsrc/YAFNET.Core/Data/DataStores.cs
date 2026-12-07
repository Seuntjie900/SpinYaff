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

namespace YAF.Core.Data;

using System;

using Autofac.Core;

using YAF.Types.Interfaces.Data.Stores;

/// <summary>
/// A repository that hands out the data stores bound to it (50-01).
/// </summary>
internal interface IDataStoreHost
{
    /// <summary>
    /// Gets the data store <typeparamref name="TStore"/> bound to the repository.
    /// </summary>
    /// <typeparam name="TStore">The store interface.</typeparam>
    /// <returns>The store.</returns>
    TStore Get<TStore>()
        where TStore : class;
}

/// <summary>
/// The access from the repository extensions (the forwarders in <c>YAF.Core.Model</c>) to the data stores.
/// </summary>
internal static class RepositoryStoreExtensions
{
    /// <param name="repository">The repository.</param>
    /// <typeparam name="T">The entity type.</typeparam>
    extension<T>(IRepository<T> repository)
    {
        /// <summary>
        /// Gets the data stores of the repository: <c>repository.Stores.Get&lt;ITopicStore&gt;()</c>.
        /// </summary>
        public IDataStoreHost Stores =>
            repository as IDataStoreHost ?? throw new InvalidOperationException(
                $"The repository {repository.GetType().Name} has no data stores.");
    }
}

/// <summary>
/// Resolves a store of the configured data engine (50-05): the store registered with the key of the engine, the
/// OrmLite store when the engine has no such store.
/// </summary>
internal static class DataEngineStores
{
    /// <summary>
    /// The engine of <typeparamref name="TStore"/>: the engine of a <see cref="DataEngineScope"/>, otherwise the
    /// engine of the configuration.
    /// </summary>
    /// <typeparam name="TStore">The store interface.</typeparam>
    /// <param name="context">The component context.</param>
    /// <returns>The engine (<see cref="DataEngines"/>).</returns>
    public static string EngineOf<TStore>(IComponentContext context)
        where TStore : class
    {
        return DataEngineScope.Engine ?? (context.TryResolve<IDataEngineSelector>(out var selector)
                                              ? selector.EngineOf(typeof(TStore))
                                              : DataEngines.OrmLite);
    }

    /// <summary>
    /// Resolves the store of the engine of <typeparamref name="TStore"/>.
    /// </summary>
    /// <typeparam name="TStore">The store interface.</typeparam>
    /// <param name="context">The component context.</param>
    /// <param name="parameters">The parameters of the store.</param>
    /// <returns>The store.</returns>
    public static TStore Resolve<TStore>(IComponentContext context, params Parameter[] parameters)
        where TStore : class
    {
        var engine = EngineOf<TStore>(context);

        return engine != DataEngines.OrmLite && context.IsRegisteredWithKey<TStore>(engine)
                   ? context.ResolveKeyed<TStore>(engine, parameters)
                   : context.Resolve<TStore>(parameters);
    }
}

/// <summary>
/// The registration of the data stores (50-01).
/// </summary>
internal static class DataStoreRegistration
{
    /// <summary>
    /// Registers the OrmLite data stores: each <c>YAF.Core.Data.OrmLite.OrmLite*Store</c> as its store interfaces.
    /// A store is bound to the repository it is resolved for, so it is created per dependency.
    /// </summary>
    /// <param name="builder">The container builder.</param>
    public static void RegisterStores(ContainerBuilder builder)
    {
        builder.RegisterAssemblyTypes(typeof(DataStoreRegistration).Assembly)
            .Where(
                t => t.Namespace == "YAF.Core.Data.OrmLite" && t.Name.StartsWith("OrmLite", StringComparison.Ordinal) &&
                     t.Name.EndsWith("Store", StringComparison.Ordinal) && !t.IsAbstract && !t.IsGenericTypeDefinition)
            .AsImplementedInterfaces().InstancePerDependency();

        builder.RegisterGeneric(typeof(OrmLite.OrmLiteEntityStore<>)).As(typeof(IEntityStore<>)).InstancePerDependency();
        builder.RegisterGeneric(typeof(OrmLite.OrmLiteKeyedEntityStore<>)).As(typeof(IKeyedEntityStore<>))
            .InstancePerDependency();
    }
}
