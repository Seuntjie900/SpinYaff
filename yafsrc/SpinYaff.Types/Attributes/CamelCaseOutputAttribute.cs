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

using System.ComponentModel;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Formatters;

using SpinYaff.Types.Objects;

namespace SpinYaff.Types.Attributes;

/// <summary>
/// Writes the object results of an api controller (or action) as camel case JSON (System.Text.Json,
/// <see cref="JsonDefaults.CamelCase"/>): the property names and the dictionary keys in camel case and the
/// values that are not set as null, which the scripts of the forum read.
/// Implements the <see cref="ActionFilterAttribute" />
/// </summary>
/// <seealso cref="ActionFilterAttribute" />
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
[EditorBrowsable(EditorBrowsableState.Never)]
public class CamelCaseOutputAttribute : ActionFilterAttribute
{
    /// <summary>
    /// The formatter of the results (it is thread-safe, the options are read-only).
    /// </summary>
    private static readonly SystemTextJsonOutputFormatter Formatter = new(JsonDefaults.CamelCase);

    /// <summary>
    /// Called when [result executing].
    /// </summary>
    /// <param name="context">The context.</param>
    /// <inheritdoc />
    public override void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is ObjectResult objectResult)
        {
            objectResult.Formatters.Add(Formatter);
        }

        base.OnResultExecuting(context);
    }
}
