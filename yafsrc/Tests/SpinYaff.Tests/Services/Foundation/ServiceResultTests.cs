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

namespace SpinYaff.Tests.Services.Foundation;

using SpinYaff.Core.Services.Actors;
using SpinYaff.Tests.TestInfrastructure;
using SpinYaff.Types.Constants;
using SpinYaff.Types.Objects;

/// <summary>
/// <see cref="ServiceResult"/>, its error texts and the board-wide permission check of an actor.
/// </summary>
[TestFixture]
public class ServiceResultTests
{
    [Test]
    public void Ok_Succeeds_Without_Errors()
    {
        var result = ServiceResult.Ok();

        result.Succeeded.Should().BeTrue();
        result.Failure.Should().Be(ServiceFailure.None);
        result.Errors.Should().BeEmpty();
        result.Error.Should().BeNull();
    }

    [Test]
    public void Ok_With_Value_Carries_The_Value()
    {
        var result = ServiceResult.Ok(42);

        result.Succeeded.Should().BeTrue();
        result.Value.Should().Be(42);
    }

    [Test]
    public void Fail_Is_A_Validation_Warning_With_The_Localization_Key()
    {
        var result = ServiceResult.Fail("POSTMESSAGE", "NEED_SUBJECT", 1, "x");

        result.Succeeded.Should().BeFalse();
        result.Failure.Should().Be(ServiceFailure.Validation);
        result.Severity.Should().Be(MessageTypes.warning);
        result.Error.Page.Should().Be("POSTMESSAGE");
        result.Error.Tag.Should().Be("NEED_SUBJECT");
        result.Error.Args.Should().Equal(1, "x");
        result.Error.Field.Should().BeNull();
    }

    [Test]
    public void Fail_With_Error_Keeps_Severity_And_Field()
    {
        var result = ServiceResult.Fail(new ServiceError("A", "B", [], "Subject"), MessageTypes.danger);

        result.Severity.Should().Be(MessageTypes.danger);
        result.Error.Field.Should().Be("Subject");
    }

    [Test]
    public void NotFound_And_AccessDenied_Use_The_Info_Page_Texts()
    {
        var notFound = ServiceResult.NotFound();
        var accessDenied = ServiceResult.AccessDenied();

        notFound.Failure.Should().Be(ServiceFailure.NotFound);
        notFound.Error.Should().BeEquivalentTo(new { Page = "INFO", Tag = "INVALID" });

        accessDenied.Failure.Should().Be(ServiceFailure.AccessDenied);
        accessDenied.Error.Should().BeEquivalentTo(new { Page = "INFO", Tag = "ACCESSDENIED" });
    }

    [Test]
    public void From_Converts_A_Failure_To_A_Result_With_Value()
    {
        var result = ServiceResult<int>.From(ServiceResult.AccessDenied());

        result.Failure.Should().Be(ServiceFailure.AccessDenied);
        result.Value.Should().Be(0);

        FluentActions.Invoking(() => ServiceResult<int>.From(ServiceResult.Ok())).Should()
            .Throw<ArgumentException>();
    }

    [Test]
    public void GetErrorText_Formats_The_Localized_Text()
    {
        var localization = new FakeLocalization().Add("REPORTPOST", "REPORTTEXT_TOOLONG", "At most {0} characters");

        localization.GetErrorText(new ServiceError("REPORTPOST", "REPORTTEXT_TOOLONG", [128]))
            .Should().Be("At most 128 characters");
    }

    [Test]
    public void GetErrorText_Without_Args_Returns_The_Text_Unformatted()
    {
        var localization = new FakeLocalization().Add("INFO", "INVALID", "Invalid {braces}");

        localization.GetErrorText(new ServiceError("INFO", "INVALID", [])).Should().Be("Invalid {braces}");
    }

    [Test]
    public void GetErrorText_Shows_A_Placeholder_For_Missing_Args_Like_GetTextFormatted()
    {
        var localization = new FakeLocalization().Add("A", "B", "{0} and {1}");

        localization.GetErrorText(new ServiceError("A", "B", ["x"]))
            .Should().Be("x and [INVALID: A.B -- EMPTY PARAM #1]");
    }

    [TestCase(ViewPermissions.Everyone, true, false, true)]
    [TestCase(ViewPermissions.RegisteredUsers, true, false, false)]
    [TestCase(ViewPermissions.RegisteredUsers, false, false, true)]
    [TestCase(ViewPermissions.Nobody, false, false, false)]
    [TestCase(ViewPermissions.Nobody, false, true, true)]
    public void HasViewPermission_Matches_IPermissions_Check(
        ViewPermissions permission,
        bool isGuest,
        bool isAdmin,
        bool expected)
    {
        var actor = new ForumActor { IsGuest = isGuest, IsAdmin = isAdmin };

        actor.HasViewPermission(permission).Should().Be(expected);
    }
}
