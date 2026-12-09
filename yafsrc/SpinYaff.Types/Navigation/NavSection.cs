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

namespace SpinYaff.Types.Navigation;

/// <summary>
/// A section (sub menu) of a menu, e.g. "Settings" of the admin menu. It is shown when it has an entry the user can
/// see, and active when one of its entries is.
/// </summary>
/// <param name="Menu">The menu.</param>
/// <param name="Key">The key, the <see cref="NavItem.Section"/> of its entries.</param>
/// <param name="Order">The order in the menu (among the entries of the menu itself).</param>
/// <param name="TextPage">The localization page of the text.</param>
/// <param name="TextTag">The localization tag of the text.</param>
/// <param name="Icon">The Font Awesome icon (without <c>fa-</c>).</param>
public sealed record NavSection(NavMenu Menu, string Key, int Order, string TextPage, string TextTag, string Icon);
