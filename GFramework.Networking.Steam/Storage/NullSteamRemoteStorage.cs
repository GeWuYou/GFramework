// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Networking.Steam.Storage;

/// <summary>
///     禁用或离线降级模式下使用的空操作 <see cref="ISteamRemoteStorage" /> 实现。
/// </summary>
public sealed class NullSteamRemoteStorage : ISteamRemoteStorage
{
    /// <summary>获取无状态的默认单例实例。</summary>
    public static NullSteamRemoteStorage Instance { get; } = new();

    private NullSteamRemoteStorage()
    {
    }

    /// <inheritdoc />
    public bool IsAvailable => false;

    /// <inheritdoc />
    public bool IsCloudEnabledForAccount => false;

    /// <inheritdoc />
    public bool IsCloudEnabledForApp => false;

    /// <inheritdoc />
    public bool FileExists(string fileName) => false;

    /// <inheritdoc />
    public int GetFileSize(string fileName) => 0;

    /// <inheritdoc />
    public byte[]? ReadAllBytes(string fileName) => null;

    /// <inheritdoc />
    public bool WriteAllBytes(string fileName, byte[] data) => false;

    /// <inheritdoc />
    public bool DeleteFile(string fileName) => false;

    /// <inheritdoc />
    public IReadOnlyList<SteamCloudFileInfo> ListFiles() => [];

    /// <inheritdoc />
    public bool TryGetQuota(out SteamCloudQuota quota)
    {
        quota = default;
        return false;
    }
}
