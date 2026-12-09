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

namespace SpinYaff.Types.EventProxies;

using SpinYaff.Types.Interfaces.Events;

/// <summary>
/// A new account was created (by the user or an admin), raised by the account service.
/// </summary>
/// <param name="UserId">The forum user id.</param>
public record UserRegisteredEvent(int UserId) : IAmEvent;

/// <summary>
/// A new account was approved by its verification link, raised by the account service.
/// </summary>
/// <param name="UserId">The forum user id.</param>
public record UserApprovedEvent(int UserId) : IAmEvent;

/// <summary>
/// A user signed in with the password or the two factor code, raised by the account service.
/// </summary>
/// <param name="UserName">The user name (the forum user id is not known before the next request).</param>
public record UserSignedInEvent(string UserName) : IAmEvent;

/// <summary>
/// A user deleted the own account, raised by the account service.
/// </summary>
/// <param name="UserId">The forum user id.</param>
public record UserDeletedEvent(int UserId) : IAmEvent;
