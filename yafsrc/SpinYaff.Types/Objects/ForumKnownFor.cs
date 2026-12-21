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

using SpinYaff.Types.Models;

/// <summary>
/// A forum a member is known for (upstream YAF.NET d5bdb7e518): the accepted answers and reactions of the member in the
/// forum, and whether the member is one of the experts of the forum.
/// </summary>
/// <param name="Forum">The forum.</param>
/// <param name="Expertise">The accepted answers and reactions of the member in the forum.</param>
/// <param name="IsExpert">Whether the member is one of the experts of the forum.</param>
public record ForumKnownFor(Forum Forum, ForumExpertise Expertise, bool IsExpert);
