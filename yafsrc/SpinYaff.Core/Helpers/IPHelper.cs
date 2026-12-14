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

namespace SpinYaff.Core.Helpers;

using System;
using System.Collections.Generic;
using System.Net.Sockets;

using Microsoft.Extensions.Logging;

/// <summary>
///     The IP Helper Class.
/// </summary>
public static class IPHelper
{
    /// <summary>
    /// The non routable IP v4 networks.
    /// </summary>
    private readonly static List<IPNetwork> NonRoutableIPv4Networks = [
        IPNetwork.Parse("10.0.0.0/8"),
        IPNetwork.Parse("172.16.0.0/12"),
        IPNetwork.Parse("192.168.0.0/16"),
        IPNetwork.Parse("169.254.0.0/16"),
        IPNetwork.Parse("127.0.0.0/8"),
        IPNetwork.Parse("0.0.0.0/8")
    ];

    /// <summary>
    /// The non routable IP v6 networks.
    /// </summary>
    private readonly static List<IPNetwork> NonRoutableIPv6Networks = [
        IPNetwork.Parse("::/128"),
        IPNetwork.Parse("::1/128"),
        IPNetwork.Parse("2001:db8::/32"),
        IPNetwork.Parse("fc00::/7")
    ];

    /// <summary>
    /// Attempts to get an IPv4 from IPv6 address - falls back to IPv6, then localhost.
    /// </summary>
    /// <param name="inputIpAddress">The input IP Address.</param>
    /// <returns>
    /// IPv4 address if found, else IPv6 address, else localhost.
    /// </returns>
    public static string GetIpAddressAsString(string inputIpAddress)
    {
        var ipAddressAsString = string.Empty;

        // don't resolve ip regex
        if (inputIpAddress.IsSet() && inputIpAddress.ToLower().Contains('*'))
        {
            return inputIpAddress;
        }

        try
        {
            var hostAddresses = Dns.GetHostAddresses(inputIpAddress);
            // attempt to find IPv4 address from input IP - may fail because IPv6 does not map to IPv4 under most circumstances
            var address =
                Array.Find(hostAddresses,
                    ipAddress => ipAddress.AddressFamily == AddressFamily.InterNetwork);

            if (address != null)
            {
                return address.ToString();
            }

            // return IPv6 if IPv4 not found
            address = Array.Find(hostAddresses, ipAddress => ipAddress.AddressFamily == AddressFamily.InterNetworkV6);

            return address != null ? address.ToString() : "127.0.0.1";
        }
        catch (Exception ex)
        {
            BoardContext.Current.Get<ILogger<IPAddress>>().Error(ex, "Exception in GetIpAddressAsString");
        }

        return ipAddressAsString;
    }

    /// <param name="httpRequest">The HTTP request.</param>
    extension(HttpRequest httpRequest)
    {
        /// <summary>
        /// Gets PageUser IP considering X-Forwarded-For and X-Real-IP HTTP headers
        /// </summary>
        /// <returns>
        /// Client IP
        /// </returns>
        /// <see cref="http://wiki.nginx.org/HttpRealipModule" />
        /// <see cref="http://en.wikipedia.org/wiki/X-Forwarded-For" />
        /// <see cref="http://dev.opera.com/articles/view/opera-mini-request-headers/#x-forwarded-for" />
        public string GetUserRealIPAddress()
        {
            ArgumentNullException.ThrowIfNull(httpRequest);

            return httpRequest.HttpContext.GetUserRealIPAddress();
        }
    }

    extension(HttpContext httpContext)
    {
        /// <summary>
        /// Gets PageUser IP considering X-Forwarded-For and X-Real-IP HTTP headers
        /// </summary>
        /// <returns>
        /// Client IP
        /// </returns>
        /// <see cref="http://wiki.nginx.org/HttpRealipModule" />
        /// <see cref="http://en.wikipedia.org/wiki/X-Forwarded-For" />
        /// <see cref="http://dev.opera.com/articles/view/opera-mini-request-headers/#x-forwarded-for" />
        public string GetUserRealIPAddress()
        {
            ArgumentNullException.ThrowIfNull(httpContext);

            // the forwarded headers middleware already set the client address of requests of trusted proxies
            // (X-Forwarded-For), the headers of other clients are ignored: they could send any address
            var remoteAddress = httpContext.Connection.RemoteIpAddress;

            if (remoteAddress is { IsIPv4MappedToIPv6: true })
            {
                remoteAddress = remoteAddress.MapToIPv4();
            }

            // proxies that only send X-Real-IP (e.g. nginx), also only trusted ones
            var realIp = httpContext.Request.Headers["X-Real-IP"].ToString();

            if (realIp.IsSet() && ForwardedHeadersHelper.IsTrustedProxy(remoteAddress)
                               && IPAddress.TryParse(
                                   realIp.Split(',', StringSplitOptions.TrimEntries).LastOrDefault() ?? string.Empty,
                                   out var realIpAddress))
            {
                return realIpAddress.ToString();
            }

            return remoteAddress?.ToString() ?? string.Empty;
        }
    }

    /// <summary>
    /// Verifies that an IP and mask aren't banned
    /// </summary>
    /// <param name="ban">
    /// Banned IP
    /// </param>
    /// <param name="chk">
    /// IP to Check
    /// </param>
    /// <returns>
    /// true if it's banned
    /// </returns>
    public static bool IsBanned(string ban, string chk)
    {
        ArgumentNullException.ThrowIfNull(ban);
        ArgumentNullException.ThrowIfNull(chk);

        var bannedIp = ban.Trim();
        var ip = chk.Trim();

        if (ip == "::1")
        {
            ip = "127.0.0.1";
        }

        if (bannedIp == "::1")
        {
            bannedIp = "127.0.0.1";
        }

        // masks are compared exactly (a wildcard * matches one part of an ipv4 address), invalid masks never match
        if (bannedIp.Contains('*'))
        {
            return TryGetIpV4Parts(ip, out var ipParts) && IsValidIpV4Mask(bannedIp)
                                                       && bannedIp.Split('.').Select((part, index) => part == "*" || part == ipParts[index])
                                                           .All(match => match);
        }

        return TryParseExact(bannedIp, out var banned) && TryParseExact(ip, out var address)
                                                       && Normalize(banned).Equals(Normalize(address));
    }

    /// <summary>
    /// Checks if the value is a valid ip address (v4 or v6) or ipv4 mask with * parts (e.g. 192.168.1.*).
    /// </summary>
    /// <param name="mask">The mask.</param>
    /// <returns>Returns if the mask can be used to ban ip addresses.</returns>
    public static bool IsValidBanMask(string mask)
    {
        if (mask.IsNotSet())
        {
            return false;
        }

        mask = mask.Trim();

        return mask.Contains('*') ? IsValidIpV4Mask(mask) : TryParseExact(mask, out _);
    }

    private static bool IsValidIpV4Mask(string mask)
    {
        var parts = mask.Split('.');

        return parts.Length == 4 && parts.All(part => part == "*" || byte.TryParse(part, out _));
    }

    private static bool TryGetIpV4Parts(string ip, out string[] parts)
    {
        parts = null;

        if (!TryParseExact(ip, out var address))
        {
            return false;
        }

        address = Normalize(address);

        if (address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
        {
            return false;
        }

        parts = address.ToString().Split('.');
        return true;
    }

    /// <summary>
    /// Parses only complete addresses (IPAddress.TryParse also accepts e.g. "1.2.3" as 1.2.0.3).
    /// </summary>
    private static bool TryParseExact(string value, out IPAddress address)
    {
        address = null;

        if (value.IsNotSet())
        {
            return false;
        }

        if (!value.Contains(':') && value.Split('.').Length != 4)
        {
            return false;
        }

        return IPAddress.TryParse(value, out address);
    }

    private static IPAddress Normalize(IPAddress address)
    {
        return address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
    }

    /// <summary>
    /// Is this ip address non-routable?
    /// </summary>
    /// <param name="ipAddress">
    /// The ip address.
    /// </param>
    /// <returns>
    /// The <see cref="bool"/>.
    /// </returns>
    public static bool IsRoutable(this IPAddress ipAddress)
    {
        ArgumentNullException.ThrowIfNull(ipAddress);

        // Reference: http://en.wikipedia.org/wiki/Reserved_IP_addresses
        // an IPv4 address mapped to IPv6 (::ffff:0:0/96) is not routable (IPNetwork.Contains does not match it)
        if (ipAddress.IsIPv4MappedToIPv6)
        {
            return false;
        }

        return ipAddress.AddressFamily switch
            {
                AddressFamily.InterNetwork => !NonRoutableIPv4Networks.Exists(network => network.Contains(ipAddress)),
                AddressFamily.InterNetworkV6 => !NonRoutableIPv6Networks.Exists(network => network.Contains(ipAddress)),
                _ => false
            };
    }
}
