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

using Autofac.Builder;

using Castle.DynamicProxy;

/// <summary>
/// The proxies of the services: each call of a method of the service interfaces goes through the
/// <see cref="ServiceActivityInterceptor"/>.
/// </summary>
internal static class ServiceActivityProxy
{
    /// <summary>
    /// The proxy generator (it caches the proxy types).
    /// </summary>
    private static readonly ProxyGenerator Generator = new();

    /// <summary>
    /// Replaces the instances of a registration with a proxy of its interfaces that starts an activity for each
    /// method call. The registration (of a type, <c>RegisterType(Type)</c>) must have only these (public) interfaces as its
    /// services.
    /// </summary>
    /// <param name="registration">The registration.</param>
    /// <param name="interfaces">The interfaces of the services.</param>
    /// <typeparam name="TActivatorData">The activator data.</typeparam>
    /// <typeparam name="TStyle">The registration style.</typeparam>
    /// <returns>The registration.</returns>
    public static IRegistrationBuilder<object, TActivatorData, TStyle> WithServiceActivity<TActivatorData, TStyle>(
        this IRegistrationBuilder<object, TActivatorData, TStyle> registration,
        params Type[] interfaces)
    {
        ArgumentOutOfRangeException.ThrowIfZero(interfaces.Length);

        return registration.OnActivating(
            e => e.ReplaceInstance(
                Generator.CreateInterfaceProxyWithTarget(
                    interfaces[0],
                    interfaces[1..],
                    e.Instance,
                    e.Context.Resolve<ServiceActivityInterceptor>())));
    }
}
