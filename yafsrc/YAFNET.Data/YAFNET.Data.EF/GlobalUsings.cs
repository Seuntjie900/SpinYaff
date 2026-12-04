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

// the usings of YAFNET.Core that the stores use, without ServiceStack.OrmLite: an OrmLite call does not compile here
global using System;
global using System.Globalization;
global using System.Linq;

global using YAF.Configuration;
global using YAF.Core.Context;
global using YAF.Core.Extensions;
global using Microsoft.AspNetCore.Http;
global using YAF.Core.Helpers;
global using YAF.Core.Services;
global using YAF.Types.Constants;
global using YAF.Types.EventProxies;
global using YAF.Types.Extensions;
global using YAF.Types.Flags;
global using YAF.Types.Interfaces;
global using YAF.Types.Interfaces.Data;
global using YAF.Types.Interfaces.Events;
global using YAF.Types.Interfaces.Identity;
global using YAF.Types.Interfaces.Services;
