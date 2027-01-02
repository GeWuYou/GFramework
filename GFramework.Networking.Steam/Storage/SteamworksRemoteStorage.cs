// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading;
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
    private readonly bool _ownsDispatcher;
    private readonly TimeSpan _operationTimeout;
    private readonly ISteamRemoteStorage? _innerOperations;
    private readonly Lock _atomicCreateLock = new();
    private readonly Lock _shutdownSync = new();
    private CancellationTokenSource _shutdownCts = new();
    private int _shutdownCallCount;

    /// <summary>
    ///     创建生产环境 Steam Remote Storage 包装实例。
    /// </summary>
    /// <param name="isPlatformAvailable">指示底层 SteamAPI 是否已完成初始化的判定委托。</param>
    /// <param name="log">可选诊断日志输出回调。</param>
    /// <exception cref="ArgumentNullException"><paramref name="isPlatformAvailable" /> 为 <see langword="null" /> 时抛出。</exception>
    public SteamworksRemoteStorage(Func<bool> isPlatformAvailable, Action<string>? log = null)
        : this(isPlatformAvailable, log, mainThreadDispatcher: null, operationTimeout: null, innerOperations: null)
    {
    }

    /// <summary>
    ///     使用指定主线程调度器创建生产环境 Steam Remote Storage 包装实例。
    /// </summary>
    /// <param name="isPlatformAvailable">指示底层 SteamAPI 是否已完成初始化的判定委托。</param>
    /// <param name="log">可选诊断日志输出回调。</param>
    /// <param name="mainThreadDispatcher">与所属平台共享的 Steam 主线程亲和性调度器。</param>
    /// <param name="operationTimeout">后台线程等待主线程执行的最大超时时间（默认 15 秒）。</param>
    /// <param name="innerOperations">可选的托管测试操作实现；生产环境为 <see langword="null" /> 并直接调用原生 <c>SteamRemoteStorage</c>。</param>
    internal SteamworksRemoteStorage(
        Func<bool> isPlatformAvailable,
        Action<string>? log,
        SteamMainThreadDispatcher? mainThreadDispatcher,
        TimeSpan? operationTimeout = null,
        ISteamRemoteStorage? innerOperations = null)
    {
        _isPlatformAvailable = isPlatformAvailable ?? throw new ArgumentNullException(nameof(isPlatformAvailable));
        _log = log;
        _ownsDispatcher = mainThreadDispatcher is null;
        _mainThreadDispatcher = mainThreadDispatcher ?? new SteamMainThreadDispatcher();
        _operationTimeout = operationTimeout is { } t && t > TimeSpan.Zero ? t : TimeSpan.FromSeconds(15);
        _innerOperations = innerOperations;
    }

    /// <summary>
    ///     获取已调用 <see cref="Shutdown" /> 的累计次数（供单元测试验证关闭清理契约）。
    /// </summary>
    internal int ShutdownCallCount => Volatile.Read(ref _shutdownCallCount);

    /// <summary>
    ///     在平台关闭阶段取消挂起的远程存储关闭令牌，并在独占主线程调度器时重置调度状态。
    /// </summary>
    internal void Shutdown()
    {
        Interlocked.Increment(ref _shutdownCallCount);
        CancellationTokenSource previousCts;
        lock (_shutdownSync)
        {
            previousCts = _shutdownCts;
            _shutdownCts = new CancellationTokenSource();
        }

        try
        {
            previousCts.Cancel();
        }
        finally
        {
            previousCts.Dispose();
        }

        if (_ownsDispatcher)
        {
            _mainThreadDispatcher.Reset();
        }
    }

    /// <inheritdoc />
    public bool IsAvailable => _isPlatformAvailable();

    /// <inheritdoc />
    public bool IsCloudEnabledForAccount =>
        ExecuteOnMainThread(
            () => _innerOperations is not null
                ? _innerOperations.IsCloudEnabledForAccount
                : SteamRemoteStorage.IsCloudEnabledForAccount(),
            fallback: false,
            operationLabel: nameof(IsCloudEnabledForAccount));

    /// <inheritdoc />
    public bool IsCloudEnabledForApp =>
        ExecuteOnMainThread(
            () => _innerOperations is not null
                ? _innerOperations.IsCloudEnabledForApp
                : SteamRemoteStorage.IsCloudEnabledForApp(),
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
            () => _innerOperations is not null
                ? _innerOperations.FileExists(fileName)
                : SteamRemoteStorage.FileExists(fileName),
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
            () => Math.Max(
                0,
                _innerOperations is not null
                    ? _innerOperations.GetFileSize(fileName)
                    : SteamRemoteStorage.GetFileSize(fileName)),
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
            () => _innerOperations is not null
                ? _innerOperations.ReadAllBytes(fileName)
                : ReadAllBytesNative(fileName),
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
            () => _innerOperations is not null
                ? _innerOperations.WriteAllBytes(fileName, data)
                : SteamRemoteStorage.FileWrite(fileName, data, data.Length),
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
            () => _innerOperations is not null
                ? _innerOperations.DeleteFile(fileName)
                : SteamRemoteStorage.FileDelete(fileName),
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
            () => _innerOperations is not null
                ? _innerOperations.ListFiles()
                : ListFilesNative(),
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
            () =>
            {
                if (_innerOperations is not null)
                {
                    return _innerOperations.TryGetQuota(out var innerQuota)
                        ? (true, innerQuota)
                        : (false, default);
                }

                return SteamRemoteStorage.GetQuota(out var totalBytes, out var availableBytes)
                    ? (true, new SteamCloudQuota(totalBytes, availableBytes))
                    : (false, default);
            },
            fallback: (false, default),
            operationLabel: "GetQuota");
        quota = resolvedQuota;
        return succeeded;
    }

    /// <summary>
    ///     将“可用性检查 + 存在性检查 + 首次写入”作为单次原子操作封送至 Steam 主线程执行，
    ///     不在跨线程调度等待期间持有同步锁，彻底避免后台线程与 Steam 主线程并发建档时的死锁。
    /// </summary>
    /// <param name="fileName">规范化后的云端相对文件路径。</param>
    /// <param name="data">待写入的原始字节内容。</param>
    /// <returns>若文件此前不存在且写入成功则返回 <see langword="true" />；若文件已存在则返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="data" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="IOException">Steam 不可用、主线程调度超时/取消或底层写入失败时抛出。</exception>
    internal bool TryCreateFileAtomic(string fileName, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (!IsAvailable)
        {
            throw new IOException($"Steam Cloud storage is unavailable while accessing '{fileName}'.");
        }

        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        return InvokeMarshaled(
            () => TryCreateFileOnMainThread(fileName, data),
            operationLabel: $"TryCreateFile('{fileName}')");
    }

    /// <summary>
    ///     通过 <see cref="SteamMainThreadDispatcher" /> 在 Steam 主线程执行给定操作，供单元测试验证跨线程封送语义。
    ///     平台不可用时返回 <paramref name="fallback" />；主线程调度超时、取消或发生执行异常时抛出 <see cref="IOException" />，
    ///     避免将调度失败误报为文件缺失或引发覆盖。
    /// </summary>
    /// <typeparam name="T">返回值类型。</typeparam>
    /// <param name="nativeCall">需在主线程执行的原生委托。</param>
    /// <param name="fallback">平台不可用时的回退值。</param>
    /// <param name="operationLabel">诊断日志操作标签。</param>
    /// <returns>主线程执行结果或平台不可用时的回退值。</returns>
    /// <exception cref="IOException">主线程调度超时、取消或底层操作抛出异常时抛出。</exception>
    internal T ExecuteOnMainThread<T>(Func<T> nativeCall, T fallback, string operationLabel)
    {
        if (!IsAvailable)
        {
            return fallback;
        }

        return InvokeMarshaled(
            () => IsAvailable ? nativeCall() : fallback,
            operationLabel);
    }

    private CancellationToken CaptureShutdownToken()
    {
        lock (_shutdownSync)
        {
            return _shutdownCts.Token;
        }
    }

    private T InvokeMarshaled<T>(Func<T> action, string operationLabel)
    {
        var shutdownToken = CaptureShutdownToken();
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(shutdownToken);
        timeoutCts.CancelAfter(_operationTimeout);
        try
        {
            return _mainThreadDispatcher
                .InvokeAsync(action, timeoutCts.Token)
                .GetAwaiter()
                .GetResult();
        }
        catch (IOException ex)
        {
            _log?.Invoke($"[Steam] {operationLabel} failed with I/O error: {ex.Message}");
            throw;
        }
        catch (OperationCanceledException ex) when (!shutdownToken.IsCancellationRequested && timeoutCts.IsCancellationRequested)
        {
            _log?.Invoke($"[Steam] {operationLabel} timed out waiting for Steam main thread: {ex.Message}");
            throw new IOException(
                $"Steam Remote Storage operation '{operationLabel}' timed out waiting for the Steam main thread.",
                new TimeoutException(
                    $"Steam Remote Storage operation '{operationLabel}' timed out waiting for the Steam main thread.",
                    ex));
        }
        catch (OperationCanceledException ex)
        {
            _log?.Invoke($"[Steam] {operationLabel} was canceled while waiting for Steam main thread: {ex.Message}");
            throw new IOException(
                $"Steam Remote Storage operation '{operationLabel}' was canceled while waiting for the Steam main thread.",
                ex);
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[Steam] {operationLabel} failed on Steam main thread: {ex.Message}");
            throw new IOException(
                $"Steam Remote Storage operation '{operationLabel}' failed on the Steam main thread: {ex.Message}",
                ex);
        }
    }

    private bool TryCreateFileOnMainThread(string fileName, byte[] data)
    {
        // 仅在主线程回调内部持锁（绝不跨 _mainThreadDispatcher.Invoke 持锁），
        // 兼容未显式绑定主线程时的并发内联调用且不会与 Steam 主线程产生死锁。
        lock (_atomicCreateLock)
        {
            if (!IsAvailable)
            {
                throw new IOException($"Steam Cloud storage is unavailable while accessing '{fileName}'.");
            }

            var exists = _innerOperations is not null
                ? _innerOperations.FileExists(fileName)
                : SteamRemoteStorage.FileExists(fileName);
            if (exists)
            {
                return false;
            }

            var wrote = _innerOperations is not null
                ? _innerOperations.WriteAllBytes(fileName, data)
                : SteamRemoteStorage.FileWrite(fileName, data, data.Length);
            if (!wrote)
            {
                throw new IOException($"Failed to create Steam Cloud snapshot '{fileName}'.");
            }

            return true;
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

    private static List<SteamCloudFileInfo> ListFilesNative()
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
