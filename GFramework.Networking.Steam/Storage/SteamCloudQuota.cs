// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Networking.Steam.Storage;

/// <summary>
///     描述当前用户在 Steam Cloud（Remote Storage）中的总配额与剩余可用字节数。
/// </summary>
/// <param name="TotalBytes">云存储总配额（字节）。</param>
/// <param name="AvailableBytes">当前剩余可用空间（字节）。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct SteamCloudQuota(ulong TotalBytes, ulong AvailableBytes)
{
    /// <summary>获取已使用的字节数。</summary>
    public ulong UsedBytes => TotalBytes >= AvailableBytes ? TotalBytes - AvailableBytes : 0UL;
}
