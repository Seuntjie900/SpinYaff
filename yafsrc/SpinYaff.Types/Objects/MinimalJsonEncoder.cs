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

using System.Text.Encodings.Web;

namespace SpinYaff.Types.Objects;

/// <summary>
/// The JSON encoder of the files (<see cref="JsonDefaults.Indented"/>): it only escapes what JSON requires
/// (the quote, the backslash and the control characters), as Newtonsoft.Json wrote JSON. The encoders of
/// System.Text.Json also escape e.g. emoji (as surrogate pairs) and the non-breaking space, even the relaxed one,
/// so a saved language file got escape sequences in place of its texts.
/// </summary>
/// <remarks>
/// Not safe in HTML: the HTML characters are not escaped.
/// </remarks>
internal sealed class MinimalJsonEncoder : JavaScriptEncoder
{
    /// <summary>
    /// The hexadecimal digits of the escape sequences (lower case, as Newtonsoft.Json wrote them).
    /// </summary>
    private const string HexDigits = "0123456789abcdef";

    /// <summary>
    /// The encoder.
    /// </summary>
    public static readonly MinimalJsonEncoder Instance = new();

    /// <summary>
    /// Prevents a default instance of the <see cref="MinimalJsonEncoder"/> class from being created.
    /// </summary>
    private MinimalJsonEncoder()
    {
    }

    /// <summary>
    /// Gets the maximum number of characters of an encoded character (a backslash, "u" and four digits).
    /// </summary>
    public override int MaxOutputCharactersPerInputCharacter => 6;

    /// <summary>
    /// Gets if a character is encoded: the quote, the backslash and the control characters.
    /// </summary>
    /// <param name="unicodeScalar">The character.</param>
    /// <returns>True if the character is encoded.</returns>
    public override bool WillEncode(int unicodeScalar)
    {
        return unicodeScalar is < 0x20 or '"' or '\\';
    }

    /// <summary>
    /// Finds the first character that is encoded, or a surrogate that is not part of a pair (it can't be written as
    /// UTF-8, the encoder of the base class replaces it).
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="textLength">The length of the text.</param>
    /// <returns>The index of the character, or -1.</returns>
#pragma warning disable S6640 // the pointer methods are the API of JavaScriptEncoder, they have to be overridden
    public override unsafe int FindFirstCharacterToEncode(char* text, int textLength)
    {
        var i = 0;

        while (i < textLength)
        {
            var c = text[i];

            if (this.WillEncode(c))
            {
                return i;
            }

            if (!char.IsSurrogate(c))
            {
                i++;
            }
            else if (char.IsHighSurrogate(c) && i + 1 < textLength && char.IsLowSurrogate(text[i + 1]))
            {
                // a pair (e.g. an emoji) is written as it is
                i += 2;
            }
            else
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Encodes a character: the short escape sequences of JSON, otherwise a backslash, "u" and four hexadecimal digits.
    /// </summary>
    /// <param name="unicodeScalar">The character.</param>
    /// <param name="buffer">The buffer.</param>
    /// <param name="bufferLength">The length of the buffer.</param>
    /// <param name="numberOfCharactersWritten">The number of characters written.</param>
    /// <returns>False if the buffer is too small.</returns>
    public override unsafe bool TryEncodeUnicodeScalar(
        int unicodeScalar,
        char* buffer,
        int bufferLength,
        out int numberOfCharactersWritten)
    {
        numberOfCharactersWritten = 0;

        if (!this.WillEncode(unicodeScalar))
        {
            // a character that is not encoded is written as it is (as one or two UTF-16 characters)
            if (unicodeScalar < 0x10000)
            {
                if (bufferLength < 1)
                {
                    return false;
                }

                buffer[0] = (char)unicodeScalar;
                numberOfCharactersWritten = 1;
                return true;
            }

            if (bufferLength < 2)
            {
                return false;
            }

            var scalar = unicodeScalar - 0x10000;
            buffer[0] = (char)(0xD800 + (scalar >> 10));
            buffer[1] = (char)(0xDC00 + (scalar & 0x3FF));
            numberOfCharactersWritten = 2;
            return true;
        }

        var shortEscape = unicodeScalar switch
        {
            '"' => '"',
            '\\' => '\\',
            '\b' => 'b',
            '\f' => 'f',
            '\n' => 'n',
            '\r' => 'r',
            '\t' => 't',
            _ => '\0'
        };

        if (shortEscape != '\0')
        {
            if (bufferLength < 2)
            {
                return false;
            }

            buffer[0] = '\\';
            buffer[1] = shortEscape;
            numberOfCharactersWritten = 2;
            return true;
        }

        if (bufferLength < 6)
        {
            return false;
        }

        buffer[0] = '\\';
        buffer[1] = 'u';
        buffer[2] = HexDigits[(unicodeScalar >> 12) & 0xF];
        buffer[3] = HexDigits[(unicodeScalar >> 8) & 0xF];
        buffer[4] = HexDigits[(unicodeScalar >> 4) & 0xF];
        buffer[5] = HexDigits[unicodeScalar & 0xF];
        numberOfCharactersWritten = 6;
        return true;
    }
#pragma warning restore S6640
}
