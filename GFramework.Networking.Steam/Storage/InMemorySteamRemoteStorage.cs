// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;
#if NET9_0_OR_GREATER
using System.Threading;
#endif

namespace GFramework.Networking.Steam.Storage;

/// <summary>
///     线程安全的纯内存 <see cref="ISteamRemoteStorage" /> 实现，供本地回环模拟与单元测试验证云存档读写和配额语义。
/// </summary>
/// <remarks>
///     创建内存云存储后端实例。
/// </remarks>
/// <param name="totalQuotaBytes">模拟的总云存储配额（字节）。</param>
/// <param name="availabilityGate">可选外部可用性判定委托（例如绑定到宿主平台的 <c>IsAvailable</c>）。</param>
public sealed class InMemorySteamRemoteStorage(
    ulong totalQuotaBytes = InMemorySteamRemoteStorage.DefaultQuotaBytes,
    Func<bool>? availabilityGate = null) : ISteamRemoteStorage
{
    /// <summary>默认模拟云端总配额（100 MiB）。</summary>
    public const ulong DefaultQuotaBytes = 100UL * 1024UL * 1024UL;

#if NET9_0_OR_GREATER
    private readonly Lock _syncRoot = new();
#else
    private readonly object _syncRoot = new();
#endif
    private readonly Dictionary<string, byte[]> _files = new(StringComparer.Ordinal);
    private readonly Func<bool>? _availabilityGate = availabilityGate;

    /// <summary>获取或设置模拟的云端总配额（字节）。</summary>
    public ulong TotalQuotaBytes
    {
        get;
        set;
    } = totalQuotaBytes;

    /// <summary>获取或设置本地可用性开关（在无外部判定委托时生效）。</summary>
    public bool IsEnabled { get; set; } = true;

    /// <inheritdoc />
    public bool IsAvailable => _availabilityGate is null ? IsEnabled : _availabilityGate() && IsEnabled;

    /// <inheritdoc />
    public bool IsCloudEnabledForAccount { get; set; } = true;

    /// <inheritdoc />
    public bool IsCloudEnabledForApp { get; set; } = true;

    /// <inheritdoc />
    public bool FileExists(string fileName)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        lock (_syncRoot)
        {
            return _files.ContainsKey(NormalizeFileName(fileName));
        }
    }

    /// <inheritdoc />
    public int GetFileSize(string fileName)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(fileName))
        {
            return 0;
        }

        lock (_syncRoot)
        {
            return _files.TryGetValue(NormalizeFileName(fileName), out var data) ? data.Length : 0;
        }
    }

    /// <inheritdoc />
    public byte[]? ReadAllBytes(string fileName)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        lock (_syncRoot)
        {
            return _files.TryGetValue(NormalizeFileName(fileName), out var data) ? [.. data] : null;
        }
    }

    /// <inheritdoc />
    public bool WriteAllBytes(string fileName, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (!IsAvailable || !IsCloudEnabledForAccount || !IsCloudEnabledForApp || string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        var normalized = NormalizeFileName(fileName);
        lock (_syncRoot)
        {
            var currentUsed = ComputeUsedBytesLocked();
            var existingLength = _files.TryGetValue(normalized, out var existing) ? (ulong)existing.Length : 0UL;
            var projectedUsed = currentUsed - existingLength + (ulong)data.Length;
            if (projectedUsed > TotalQuotaBytes)
            {
                return false;
            }

            _files[normalized] = [.. data];
            return true;
        }
    }

    /// <inheritdoc />
    public bool DeleteFile(string fileName)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        lock (_syncRoot)
        {
            return _files.Remove(NormalizeFileName(fileName));
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<SteamCloudFileInfo> ListFiles()
    {
        if (!IsAvailable)
        {
            return [];
        }

        lock (_syncRoot)
        {
            return
            [
                .. _files
                    .OrderBy(static pair => pair.Key, StringComparer.Ordinal)
                    .Select(static pair => new SteamCloudFileInfo(pair.Key, pair.Value.Length)),
            ];
        }
    }

    /// <inheritdoc />
    public bool TryGetQuota(out SteamCloudQuota quota)
    {
        if (!IsAvailable)
        {
            quota = default;
            return false;
        }

        lock (_syncRoot)
        {
            var used = ComputeUsedBytesLocked();
            var available = TotalQuotaBytes > used ? TotalQuotaBytes - used : 0UL;
            quota = new SteamCloudQuota(TotalQuotaBytes, available);
            return true;
        }
    }

    private ulong ComputeUsedBytesLocked()
    {
        ulong total = 0;
        foreach (var payload in _files.Values)
        {
            total += (ulong)payload.Length;
        }

        return total;
    }

    private static string NormalizeFileName(string fileName) =>
        fileName.Replace('\\', '/').Trim().TrimStart('/');
}
