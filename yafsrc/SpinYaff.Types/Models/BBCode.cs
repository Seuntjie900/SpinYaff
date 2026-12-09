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

namespace SpinYaff.Types.Models;

/// <summary>
/// A class which represents the BBCode table.
/// </summary>
[Serializable]
public class BBCode : IEntity, IHaveBoardID, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the board id.
    /// </summary>
    public int BoardID { get; set; }

    /// <summary>
    /// Gets or sets the name.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the description.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the on click JS.
    /// </summary>
    public string OnClickJS { get; set; }

    /// <summary>
    /// Gets or sets the display JS.
    /// </summary>
    public string DisplayJS { get; set; }

    /// <summary>
    /// Gets or sets the edit JS.
    /// </summary>
    public string EditJS { get; set; }

    /// <summary>
    /// Gets or sets the display CSS.
    /// </summary>
    public string DisplayCSS { get; set; }

    /// <summary>
    /// Gets or sets the search regex.
    /// </summary>
    public string SearchRegex { get; set; }

    /// <summary>
    /// Gets or sets the replace regex.
    /// </summary>
    public string ReplaceRegex { get; set; }

    /// <summary>
    /// Gets or sets the variables.
    /// </summary>
    public string Variables { get; set; }

    /// <summary>
    /// Gets or sets the use module.
    /// </summary>
    public bool? UseModule { get; set; }

    /// <summary>
    /// Gets or sets the use toolbar.
    /// </summary>
    public bool? UseToolbar { get; set; }

    /// <summary>
    /// Gets or sets the module class.
    /// </summary>
    public string ModuleClass { get; set; }

    /// <summary>
    /// Gets or sets the exec order.
    /// </summary>
    public int ExecOrder { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this <see cref="BBCode"/> is selected.
    /// </summary>
    /// <value><c>true</c> if selected; otherwise, <c>false</c>.</value>
    public bool Selected { get; set; }

    /// <summary>
    /// Check if x is equal to y.
    /// </summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <returns>Returns if x is equal to y</returns>
    public static bool Equals(BBCode x, BBCode y)
    {
        return x.Name == y.Name &&
               x.Description == y.Description &&
               x.OnClickJS == y.OnClickJS &&
               x.DisplayJS == y.DisplayJS &&
               x.EditJS == y.EditJS &&
               x.DisplayCSS == y.DisplayCSS &&
               x.SearchRegex == y.SearchRegex &&
               x.ReplaceRegex == y.ReplaceRegex &&
               x.Variables == y.Variables &&
               x.UseModule == y.UseModule &&
               x.UseToolbar == y.UseToolbar &&
               x.ModuleClass == y.ModuleClass &&
               x.ExecOrder == y.ExecOrder;
    }
}