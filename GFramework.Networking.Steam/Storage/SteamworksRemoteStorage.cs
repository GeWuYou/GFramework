// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Steamworks;

namespace GFramework.Networking.Steam.Storage;

/// <summary>
///     基于原生 <c>Steamworks.SteamRemoteStorage</c> 的生产环境 Steam Cloud 后端实现。
/// </summary>
/// <remarks>
///     创建生产环境 Steam Remote Storage 包装实例。
/// </remarks>
/// <param name="isPlatformAvailable">指示底层 SteamAPI 是否已完成初始化的判定委托。</param>
/// <param name="log">可选诊断日志输出回调。</param>
/// <exception cref="ArgumentNullException"><paramref name="isPlatformAvailable" /> 为 <see langword="null" /> 时抛出。</exception>
[ExcludeFromCodeCoverage(Justification = "Requires live Steamworks native client runtime.")]
public sealed class SteamworksRemoteStorage(Func<bool> isPlatformAvailable, Action<string>? log = null) : ISteamRemoteStorage
{
    private readonly Func<bool> _isPlatformAvailable = isPlatformAvailable ?? throw new ArgumentNullException(nameof(isPlatformAvailable));
    private readonly Action<string>? _log = log;

    /// <inheritdoc />
    public bool IsAvailable => _isPlatformAvailable();

    /// <inheritdoc />
    public bool IsCloudEnabledForAccount
    {
        get
        {
            if (!IsAvailable)
            {
                return false;
            }

            try
            {
                return SteamRemoteStorage.IsCloudEnabledForAccount();
            }
            catch (Exception ex)
            {
                _log?.Invoke($"[Steam] IsCloudEnabledForAccount ignored error: {ex.Message}");
                return false;
            }
        }
    }

    /// <inheritdoc />
    public bool IsCloudEnabledForApp
    {
        get
        {
            if (!IsAvailable)
            {
                return false;
            }

            try
            {
                return SteamRemoteStorage.IsCloudEnabledForApp();
            }
            catch (Exception ex)
            {
                _log?.Invoke($"[Steam] IsCloudEnabledForApp ignored error: {ex.Message}");
                return false;
            }
        }
    }

    /// <inheritdoc />
    public bool FileExists(string fileName)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        try
        {
            return SteamRemoteStorage.FileExists(fileName);
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[Steam] FileExists('{fileName}') ignored error: {ex.Message}");
            return false;
        }
    }

    /// <inheritdoc />
    public int GetFileSize(string fileName)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(fileName))
        {
            return 0;
        }

        try
        {
            return Math.Max(0, SteamRemoteStorage.GetFileSize(fileName));
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[Steam] GetFileSize('{fileName}') ignored error: {ex.Message}");
            return 0;
        }
    }

    /// <inheritdoc />
    public byte[]? ReadAllBytes(string fileName)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        try
        {
            if (!SteamRemoteStorage.FileExists(fileName))
            {
                return null;
            }

            var size = SteamRemoteStorage.GetFileSize(fileName);
            if (size < 0)
            {
                return null;
            }

            if (size == 0)
            {
                return [];
            }

            var buffer = new byte[size];
            var bytesRead = SteamRemoteStorage.FileRead(fileName, buffer, size);
            if (bytesRead < 0)
            {
                return null;
            }

            if (bytesRead == size)
            {
                return buffer;
            }

            var trimmed = new byte[bytesRead];
            Buffer.BlockCopy(buffer, 0, trimmed, 0, bytesRead);
            return trimmed;
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[Steam] FileRead('{fileName}') ignored error: {ex.Message}");
            return null;
        }
    }

    /// <inheritdoc />
    public bool WriteAllBytes(string fileName, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (!IsAvailable || string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        try
        {
            return SteamRemoteStorage.FileWrite(fileName, data, data.Length);
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[Steam] FileWrite('{fileName}') ignored error: {ex.Message}");
            return false;
        }
    }

    /// <inheritdoc />
    public bool DeleteFile(string fileName)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        try
        {
            return SteamRemoteStorage.FileDelete(fileName);
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[Steam] FileDelete('{fileName}') ignored error: {ex.Message}");
            return false;
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<SteamCloudFileInfo> ListFiles()
    {
        if (!IsAvailable)
        {
            return [];
        }

        try
        {
            var count = SteamRemoteStorage.GetFileCount();
            if (count <= 0)
            {
                return [];
            }

            var result = new List<SteamCloudFileInfo>(count);
            for (var index = 0; index < count; index++)
            {
                var name = SteamRemoteStorage.GetFileNameAndSize(index, out var size);
                if (!string.IsNullOrEmpty(name))
                {
                    result.Add(new SteamCloudFileInfo(name, Math.Max(0, size)));
                }
            }

            return result;
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[Steam] ListFiles ignored error: {ex.Message}");
            return [];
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

        try
        {
            if (SteamRemoteStorage.GetQuota(out var totalBytes, out var availableBytes))
            {
                quota = new SteamCloudQuota(totalBytes, availableBytes);
                return true;
            }
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[Steam] GetQuota ignored error: {ex.Message}");
        }

        quota = default;
        return false;
    }
}
