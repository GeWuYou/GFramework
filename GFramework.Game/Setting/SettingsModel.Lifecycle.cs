// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Data;
using Microsoft.Extensions.Logging;

namespace GFramework.Game.Setting;

public partial class SettingsModel<TRepository> : ISettingsShutdownFlushProvider
{
    private static readonly TimeSpan DefaultShutdownRetryDelay = TimeSpan.FromMilliseconds(50);

    private volatile bool _protectExistingFileOnLoadFailure;
    private volatile bool _writeProtected;
    private volatile bool _hasSessionOnlyChanges;
    private Exception? _lastLoadFailure;

    /// <summary>
    ///     获取或设置在 <see cref="InitializeAsync" /> 加载设置失败时是否自动锁存只读写保护并保留默认内存设置继续运行
    ///     （默认 <see langword="false" />，保持既有抛异常行为不变）。
    /// </summary>
    /// <remarks>
    ///     启用后，当底层设置文件损坏或遭遇读取 I/O 异常时，模型不会用默认设置覆盖磁盘原文件，
    ///     而是进入 <see cref="IsWriteProtected" /> 状态，后续修改仅在当前会话生效并标记 <see cref="HasSessionOnlyChanges" />，
    ///     直到调用方显式调用 <see cref="ClearWriteProtectionAsync" /> 解除保护。
    /// </remarks>
    public bool ProtectExistingFileOnLoadFailure
    {
        get => _protectExistingFileOnLoadFailure;
        set => _protectExistingFileOnLoadFailure = value;
    }

    /// <summary>
    ///     获取当前设置模型是否处于读取失败写保护锁存态（含底层 <see cref="UnifiedSettingsDataRepository.IsReadOnlyLatched" />）。
    ///     为 <see langword="true" /> 时所有持久化保存操作将安全跳过磁盘写入并标记 <see cref="HasSessionOnlyChanges" />。
    /// </summary>
    public bool IsWriteProtected =>
        _writeProtected || (_repository is UnifiedSettingsDataRepository { IsReadOnlyLatched: true });

    /// <summary>
    ///     获取当前会话中是否存在因写保护锁存而尚未落盘、仅在内存生效的设置修改。
    /// </summary>
    public bool HasSessionOnlyChanges => _hasSessionOnlyChanges;

    /// <summary>
    ///     获取当前是否存在尚未完成落盘的合并保存或防抖保存请求。
    /// </summary>
    public bool HasPendingSave
    {
        get
        {
            lock (_lifecycleLock)
            {
                return _requestedSaveRevision != _completedSaveRevision ||
                       _activeSaveCycle is not null ||
                       _activeDebounceCycle is not null;
            }
        }
    }

    /// <summary>
    ///     获取触发写保护锁存时的最近一次加载异常；未触发或已清除时返回 <see langword="null" />。
    /// </summary>
    public Exception? LastLoadFailure =>
        Volatile.Read(ref _lastLoadFailure) ??
        (_repository is UnifiedSettingsDataRepository unified ? unified.LastLoadFailure : null);

    /// <summary>
    ///     显式解除读取失败写保护锁存，使后续保存操作重新允许写入磁盘；
    ///     若底层仓库为 <see cref="UnifiedSettingsDataRepository" />，会同步解除仓库只读锁存。
    /// </summary>
    /// <param name="reloadFromStorage">
    ///     为 <see langword="true" /> 时清空仓库缓存并允许重新初始化读取磁盘文件（同时清除 <see cref="HasSessionOnlyChanges" />）；
    ///     为 <see langword="false" />（默认）时保留当前内存设置并允许下次保存覆写磁盘。
    /// </param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>解除写保护完成的异步任务。</returns>
    /// <exception cref="ObjectDisposedException">设置模型已释放时抛出。</exception>
    public async Task ClearWriteProtectionAsync(
        bool reloadFromStorage = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();

        await _writeProtectionGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var wasProtected = IsWriteProtected;
            if ((wasProtected || reloadFromStorage) && _repository is UnifiedSettingsDataRepository unified)
            {
                await unified.ClearReadOnlyLatchAsync(reloadFromStorage, cancellationToken).ConfigureAwait(false);
            }

            _writeProtected = false;
            Volatile.Write(ref _lastLoadFailure, null);
            if (reloadFromStorage)
            {
                _hasSessionOnlyChanges = false;
            }
        }
        finally
        {
            _writeProtectionGate.Release();
        }
    }

    /// <summary>
    ///     捕获当前所有已注册设置节与生命周期保护状态的脱离引用脱敏诊断快照（零反射、NativeAOT 兼容）。
    /// </summary>
    /// <returns>脱离当前可变设置对象的诊断快照。</returns>
    public SettingsDiagnosticSnapshot CaptureDiagnosticSnapshot()
    {
        var items = CaptureSaveItems();
        var sections = new Dictionary<string, ISettingsData>(items.Length, StringComparer.Ordinal);
        for (var i = 0; i < items.Length; i++)
        {
            if (items[i].data is ISettingsData settingsData)
            {
                sections[items[i].location.Key] = settingsData;
            }
        }

        var failure = LastLoadFailure;
        return new SettingsDiagnosticSnapshot(
            IsInitialized,
            IsAcceptingChanges,
            IsWriteProtected,
            HasSessionOnlyChanges,
            HasPendingSave,
            failure?.GetType().Name,
            failure?.Message,
            sections);
    }

    /// <summary>
    ///     直接格式化当前设置模型的脱敏诊断 JSON 文本（零反射、NativeAOT 兼容）。
    ///     默认仅包含异常类型名而不包含原始异常消息，以避免泄露宿主绝对路径。
    /// </summary>
    /// <param name="customSectionWriter">可选的自定义设置节 JSON 写入回调。</param>
    /// <param name="redactedSectionKeys">可选的需脱敏屏蔽的设置节键集合。</param>
    /// <param name="indented">是否缩进格式化输出（默认 <see langword="true" />）。</param>
    /// <param name="includeFailureMessage">是否在输出中包含原始异常消息（默认 <see langword="false" />）。</param>
    /// <returns>脱敏后的 UTF-8 JSON 字符串。</returns>
    public string FormatSanitizedDiagnosticJson(
        Action<string, ISettingsData, Utf8JsonWriter>? customSectionWriter = null,
        IReadOnlySet<string>? redactedSectionKeys = null,
        bool indented = true,
        bool includeFailureMessage = false)
    {
        return CaptureDiagnosticSnapshot().ToSanitizedJson(
            customSectionWriter,
            redactedSectionKeys,
            indented,
            includeFailureMessage);
    }

    /// <summary>
    ///     宿主退出阶段的健壮停止与重试落盘辅助：
    ///     当处于 <see cref="IsWriteProtected" /> 状态时停止接收变更并安全跳过磁盘覆盖；
    ///     否则执行 <see cref="StopAsync" /> 并在瞬态 I/O 失败时按 <paramref name="maxAttempts" /> 重试 <see cref="FlushAsync" />，
    ///     防止宿主退出阶段因单次文件锁抖动丢失设置或在最终失败时阻塞进程释放。
    /// </summary>
    /// <param name="maxAttempts">最大落盘尝试次数（必须大于等于 <c>1</c>，默认 <c>2</c>）。</param>
    /// <param name="retryDelay">相邻两次重试之间的等待间隔；为空时默认使用 <c>50ms</c>。</param>
    /// <param name="discardPendingOnFailure">全部尝试失败后是否调用 <see cref="DiscardPending" /> 以便后续 <see cref="DisposeAsync" /> 干净释放。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>结构化退出冲刷结果。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxAttempts" /> 小于 <c>1</c> 或 <paramref name="retryDelay" /> 为负时抛出。</exception>
    public async Task<SettingsShutdownFlushResult> FlushOnShutdownAsync(
        int maxAttempts = 2,
        TimeSpan? retryDelay = null,
        bool discardPendingOnFailure = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);
        var effectiveDelay = ResolveShutdownRetryDelay(retryDelay);

        if (_disposed)
        {
            return new SettingsShutdownFlushResult(Succeeded: true, Attempts: 0);
        }

        if (IsWriteProtected)
        {
            await StopAsync(cancellationToken).ConfigureAwait(false);
            return new SettingsShutdownFlushResult(
                Succeeded: true,
                Attempts: 0,
                SkippedDueToWriteProtection: true);
        }

        return await ExecuteShutdownFlushRetryLoopAsync(
            maxAttempts,
            effectiveDelay,
            discardPendingOnFailure,
            cancellationToken).ConfigureAwait(false);
    }

    private static TimeSpan ResolveShutdownRetryDelay(TimeSpan? retryDelay)
    {
        var effectiveDelay = retryDelay ?? DefaultShutdownRetryDelay;
        if (effectiveDelay < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(retryDelay), effectiveDelay, "Retry delay cannot be negative.");
        }

        return effectiveDelay;
    }

    private async Task<SettingsShutdownFlushResult> ExecuteShutdownFlushRetryLoopAsync(
        int maxAttempts,
        TimeSpan effectiveDelay,
        bool discardPendingOnFailure,
        CancellationToken cancellationToken)
    {
        Exception? lastError = null;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                if (attempt == 1)
                {
                    await StopAsync(cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    await FlushAsync(cancellationToken).ConfigureAwait(false);
                }

                return new SettingsShutdownFlushResult(Succeeded: true, Attempts: attempt);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                lastError = exception;
                _logger.LogWarning(
                    exception,
                    "Settings shutdown flush attempt {Attempt}/{MaxAttempts} failed.",
                    attempt,
                    maxAttempts);
                if (attempt < maxAttempts && effectiveDelay > TimeSpan.Zero)
                {
                    await Task.Delay(effectiveDelay, cancellationToken).ConfigureAwait(false);
                }
            }
        }

        if (discardPendingOnFailure)
        {
            DiscardPending();
        }

        return new SettingsShutdownFlushResult(
            Succeeded: false,
            Attempts: maxAttempts,
            SkippedDueToWriteProtection: false,
            LastError: lastError);
    }

    private async Task LatchWriteProtectionAsync(Exception failure)
    {
        Volatile.Write(ref _lastLoadFailure, failure);
        _writeProtected = true;
        await _writeProtectionGate.WaitAsync(CancellationToken.None).ConfigureAwait(false);
        try
        {
            Volatile.Write(ref _lastLoadFailure, failure);
            _writeProtected = true;
        }
        finally
        {
            _writeProtectionGate.Release();
        }
    }

    private Task SyncRepositoryWriteProtectionLatchAsync()
    {
        if (_repository is UnifiedSettingsDataRepository { IsReadOnlyLatched: true } unified)
        {
            return LatchWriteProtectionAsync(
                unified.LastLoadFailure ??
                new InvalidDataException("Unified settings repository latched read-only after load failure."));
        }

        return Task.CompletedTask;
    }
}
