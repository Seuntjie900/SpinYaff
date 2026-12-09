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

namespace SpinYaff.Tests.Services;

using SpinYaff.Core.BBCode;
using SpinYaff.Web.BBCodes;

/// <summary>
/// The module classes of custom BBCodes from before the SpinYaff rename (YAF.*) are mapped to the new names.
/// </summary>
[TestFixture]
public class LegacyBBCodeModuleNamesTests
{
    [TestCase("YAF.Web.BBCodes.SpoilerBBCodeModule, YAF.Web", "SpinYaff.Web.BBCodes.SpoilerBBCodeModule, SpinYaff.Web")]
    [TestCase("YAF.Web.BBCodes.Attach,YAF.Web", "SpinYaff.Web.BBCodes.Attach, SpinYaff.Web")]
    [TestCase(
        "YAF.Web.BBCodes.AlbumImage, YAF.Web, Version=4.1.1.0, Culture=neutral, PublicKeyToken=null",
        "SpinYaff.Web.BBCodes.AlbumImage, SpinYaff.Web")]
    [TestCase("YAF.Core.BBCode.Custom, YAF.Core", "SpinYaff.Core.BBCode.Custom, SpinYaff.Core")]
    [Description("A module of the forum's own assemblies is mapped to its new name")]
    public void Maps_Forum_Module_Test(string legacy, string expected)
    {
        LegacyBBCodeModuleNames.Map(legacy).Should().Be(expected);
    }

    [TestCase("SpinYaff.Web.BBCodes.SpoilerBBCodeModule, SpinYaff.Web")]
    [TestCase("Acme.BBCodes.Shout, Acme")]
    [TestCase("YAF.Extras.BBCodes.Shout, YAF.Extras")]
    [TestCase("Acme.BBCodes.Shout, YAF.Web")]
    [TestCase("YAF.Web.BBCodes.SpoilerBBCodeModule")]
    [TestCase("")]
    [TestCase(null)]
    [Description("Current names, modules of extensions and names without an assembly are left as they are")]
    public void Keeps_Other_Names_Test(string moduleClass)
    {
        LegacyBBCodeModuleNames.Map(moduleClass).Should().Be(moduleClass);
    }

    [Test]
    [Description("The mapped names of the default BBCodes (BBCodeExtensions.xml of 4.x) are found")]
    public void Mapped_Name_Is_Found_Test()
    {
        Type.GetType(LegacyBBCodeModuleNames.Map("YAF.Web.BBCodes.SpoilerBBCodeModule, YAF.Web"))
            .Should().Be(typeof(SpoilerBBCodeModule));
        Type.GetType(LegacyBBCodeModuleNames.Map("YAF.Web.BBCodes.HideReplyThanksModule, YAF.Web"))
            .Should().Be(typeof(HideReplyThanksModule));
    }
}
