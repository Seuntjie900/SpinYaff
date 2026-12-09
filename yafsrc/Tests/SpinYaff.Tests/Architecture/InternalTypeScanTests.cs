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

namespace SpinYaff.Tests.Architecture;

using Autofac;
using Autofac.Core;

using SpinYaff.Core.Extensions;
using SpinYaff.Types.Attributes;

/// <summary>
/// The forum finds its services, modules and handlers by scanning assemblies. 20-13 step 4 makes classes that only
/// the forum uses <c>internal</c>, so the scans must find non-public classes too.
/// </summary>
[TestFixture]
public class InternalTypeScanTests
{
    [Test]
    public void ExportService_Scan_Finds_Internal_Classes()
    {
        var classes = new[] { typeof(InternalTypeScanTests).Assembly }.FindClassesWithAttribute<ExportServiceAttribute>()
            .ToList();

        classes.Should().Contain(typeof(InternalExportedService));
        classes.Should().NotContain(typeof(AbstractExportedService), "abstract classes are not registered");
    }

    [Test]
    public void Autofac_Assembly_Scan_Registers_Internal_Classes()
    {
        // the way GeneralModule registers rules, contributors, handlers and providers
        var builder = new ContainerBuilder();
        builder.RegisterAssemblyTypes(typeof(InternalTypeScanTests).Assembly).AssignableTo<IScanMarker>()
            .As<IScanMarker>();

        using var container = builder.Build();

        container.Resolve<IEnumerable<IScanMarker>>().Should().ContainSingle(m => m is InternalScanTarget);
    }

    [Test]
    public void Autofac_Module_Scan_Finds_Internal_Modules()
    {
        // the way BaseModule.RegisterBaseModules finds the modules
        var moduleFinder = new ContainerBuilder();
        moduleFinder.RegisterAssemblyTypes(typeof(InternalTypeScanTests).Assembly)
            .Where(t => typeof(InternalScanModule).IsAssignableFrom(t)).As<IModule>();

        using var container = moduleFinder.Build();

        container.Resolve<IEnumerable<IModule>>().Should().ContainSingle(m => m is InternalScanModule);
    }
}

/// <summary>
/// A marker of the scan test.
/// </summary>
public interface IScanMarker;

/// <summary>
/// An internal class found by the Autofac scan.
/// </summary>
internal sealed class InternalScanTarget : IScanMarker;

/// <summary>
/// An internal module found by the module scan.
/// </summary>
internal sealed class InternalScanModule : Module;

/// <summary>
/// An internal service with the export attribute (not registered by the forum: the test assembly is not scanned).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerDependency)]
internal sealed class InternalExportedService;

/// <summary>
/// An abstract class with the export attribute: never registered.
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerDependency)]
internal abstract class AbstractExportedService;
