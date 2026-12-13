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

namespace SpinYaff.Types.Interfaces.Services;

using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;

/// <summary>
/// The FormatMessage Interface
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface IFormatMessage
{
    /// <summary>
    /// The method to detect a forbidden BBCode tag from delimited by 'delimiter' list
    ///   'stringToMatch'
    /// </summary>
    /// <param name="stringToClear">
    /// Input string
    /// </param>
    /// <param name="stringToMatch">
    /// String with delimiter
    /// </param>
    /// <param name="delimiter">
    /// The delimiter
    /// </param>
    /// <returns>
    /// The forbidden BB codes in lower case, comma separated (list items count as LIST), or an empty string
    /// </returns>
    string BBCodeForbiddenDetector(string stringToClear, string stringToMatch, char delimiter);

    /// <summary>
    /// Format message with all bb codes as an asynchronous operation.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="messageId">The message identifier.</param>
    /// <param name="messageAuthorUserId">The message author user identifier.</param>
    /// <param name="targetBlankOverride">if set to <c>true</c> [target blank override].</param>
    /// <param name="messageLastEdited">The message last edited.</param>
    /// <param name="messageFlags">The flags of the message, a message of the html editor of older versions is converted.</param>
    /// <returns>A Task&lt;System.String&gt; representing the asynchronous operation.</returns>
    Task<string> FormatMessageWithAllBBCodesAsync(string message,
        int messageId,
        int? messageAuthorUserId = null,
        bool? targetBlankOverride = false,
        DateTime? messageLastEdited = null,
        MessageFlags messageFlags = null);

    /// <summary>
    /// Formats a signature for the display; all places that show a signature (below the posts of a topic, the
    /// signature previews) use this method, so a signature looks the same everywhere. The signature is formatted like
    /// a message (see <see cref="FormatMessageWithAllBBCodesAsync"/>): the text is HTML encoded (e.g. <c>1 &lt; 2</c>
    /// is shown as typed, HTML tags as text), the BB codes, the bad words and the emoji short names are converted.
    /// </summary>
    /// <param name="signature">The signature (BB code); <c>null</c> is formatted as an empty signature.</param>
    /// <param name="messageId">The id of the post the signature is shown below (<c>0</c> e.g. for a preview).</param>
    /// <param name="signatureUserId">The id of the user the signature belongs to (for the custom BB codes and the
    /// attachments).</param>
    /// <returns>The formatted signature (HTML).</returns>
    Task<string> FormatSignatureAsync(string signature, int messageId, int? signatureUserId);

    /// <summary>
    /// Format the Syndication Message
    /// </summary>
    /// <param name="message">
    ///     The message.
    /// </param>
    /// <param name="messageId">
    ///     The Message Id</param>
    /// <param name="messageAuthorId">The Message Author User Id</param>
    /// <param name="messageFlags">The flags of the message, a message of the html editor of older versions is converted.</param>
    /// <returns>
    /// The formatted message.
    /// </returns>
    Task<string> FormatSyndicationMessageAsync(string message, int messageId, int messageAuthorId, MessageFlags messageFlags = null);

    /// <summary>
    /// Removes nested quotes from the given message body.
    /// </summary>
    /// <param name="body">
    /// Message body test to remove nested quotes from
    /// </param>
    /// <returns>
    /// A version of <paramref name="body"/> that contains no nested quotes.
    /// </returns>
    string RemoveNestedQuotes(string body);

    /// <summary>
    /// Removes BBCode Posted Hidden Content
    /// </summary>
    /// <param name="body">
    /// Message body to remove the hidden content from
    /// </param>
    /// <returns>
    /// The Cleaned body.
    /// </returns>
    string RemoveHiddenBBCodeContent(string body);

    /// <summary>
    /// Removes Custom BBCodes
    /// </summary>
    /// <param name="body">
    /// Message body to remove the hidden content from
    /// </param>
    /// <returns>
    /// The Cleaned body.
    /// </returns>
    string RemoveCustomBBCodes(string body);

    /// <summary>
    /// The repair html.
    /// </summary>
    /// <param name="html">
    /// The html.
    /// </param>
    /// <returns>
    /// The repaired html.
    /// </returns>
    string RepairHtml(string html);

    /// <summary>
    /// Surrounds a word list with prefix/postfix. Case insensitive.
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="wordList">
    /// The word List.
    /// </param>
    /// <param name="prefix">
    /// The prefix.
    /// </param>
    /// <param name="postfix">
    /// The postfix.
    /// </param>
    /// <returns>
    /// The surround word list.
    /// </returns>
    string SurroundWordList(
        string message, IList<string> wordList, string prefix, string postfix);
}