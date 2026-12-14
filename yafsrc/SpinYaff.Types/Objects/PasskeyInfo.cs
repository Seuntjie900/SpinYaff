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

namespace SpinYaff.Types.Objects;

using System;

/// <summary>
/// A passkey of a member, as the card Passkeys of Edit Settings shows it (no key data).
/// </summary>
/// <param name="ID">The passkey.</param>
/// <param name="Name">The name the member gave it.</param>
/// <param name="Created">When it was added (UTC).</param>
/// <param name="LastUsed">When it was last used to sign in (UTC), or <c>null</c>.</param>
public record PasskeyInfo(int ID, string Name, DateTime Created, DateTime? LastUsed);
