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

using System.Collections.Generic;

using SpinYaff.Types.Constants;

/// <summary>
/// The kind of an expected failure of a service call, so a page can choose between
/// showing a message, redirecting to the info page or to the access denied page.
/// </summary>
public enum ServiceFailure
{
    /// <summary>
    /// The call succeeded.
    /// </summary>
    None,

    /// <summary>
    /// A validation rule failed (the page shows the error and stays).
    /// </summary>
    Validation,

    /// <summary>
    /// The item does not exist, or the actor may not see it.
    /// </summary>
    NotFound,

    /// <summary>
    /// The actor is not allowed to do this.
    /// </summary>
    AccessDenied
}

/// <summary>
/// An expected rule failure of a service call. It carries a localization key (page + tag + format args),
/// not text, so every caller shows it in its own language.
/// </summary>
/// <param name="Page">The localization page (null: <paramref name="Tag"/> is a text that is not localized).</param>
/// <param name="Tag">The localization tag.</param>
/// <param name="Args">The format arguments of the text.</param>
/// <param name="Field">The input field the error belongs to (for <c>ModelState</c>), or <c>null</c>.</param>
public record ServiceError(string Page, string Tag, object[] Args, string Field = null);

/// <summary>
/// The result of a service call. Exceptions stay exceptions (unexpected failures),
/// this is only for expected rule failures.
/// </summary>
public class ServiceResult
{
    /// <summary>
    /// The result of every successful call without value.
    /// </summary>
    private static readonly ServiceResult Success = new(ServiceFailure.None, [], MessageTypes.success);

    /// <summary>
    /// Initializes a new instance of the <see cref="ServiceResult"/> class.
    /// </summary>
    /// <param name="failure">The failure kind.</param>
    /// <param name="errors">The errors.</param>
    /// <param name="severity">The severity of the errors.</param>
    protected ServiceResult(ServiceFailure failure, IReadOnlyList<ServiceError> errors, MessageTypes severity)
    {
        this.Failure = failure;
        this.Errors = errors;
        this.Severity = severity;
    }

    /// <summary>
    /// Gets a value indicating whether the call succeeded.
    /// </summary>
    public bool Succeeded => this.Failure == ServiceFailure.None;

    /// <summary>
    /// Gets the kind of failure (<see cref="ServiceFailure.None"/> when the call succeeded).
    /// </summary>
    public ServiceFailure Failure { get; }

    /// <summary>
    /// Gets the errors (empty when the call succeeded).
    /// </summary>
    public IReadOnlyList<ServiceError> Errors { get; }

    /// <summary>
    /// Gets the first error, or <c>null</c>.
    /// </summary>
    public ServiceError Error => this.Errors.Count > 0 ? this.Errors[0] : null;

    /// <summary>
    /// Gets the message type the page uses to show the errors (warning by default).
    /// </summary>
    public MessageTypes Severity { get; }

    /// <summary>
    /// A successful result.
    /// </summary>
    /// <returns>The result.</returns>
    public static ServiceResult Ok()
    {
        return Success;
    }

    /// <summary>
    /// A successful result with a value.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns>The result.</returns>
    public static ServiceResult<T> Ok<T>(T value)
    {
        return new ServiceResult<T>(value, ServiceFailure.None, [], MessageTypes.success);
    }

    /// <summary>
    /// A failed validation with the text of the localization page and tag.
    /// </summary>
    /// <param name="page">The localization page.</param>
    /// <param name="tag">The localization tag.</param>
    /// <param name="args">The format arguments of the text.</param>
    /// <returns>The result.</returns>
    public static ServiceResult Fail(string page, string tag, params object[] args)
    {
        return Fail(new ServiceError(page, tag, args));
    }

    /// <summary>
    /// A failed call.
    /// </summary>
    /// <param name="error">The error.</param>
    /// <param name="severity">The message type the page uses to show it.</param>
    /// <param name="failure">The failure kind.</param>
    /// <returns>The result.</returns>
    public static ServiceResult Fail(
        ServiceError error,
        MessageTypes severity = MessageTypes.warning,
        ServiceFailure failure = ServiceFailure.Validation)
    {
        ArgumentNullException.ThrowIfNull(error);

        return new ServiceResult(failure, [error], severity);
    }

    /// <summary>
    /// The item does not exist, or the actor may not see it (the text of the "invalid" info page).
    /// </summary>
    /// <returns>The result.</returns>
    public static ServiceResult NotFound()
    {
        return Fail(new ServiceError("INFO", "INVALID", []), MessageTypes.danger, ServiceFailure.NotFound);
    }

    /// <summary>
    /// The actor is not allowed to do this (the text of the "access denied" info page).
    /// </summary>
    /// <returns>The result.</returns>
    public static ServiceResult AccessDenied()
    {
        return Fail(new ServiceError("INFO", "ACCESSDENIED", []), MessageTypes.danger, ServiceFailure.AccessDenied);
    }

    /// <summary>
    /// A failed call with a text that is not localized by the forum (e.g. the error of ASP.NET Identity).
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="severity">The message type the page uses to show it.</param>
    /// <returns>The result.</returns>
    public static ServiceResult FailText(string text, MessageTypes severity = MessageTypes.danger)
    {
        return Fail(new ServiceError(null, text, []), severity);
    }
}

/// <summary>
/// The result of a service call that returns a value.
/// </summary>
/// <typeparam name="T">The type of the value.</typeparam>
public class ServiceResult<T> : ServiceResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ServiceResult{T}"/> class.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="failure">The failure kind.</param>
    /// <param name="errors">The errors.</param>
    /// <param name="severity">The severity of the errors.</param>
    internal ServiceResult(T value, ServiceFailure failure, IReadOnlyList<ServiceError> errors, MessageTypes severity)
        : base(failure, errors, severity)
    {
        this.Value = value;
    }

    /// <summary>
    /// Gets the value (<c>default</c> when the call failed).
    /// </summary>
    public T Value { get; }

    /// <summary>
    /// Converts a failed result without value into a failed result of this type.
    /// </summary>
    /// <param name="result">The failed result.</param>
    /// <returns>The result.</returns>
    public static ServiceResult<T> From(ServiceResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.Succeeded)
        {
            throw new ArgumentException("Only a failed result can be converted.", nameof(result));
        }

        return new ServiceResult<T>(default, result.Failure, result.Errors, result.Severity);
    }
}
