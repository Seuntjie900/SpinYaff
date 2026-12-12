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

namespace SpinYaff.Core.Modules;

using System;
using System.Collections.Generic;
using System.Reflection;

using SpinYaff.Core.Telemetry;
using SpinYaff.Types.Attributes;

/// <summary>
/// The dynamic services module.
/// </summary>
internal class DynamicServicesModule : BaseModule
{
    /// <summary>
    /// The sort order.
    /// </summary>
    public override int SortOrder => 500;

    /// <summary>
    /// The load.
    /// </summary>
    /// <param name="builder">
    /// The container builder.
    /// </param>
    protected override void Load(ContainerBuilder builder)
    {
        // the activities of the service methods
        builder.RegisterType<ServiceActivityInterceptor>().AsSelf().SingleInstance();

        // external first...
        RegisterDynamicServices(builder, ExtensionAssemblies);

        // internal bindings next...
        RegisterDynamicServices(builder, [Assembly.GetExecutingAssembly()]);
    }

    /// <summary>
    /// The register dynamic services.
    /// </summary>
    /// <param name="builder">
    /// The builder.
    /// </param>
    /// <param name="assemblies">
    /// The assemblies.
    /// </param>
    private static void RegisterDynamicServices(ContainerBuilder builder, Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);

        var classes = assemblies.FindClassesWithAttribute<ExportServiceAttribute>();

        var exclude = new List<Type>
                          {
                              typeof(IDisposable), typeof(IHaveServiceLocator), typeof(IHaveLocalization)
                          };

        classes.ForEach(
            c =>
                {
                    var exportAttribute = c.GetAttribute<ExportServiceAttribute>();

                    if (exportAttribute == null)
                    {
                        return;
                    }

                    Type[] typesToRegister;

                    if (exportAttribute.RegisterSpecifiedTypes != null
                        && exportAttribute.RegisterSpecifiedTypes.Length != 0)
                    {
                        // only register types provided...
                        typesToRegister = exportAttribute.RegisterSpecifiedTypes;
                    }
                    else
                    {
                        // register all associated interfaces including inherited interfaces
                        typesToRegister = [.. c.GetInterfaces().Where(i => !exclude.Contains(i))];
                    }

                    // the services of the forum start an activity for each method call: a proxy of their interfaces
                    var traced = IsTracedService(c) && typesToRegister.All(t => t.IsInterface && t.IsVisible);

                    var built = traced ? builder.RegisterType(c) : builder.RegisterType(c).As(c);

                    built = exportAttribute.Named.IsSet()
                                ? typesToRegister.Aggregate(
                                    built,
                                    (current, regType) => current.Named(exportAttribute.Named, regType))
                                : typesToRegister.Aggregate(built, (current, regType) => current.As(regType));

                    if (traced)
                    {
                        built.WithServiceActivity(typesToRegister);
                    }

                    switch (exportAttribute.ServiceLifetimeScope)
                    {
                        case ServiceLifetimeScope.Singleton:
                            built.SingleInstance();
                            break;

                        case ServiceLifetimeScope.Transient:
                            built.ExternallyOwned();
                            break;

                        case ServiceLifetimeScope.OwnedByContainer:
                            built.OwnedByLifetimeScope();
                            break;

                        case ServiceLifetimeScope.InstancePerScope:
                            built.InstancePerLifetimeScope();
                            break;

                        case ServiceLifetimeScope.InstancePerDependency:
                            built.InstancePerDependency();
                            break;

                        case ServiceLifetimeScope.InstancePerContext:
                            built.InstancePerMatchingLifetimeScope(MatchingScopeLifetimeTags.RequestLifetimeScopeTag);
                            break;
                    }
                });
    }

    /// <summary>
    /// Whether the methods of a service start an activity: the services of the forum (SpinYaff.Core.Services), not
    /// the infrastructure marked with <see cref="NoServiceActivityAttribute"/>.
    /// </summary>
    /// <param name="type">The service class.</param>
    /// <returns><see langword="true"/> when its interfaces are proxied.</returns>
    internal static bool IsTracedService(Type type)
    {
        return type.Assembly == typeof(DynamicServicesModule).Assembly &&
               type.Namespace?.StartsWith("SpinYaff.Core.Services", StringComparison.Ordinal) == true &&
               !type.IsDefined(typeof(NoServiceActivityAttribute), false);
    }
}