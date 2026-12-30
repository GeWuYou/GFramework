// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using GFramework.Networking.Steam.Lobby;
using Steamworks;

namespace GFramework.Networking.Steam.Storage;

/// <summary>
///     基于原生 <c>Steamworks.SteamRemoteStorage</c> 的生产环境 Steam Cloud 后端实现，
///     通过 <see cref="SteamMainThreadDispatcher" /> 保证全部原生远程存储 API 在 Steam 主线程执行。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Steamworks native client runtime.")]
public sealed class SteamworksRemoteStorage : ISteamRemoteStorage
{
    private readonly Func<bool> _isPlatformAvailable;
    private readonly Action<string>? _log;
    private readonly SteamMainThreadDispatcher _mainThreadDispatcher;
    private readonly TimeSpan _operationTimeout;

    /// <summary>
    ///     创建生产环境 Steam Remote Storage 包装实例。
    /// </summary>
    /// <param name="isPlatformAvailable">指示底层 SteamAPI 是否已完成初始化的判定委托。</param>
    /// <param name="log">可选诊断日志输出回调。</param>
    /// <exception cref="ArgumentNullException"><paramref name="isPlatformAvailable" /> 为 <see langword="null" /> 时抛出。</exception>
    public SteamworksRemoteStorage(Func<bool> isPlatformAvailable, Action<string>? log = null)
        : this(isPlatformAvailable, log, mainThreadDispatcher: null, operationTimeout: null)
    {
    }

    /// <summary>
    ///     使用指定主线程调度器创建生产环境 Steam Remote Storage 包装实例。
    /// </summary>
    /// <param name="isPlatformAvailable">指示底层 SteamAPI 是否已完成初始化的判定委托。</param>
    /// <param name="log">可选诊断日志输出回调。</param>
    /// <param name="mainThreadDispatcher">与所属平台共享的 Steam 主线程亲和性调度器。</param>
    /// <param name="operationTimeout">后台线程等待主线程执行的最大超时时间（默认 15 秒）。</param>
    internal SteamworksRemoteStorage(
        Func<bool> isPlatformAvailable,
        Action<string>? log,
        SteamMainThreadDispatcher? mainThreadDispatcher,
        TimeSpan? operationTimeout = null)
    {
        _isPlatformAvailable = isPlatformAvailable ?? throw new ArgumentNullException(nameof(isPlatformAvailable));
        _log = log;
        _mainThreadDispatcher = mainThreadDispatcher ?? new SteamMainThreadDispatcher();
        _operationTimeout = operationTimeout is { } t && t > TimeSpan.Zero ? t : TimeSpan.FromSeconds(15);
    }

    /// <inheritdoc />
    public bool IsAvailable => _isPlatformAvailable();

    /// <inheritdoc />
    public bool IsCloudEnabledForAccount =>
        ExecuteOnMainThread(
            static () => SteamRemoteStorage.IsCloudEnabledForAccount(),
            fallback: false,
            operationLabel: nameof(IsCloudEnabledForAccount));

    /// <inheritdoc />
    public bool IsCloudEnabledForApp =>
        ExecuteOnMainThread(
            static () => SteamRemoteStorage.IsCloudEnabledForApp(),
            fallback: false,
            operationLabel: nameof(IsCloudEnabledForApp));

    /// <inheritdoc />
    public bool FileExists(string fileName)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        return ExecuteOnMainThread(
            () => SteamRemoteStorage.FileExists(fileName),
            fallback: false,
            operationLabel: $"FileExists('{fileName}')");
    }

    /// <inheritdoc />
    public int GetFileSize(string fileName)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(fileName))
        {
            return 0;
        }

        return ExecuteOnMainThread(
            () => Math.Max(0, SteamRemoteStorage.GetFileSize(fileName)),
            fallback: 0,
            operationLabel: $"GetFileSize('{fileName}')");
    }

    /// <inheritdoc />
    public byte[]? ReadAllBytes(string fileName)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        return ExecuteOnMainThread(
            () => ReadAllBytesNative(fileName),
            fallback: null,
            operationLabel: $"FileRead('{fileName}')");
    }

    /// <inheritdoc />
    public bool WriteAllBytes(string fileName, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (!IsAvailable || string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        return ExecuteOnMainThread(
            () => SteamRemoteStorage.FileWrite(fileName, data, data.Length),
            fallback: false,
            operationLabel: $"FileWrite('{fileName}')");
    }

    /// <inheritdoc />
    public bool DeleteFile(string fileName)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        return ExecuteOnMainThread(
            () => SteamRemoteStorage.FileDelete(fileName),
            fallback: false,
            operationLabel: $"FileDelete('{fileName}')");
    }

    /// <inheritdoc />
    public IReadOnlyList<SteamCloudFileInfo> ListFiles()
    {
        if (!IsAvailable)
        {
            return [];
        }

        return ExecuteOnMainThread(
            ListFilesNative,
            fallback: [],
            operationLabel: nameof(ListFiles));
    }

    /// <inheritdoc />
    public bool TryGetQuota(out SteamCloudQuota quota)
    {
        if (!IsAvailable)
        {
            quota = default;
            return false;
        }

        var (succeeded, resolvedQuota) = ExecuteOnMainThread(
            static () => SteamRemoteStorage.GetQuota(out var totalBytes, out var availableBytes)
                ? (true, new SteamCloudQuota(totalBytes, availableBytes))
                : (false, default(SteamCloudQuota)),
            fallback: (false, default(SteamCloudQuota)),
            operationLabel: "GetQuota");
        quota = resolvedQuota;
        return succeeded;
    }

    /// <summary>
    ///     通过 <see cref="SteamMainThreadDispatcher" /> 在 Steam 主线程执行给定操作，供单元测试验证跨线程封送语义。
    /// </summary>
    /// <typeparam name="T">返回值类型。</typeparam>
    /// <param name="nativeCall">需在主线程执行的原生委托。</param>
    /// <param name="fallback">平台不可用或发生异常时的回退值。</param>
    /// <param name="operationLabel">诊断日志操作标签。</param>
    /// <returns>主线程执行结果或回退值。</returns>
    internal T ExecuteOnMainThread<T>(Func<T> nativeCall, T fallback, string operationLabel)
    {
        if (!IsAvailable)
        {
            return fallback;
        }

        try
        {
            return _mainThreadDispatcher.Invoke(
                () => IsAvailable ? nativeCall() : fallback,
                _operationTimeout);
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[Steam] {operationLabel} ignored error: {ex.Message}");
            return fallback;
        }
    }

    private static byte[]? ReadAllBytesNative(string fileName)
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

    private static IReadOnlyList<SteamCloudFileInfo> ListFilesNative()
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
}
