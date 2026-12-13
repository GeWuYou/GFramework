// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;

namespace GFramework.Godot.Networking.Lan;

/// <summary>
///     从本机网卡地址列表中筛选并按局域网私网优先级排序的 IPv4 地址解析器。
/// </summary>
public static class LanAddressResolver
{
    /// <summary>
    ///     按 <c>192.168.*</c> 优先、<c>10.*</c> 与 <c>172.16–31.*</c> 次之的顺序筛选本机私网 IPv4 地址；
    ///     自动过滤 IPv6、回环地址（<c>127.*</c>）与链路本地地址（<c>169.254.*</c>），无可用私网时回退至 <c>127.0.0.1</c>。
    /// </summary>
    /// <param name="rawAddresses">原始地址集合（例如来自 Godot <c>IP.GetLocalAddresses()</c>）。</param>
    /// <returns>去重后的优先局域网 IPv4 地址只读列表。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="rawAddresses" /> 为 <see langword="null" /> 时抛出。</exception>
    public static IReadOnlyList<string> SelectPreferredIpv4Addresses(IEnumerable<string> rawAddresses)
    {
        ArgumentNullException.ThrowIfNull(rawAddresses);

        var preferred = new List<string>();
        var tenNet = new List<string>();
        var private172 = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var raw in rawAddresses)
        {
            if (string.IsNullOrWhiteSpace(raw) || raw.Contains(':', StringComparison.Ordinal))
            {
                continue;
            }

            var ip = raw.Trim();
            if (ip.StartsWith("127.", StringComparison.Ordinal) ||
                ip.StartsWith("169.254.", StringComparison.Ordinal) ||
                !seen.Add(ip))
            {
                continue;
            }

            if (ip.StartsWith("192.168.", StringComparison.Ordinal))
            {
                preferred.Add(ip);
            }
            else if (ip.StartsWith("10.", StringComparison.Ordinal))
            {
                tenNet.Add(ip);
            }
            else if (IsPrivate172(ip))
            {
                private172.Add(ip);
            }
        }

        preferred.AddRange(tenNet);
        preferred.AddRange(private172);
        if (preferred.Count == 0)
        {
            preferred.Add("127.0.0.1");
        }

        return preferred;
    }

    private static bool IsPrivate172(string ip)
    {
        if (!ip.StartsWith("172.", StringComparison.Ordinal))
        {
            return false;
        }

        var secondDot = ip.IndexOf('.', 4);
        if (secondDot <= 4)
        {
            return false;
        }

        return int.TryParse(ip.AsSpan(4, secondDot - 4), NumberStyles.None, CultureInfo.InvariantCulture, out var octet) &&
               octet is >= 16 and <= 31;
    }
}
