// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Game.Abstractions.Data;

namespace GFramework.Game.Data;

/// <summary>
///     通用多槽位守卫存档工作流：支持按稳定槽位标识动态注册任意数量的异构
///     <see cref="IGuardedDocumentSlot{T}" />（不限于固定双槽 Profile + Checkpoint），
///     提供统一的批量加载、跨槽位恢复状态巡检、按键串行受保护保存/删除以及多槽位两阶段安全结算与失败清理重试。
/// </summary>
/// <remarks>
///     所有类型擦除均通过静态泛型适配器在注册期完成，全程零反射且完全兼容 NativeAOT。
///     每个已注册槽位拥有独立异步串行闸门，并追踪槽位写入版本与观察指纹以防止跨会话误删新写入数据。
/// </remarks>
public sealed partial class GuardedSaveWorkflow : IDisposable, IAsyncDisposable
{
    private readonly Lock _syncRoot = new();
    private readonly Dictionary<string, SlotRegistration> _slots = new(StringComparer.Ordinal);
    private readonly List<string> _slotOrder = [];
    private readonly Dictionary<string, PendingCleanupRecord> _pendingCleanups = new(StringComparer.Ordinal);
    private long _nextRegistrationId;
    private volatile bool _disposed;
    private volatile bool _disposing;

    /// <summary>获取按注册顺序排列的只读槽位标识列表。</summary>
    public IReadOnlyList<string> SlotIds
    {
        get
        {
            lock (_syncRoot)
            {
                return [.. _slotOrder];
            }
        }
    }

    /// <summary>获取任意已注册槽位是否处于损坏或不兼容版本、需要玩家确认恢复的状态。</summary>
    public bool AnyRequiresRecovery
    {
        get
        {
            lock (_syncRoot)
            {
                foreach (var id in _slotOrder)
                {
                    if (_slots[id].Adapter.RequiresRecovery)
                    {
                        return true;
                    }
                }

                return false;
            }
        }
    }

    /// <summary>获取当前全部处于需要确认恢复状态的槽位标识列表。</summary>
    public IReadOnlyList<string> SlotsRequiringRecovery
    {
        get
        {
            lock (_syncRoot)
            {
                var list = new List<string>();
                foreach (var id in _slotOrder)
                {
                    if (_slots[id].Adapter.RequiresRecovery)
                    {
                        list.Add(id);
                    }
                }

                return list;
            }
        }
    }

    /// <summary>获取是否存在上一轮两阶段结算遗留的待重试槽位清理。</summary>
    public bool HasPendingCleanups
    {
        get
        {
            lock (_syncRoot)
            {
                return _pendingCleanups.Count > 0;
            }
        }
    }

    /// <summary>获取当前待重试清理的槽位标识只读列表。</summary>
    public IReadOnlyList<string> PendingCleanupSlotIds
    {
        get
        {
            lock (_syncRoot)
            {
                return [.. _pendingCleanups.Keys];
            }
        }
    }

    /// <summary>注册一个命名守卫文档槽位，支持链式调用。</summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <param name="slotId">在工作流内唯一的槽位标识（区分大小写）。</param>
    /// <param name="slot">守卫文档槽位实例。</param>
    /// <param name="ownsSlot">工作流释放时是否同步释放该槽位（默认 <see langword="true" />）。</param>
    /// <returns>当前工作流实例。</returns>
    /// <exception cref="ArgumentException"><paramref name="slotId" /> 为空白或已被注册时抛出。</exception>
    /// <exception cref="ArgumentNullException"><paramref name="slot" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ObjectDisposedException">工作流已释放时抛出。</exception>
    public GuardedSaveWorkflow RegisterSlot<T>(
        string slotId,
        IGuardedDocumentSlot<T> slot,
        bool ownsSlot = true)
        where T : class
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(slotId);
        ArgumentNullException.ThrowIfNull(slot);

        lock (_syncRoot)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_slots.ContainsKey(slotId))
            {
                throw new ArgumentException($"Save slot '{slotId}' is already registered.", nameof(slotId));
            }

            var registrationId = Interlocked.Increment(ref _nextRegistrationId);
            _slots.Add(slotId, new SlotRegistration(registrationId, new GuardedSlotAdapter<T>(slot), ownsSlot));
            _slotOrder.Add(slotId);
        }

        return this;
    }

    /// <summary>按标识移除已注册的守卫文档槽位。</summary>
    /// <param name="slotId">目标槽位标识。</param>
    /// <param name="disposeIfOwned">若该槽位归工作流所有，移除后是否立即释放其底层资源。</param>
    /// <returns>成功移除返回 <see langword="true" />；未找到返回 <see langword="false" />。</returns>
    public bool UnregisterSlot(string slotId, bool disposeIfOwned = false)
    {
        if (string.IsNullOrWhiteSpace(slotId))
        {
            return false;
        }

        SlotRegistration? removed;
        CoalescingSlotState? removedCoalescer;
        lock (_syncRoot)
        {
            if (!_slots.Remove(slotId, out removed))
            {
                return false;
            }

            _slotOrder.Remove(slotId);
            _pendingCleanups.Remove(slotId);
            _coalescers.Remove(slotId, out removedCoalescer);
        }

        removedCoalescer?.DisposeSync();
        removed.Close(disposeAdapter: disposeIfOwned && removed.OwnsSlot);

        return true;
    }

    /// <summary>检查指定标识的槽位是否已注册。</summary>
    /// <param name="slotId">目标槽位标识。</param>
    /// <returns>已注册返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    public bool ContainsSlot(string slotId)
    {
        if (string.IsNullOrWhiteSpace(slotId))
        {
            return false;
        }

        lock (_syncRoot)
        {
            return _slots.ContainsKey(slotId);
        }
    }

    /// <summary>按标识与期望文档类型获取已注册的守卫槽位。</summary>
    /// <typeparam name="T">期望的文档业务模型类型。</typeparam>
    /// <param name="slotId">目标槽位标识。</param>
    /// <returns>对应的强类型 <see cref="IGuardedDocumentSlot{T}" /> 实例。</returns>
    /// <exception cref="KeyNotFoundException">未找到指定槽位时抛出。</exception>
    /// <exception cref="InvalidOperationException">槽位注册的文档类型与 <typeparamref name="T" /> 不匹配时抛出。</exception>
    public IGuardedDocumentSlot<T> GetSlot<T>(string slotId)
        where T : class
    {
        var registration = GetRegistrationOrThrow(slotId);
        if (registration.Adapter is GuardedSlotAdapter<T> typed)
        {
            return typed.Slot;
        }

        throw new InvalidOperationException(
            $"Save slot '{slotId}' is registered for type '{registration.Adapter.DocumentType.FullName}', not '{typeof(T).FullName}'.");
    }

    /// <summary>尝试按标识与期望文档类型获取已注册的守卫槽位。</summary>
    /// <typeparam name="T">期望的文档业务模型类型。</typeparam>
    /// <param name="slotId">目标槽位标识。</param>
    /// <param name="slot">成功时输出强类型槽位实例，否则为 <see langword="null" />。</param>
    /// <returns>槽位存在且类型匹配时返回 <see langword="true" />。</returns>
    public bool TryGetSlot<T>(string slotId, [NotNullWhen(true)] out IGuardedDocumentSlot<T>? slot)
        where T : class
    {
        slot = null;
        if (string.IsNullOrWhiteSpace(slotId))
        {
            return false;
        }

        lock (_syncRoot)
        {
            if (_slots.TryGetValue(slotId, out var registration) &&
                registration.Adapter is GuardedSlotAdapter<T> typed)
            {
                slot = typed.Slot;
                return true;
            }
        }

        return false;
    }

    /// <summary>获取指定槽位最近一次观察到的文档加载状态。</summary>
    /// <param name="slotId">目标槽位标识。</param>
    /// <returns>槽位当前状态。</returns>
    public DocumentLoadStatus GetSlotStatus(string slotId) => GetRegistrationOrThrow(slotId).Adapter.Status;

    /// <summary>获取指定槽位最近一次有效加载或保存的文档实例。</summary>
    /// <typeparam name="T">期望的文档业务模型类型。</typeparam>
    /// <param name="slotId">目标槽位标识。</param>
    /// <returns>当前有效文档实例；缺失或无效时返回 <see langword="null" />。</returns>
    public T? GetValue<T>(string slotId)
        where T : class =>
        GetSlot<T>(slotId).Value;

    /// <summary>检查指定槽位是否处于需要确认恢复的状态。</summary>
    /// <param name="slotId">目标槽位标识。</param>
    /// <returns>处于损坏或不兼容版本状态时返回 <see langword="true" />。</returns>
    public bool SlotRequiresRecovery(string slotId) => GetRegistrationOrThrow(slotId).Adapter.RequiresRecovery;

    /// <summary>按注册顺序加载全部已注册槽位，并返回各槽位的加载状态快照。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>槽位标识到加载状态的只读字典。</returns>
    public async Task<IReadOnlyDictionary<string, DocumentLoadStatus>> LoadAllAsync(
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();

        (string Id, SlotRegistration Registration)[] snapshot;
        lock (_syncRoot)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            snapshot = new (string, SlotRegistration)[_slotOrder.Count];
            for (var i = 0; i < _slotOrder.Count; i++)
            {
                var id = _slotOrder[i];
                snapshot[i] = (id, _slots[id]);
            }
        }

        var results = new Dictionary<string, DocumentLoadStatus>(snapshot.Length, StringComparer.Ordinal);
        for (var i = 0; i < snapshot.Length; i++)
        {
            var (id, registration) = snapshot[i];
            results[id] = await registration.LoadAsync(cancellationToken).ConfigureAwait(false);
        }

        return results;
    }

    /// <summary>异步加载指定命名槽位并刷新其观察状态与指纹。</summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <param name="slotId">目标槽位标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>完整的文档加载结果。</returns>
    public async Task<DocumentLoadResult<T>> LoadSlotAsync<T>(
        string slotId,
        CancellationToken cancellationToken = default)
        where T : class
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var registration = GetRegistrationOrThrow(slotId);
        var typed = RequireTypedAdapter<T>(slotId, registration);
        using var lease = await registration.AcquireGateAsync(cancellationToken).ConfigureAwait(false);
        var loaded = await typed.Slot.LoadAsync(cancellationToken).ConfigureAwait(false);
        registration.IncrementStateVersion();
        return loaded;
    }

    /// <summary>依据指定命名槽位最近一次观察到的指纹执行受保护保存。</summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <param name="slotId">目标槽位标识。</param>
    /// <param name="data">待写入的业务文档实例。</param>
    /// <param name="confirmRecovery">已明确确认覆盖损坏或不兼容旧档时传 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>保存结果。</returns>
    public async Task<DocumentSaveResult> SaveSlotAsync<T>(
        string slotId,
        T data,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
        where T : class
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(data);
        var registration = GetRegistrationOrThrow(slotId);
        var typed = RequireTypedAdapter<T>(slotId, registration);
        if (!CanSaveSlot(slotId))
        {
            return new DocumentSaveResult(
                DocumentSaveStatus.WriteFailed,
                Fingerprint: registration.Adapter.ObservedFingerprint,
                Error: new InvalidOperationException($"Save for slot '{slotId}' was rejected by CanSaveSlotPredicate."));
        }

        using var lease = await registration.AcquireGateAsync(cancellationToken).ConfigureAwait(false);
        var result = await typed.Slot.SaveAsync(data, confirmRecovery, cancellationToken).ConfigureAwait(false);
        if (result.Status == DocumentSaveStatus.Saved)
        {
            registration.IncrementWriteVersion();
        }

        return result;
    }

    /// <summary>在确认槽位指纹未发生外部变更后安全删除指定命名槽位；若槽位已缺失则视为成功无操作。</summary>
    /// <param name="slotId">目标槽位标识。</param>
    /// <param name="confirmRecovery">已明确确认清理损坏或不兼容文档时传 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>删除结果。</returns>
    public async Task<DocumentDeleteResult> DeleteSlotAsync(
        string slotId,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var registration = GetRegistrationOrThrow(slotId);
        using var lease = await registration.AcquireGateAsync(cancellationToken).ConfigureAwait(false);
        var result = await DeleteObservedCoreLockedAsync(registration, confirmRecovery, cancellationToken)
            .ConfigureAwait(false);
        if (result.Succeeded)
        {
            registration.IncrementStateVersion();
            RemovePendingCleanupForRegistration(slotId, registration);
        }

        return result;
    }

    /// <summary>
    ///     执行多槽位两阶段安全结算：先在写入主槽位前捕获待清理槽位的写入版本与观察指纹，
    ///     第一阶段受保护持久化主槽位；仅当主槽位保存成功后，第二阶段依次校验并清理
    ///     <paramref name="clearSlotIds" /> 中版本与指纹仍未发生变化的临时/断点槽位。
    ///     若某槽位在主槽位写入期间已被更新，将返回冲突并保留较新进度；
    ///     若删除本身因 I/O 失败，将登记待重试清理记录供 <see cref="RetryPendingCleanupsAsync" /> 安全重试。
    /// </summary>
    /// <typeparam name="TPrimary">主槽位文档业务模型类型。</typeparam>
    /// <param name="primarySlotId">第一阶段要提交的主槽位标识。</param>
    /// <param name="primaryData">待写入的主槽位数据。</param>
    /// <param name="clearSlotIds">第二阶段要清理的槽位标识列表（可为空）。</param>
    /// <param name="confirmRecovery">是否已确认覆盖或清理损坏/不兼容文档。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>包含主槽位保存结果与各清理槽位结果的两阶段结算结果。</returns>
    public async Task<GuardedSlotSettlementResult> SettleAsync<TPrimary>(
        string primarySlotId,
        TPrimary primaryData,
        IReadOnlyList<string>? clearSlotIds = null,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
        where TPrimary : class
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(primaryData);

        var capturedCleanups = clearSlotIds is { Count: > 0 }
            ? await CaptureCleanupSnapshotsAsync(clearSlotIds, cancellationToken).ConfigureAwait(false)
            : [];

        var primaryResult = await SaveSlotAsync(primarySlotId, primaryData, confirmRecovery, cancellationToken)
            .ConfigureAwait(false);
        if (primaryResult.Status != DocumentSaveStatus.Saved || capturedCleanups.Count == 0)
        {
            return new GuardedSlotSettlementResult(
                primaryResult,
                new Dictionary<string, DocumentDeleteResult>(StringComparer.Ordinal));
        }

        // 主槽位提交成功后立即为仍处于激活态的槽位登记待清理记录：
        // - 若槽位已注销或已被新注册替代，绝不为旧注册回填过期记录；
        // - 同一注册按 WriteVersion 比较，跨注册按单调递增的 RegistrationId 优先保留新注册记录。
        lock (_syncRoot)
        {
            for (var i = 0; i < capturedCleanups.Count; i++)
            {
                var (cleanupId, registration, expected) = capturedCleanups[i];
                if (!_slots.TryGetValue(cleanupId, out var activeRegistration) ||
                    !ReferenceEquals(activeRegistration, registration))
                {
                    continue;
                }

                if (!_pendingCleanups.TryGetValue(cleanupId, out var existing) ||
                    ShouldSupersedePendingCleanup(existing, expected))
                {
                    _pendingCleanups[cleanupId] = expected;
                }
            }
        }

        var cleanupResults = new Dictionary<string, DocumentDeleteResult>(capturedCleanups.Count, StringComparer.Ordinal);
        for (var i = 0; i < capturedCleanups.Count; i++)
        {
            var (cleanupId, registration, expected) = capturedCleanups[i];
            cleanupResults[cleanupId] = await CleanupSettledSlotAsync(
                cleanupId,
                registration,
                expected,
                confirmRecovery,
                cancellationToken).ConfigureAwait(false);
        }

        return new GuardedSlotSettlementResult(primaryResult, cleanupResults);
    }

    private static bool ShouldSupersedePendingCleanup(PendingCleanupRecord existing, PendingCleanupRecord candidate) =>
        ReferenceEquals(existing.Registration, candidate.Registration)
            ? candidate.WriteVersion >= existing.WriteVersion
            : candidate.Registration.RegistrationId > existing.Registration.RegistrationId;

    private async Task<List<(string SlotId, SlotRegistration Registration, PendingCleanupRecord Expected)>>
        CaptureCleanupSnapshotsAsync(IReadOnlyList<string> clearSlotIds, CancellationToken cancellationToken)
    {
        var captured = new List<(string, SlotRegistration, PendingCleanupRecord)>(clearSlotIds.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < clearSlotIds.Count; i++)
        {
            var cleanupId = clearSlotIds[i];
            if (string.IsNullOrWhiteSpace(cleanupId) || !seen.Add(cleanupId))
            {
                continue;
            }

            var registration = GetRegistrationOrThrow(cleanupId);
            using var lease = await registration.AcquireGateAsync(cancellationToken).ConfigureAwait(false);
            captured.Add((
                cleanupId,
                registration,
                new PendingCleanupRecord(registration, registration.WriteVersion, registration.Adapter.ObservedFingerprint)));
        }

        return captured;
    }

    private async Task<DocumentDeleteResult> CleanupSettledSlotAsync(
        string cleanupId,
        SlotRegistration registration,
        PendingCleanupRecord expected,
        bool confirmRecovery,
        CancellationToken cancellationToken)
    {
        if (!IsActiveRegistration(cleanupId, registration))
        {
            RemovePendingCleanupIfMatches(cleanupId, expected);
            return new DocumentDeleteResult(Succeeded: false) { Conflict = true };
        }

        using var lease = await registration.AcquireGateAsync(cancellationToken).ConfigureAwait(false);
        if (!IsActiveRegistration(cleanupId, registration) ||
            registration.WriteVersion != expected.WriteVersion ||
            !string.Equals(registration.Adapter.ObservedFingerprint, expected.ExpectedFingerprint, StringComparison.Ordinal))
        {
            RemovePendingCleanupIfMatches(cleanupId, expected);
            return new DocumentDeleteResult(Succeeded: false) { Conflict = true };
        }

        var deleteResult = await DeleteObservedCoreLockedAsync(registration, confirmRecovery, cancellationToken)
            .ConfigureAwait(false);
        if (deleteResult.Succeeded)
        {
            RemovePendingCleanupIfMatches(cleanupId, expected);
        }

        return deleteResult;
    }

    private bool IsActiveRegistration(string slotId, SlotRegistration registration)
    {
        lock (_syncRoot)
        {
            return _slots.TryGetValue(slotId, out var current) && ReferenceEquals(current, registration);
        }
    }

    private void RemovePendingCleanupIfMatches(string cleanupId, PendingCleanupRecord expected)
    {
        lock (_syncRoot)
        {
            if (_pendingCleanups.TryGetValue(cleanupId, out var current) &&
                ReferenceEquals(current.Registration, expected.Registration) &&
                current.WriteVersion == expected.WriteVersion &&
                string.Equals(current.ExpectedFingerprint, expected.ExpectedFingerprint, StringComparison.Ordinal))
            {
                _pendingCleanups.Remove(cleanupId);
            }
        }
    }

    /// <summary>
    ///     仅当各待清理槽位的注册实例、写入版本与观察指纹仍与结算记录一致时，安全重试所有待清理槽位的删除；
    ///     若某槽位已被注销或替换，将自动剪除过期记录；若已被重新写入新进度，则返回冲突并保留新进度。
    /// </summary>
    /// <param name="confirmRecovery">已明确确认清理损坏或不兼容文档时传 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>各待清理槽位的重试删除结果映射。</returns>
    public async Task<IReadOnlyDictionary<string, DocumentDeleteResult>> RetryPendingCleanupsAsync(
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        KeyValuePair<string, PendingCleanupRecord>[] snapshot;
        lock (_syncRoot)
        {
            snapshot = [.. _pendingCleanups];
        }

        var results = new Dictionary<string, DocumentDeleteResult>(snapshot.Length, StringComparer.Ordinal);
        for (var i = 0; i < snapshot.Length; i++)
        {
            var (slotId, pending) = snapshot[i];
            if (!TryGetRegistration(slotId, out var registration) ||
                !ReferenceEquals(registration, pending.Registration))
            {
                RemovePendingCleanupIfMatches(slotId, pending);
                continue;
            }

            using var lease = await registration.AcquireGateAsync(cancellationToken).ConfigureAwait(false);
            if (!IsActiveRegistration(slotId, registration) ||
                registration.WriteVersion != pending.WriteVersion ||
                !string.Equals(registration.Adapter.ObservedFingerprint, pending.ExpectedFingerprint, StringComparison.Ordinal))
            {
                results[slotId] = new DocumentDeleteResult(Succeeded: false) { Conflict = true };
                continue;
            }

            var result = await DeleteObservedCoreLockedAsync(registration, confirmRecovery, cancellationToken)
                .ConfigureAwait(false);
            if (result.Succeeded)
            {
                RemovePendingCleanupIfMatches(slotId, pending);
            }

            results[slotId] = result;
        }

        return results;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        DisposeSyncResources();
    }

    private void DisposeSyncResources()
    {
        SlotRegistration[] registrations;
        CoalescingSlotState[] coalescers;
        lock (_syncRoot)
        {
            if (_disposed)
            {
                return;
            }

            _disposing = true;
            _disposed = true;
            registrations = [.. _slots.Values];
            coalescers = [.. _coalescers.Values];
            _slots.Clear();
            _slotOrder.Clear();
            _pendingCleanups.Clear();
            _coalescers.Clear();
        }

        for (var i = 0; i < coalescers.Length; i++)
        {
            coalescers[i].DisposeSync();
        }

        for (var i = 0; i < registrations.Length; i++)
        {
            registrations[i].Close(disposeAdapter: registrations[i].OwnsSlot);
        }
    }

    private void RemovePendingCleanupForRegistration(string slotId, SlotRegistration registration)
    {
        lock (_syncRoot)
        {
            if (_pendingCleanups.TryGetValue(slotId, out var existing) &&
                ReferenceEquals(existing.Registration, registration))
            {
                _pendingCleanups.Remove(slotId);
            }
        }
    }

    private SlotRegistration GetRegistrationOrThrow(string slotId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slotId);
        if (TryGetRegistration(slotId, out var registration))
        {
            return registration;
        }

        throw new KeyNotFoundException($"Save slot '{slotId}' is not registered.");
    }

    private bool TryGetRegistration(string slotId, [NotNullWhen(true)] out SlotRegistration? registration)
    {
        lock (_syncRoot)
        {
            return _slots.TryGetValue(slotId, out registration);
        }
    }

    private static GuardedSlotAdapter<T> RequireTypedAdapter<T>(string slotId, SlotRegistration registration)
        where T : class
    {
        if (registration.Adapter is GuardedSlotAdapter<T> typed)
        {
            return typed;
        }

        throw new InvalidOperationException(
            $"Save slot '{slotId}' is registered for type '{registration.Adapter.DocumentType.FullName}', not '{typeof(T).FullName}'.");
    }

    private static Task<DocumentDeleteResult> DeleteObservedCoreLockedAsync(
        SlotRegistration registration,
        bool confirmRecovery,
        CancellationToken cancellationToken)
    {
        if (registration.Adapter.Status == DocumentLoadStatus.Missing)
        {
            return Task.FromResult(new DocumentDeleteResult(Succeeded: true));
        }

        return registration.Adapter.DeleteObservedAsync(confirmRecovery, cancellationToken);
    }

    private readonly record struct PendingCleanupRecord(
        SlotRegistration Registration,
        long WriteVersion,
        string? ExpectedFingerprint);

    private interface IGuardedSlotAdapter : IDisposable
    {
        Type DocumentType
        {
            get;
        }
        DocumentLoadStatus Status
        {
            get;
        }
        bool RequiresRecovery
        {
            get;
        }
        string? ObservedFingerprint
        {
            get;
        }
        Task<DocumentLoadStatus> LoadAsync(CancellationToken cancellationToken);
        Task<DocumentDeleteResult> DeleteObservedAsync(bool confirmRecovery, CancellationToken cancellationToken);
    }

    private sealed class GuardedSlotAdapter<T>(IGuardedDocumentSlot<T> slot) : IGuardedSlotAdapter
        where T : class
    {
        /// <summary>获取包装的底层守卫文档槽位。</summary>
        public IGuardedDocumentSlot<T> Slot { get; } = slot;
        /// <inheritdoc />
        public Type DocumentType => typeof(T);
        /// <inheritdoc />
        public DocumentLoadStatus Status => Slot.Status;
        /// <inheritdoc />
        public bool RequiresRecovery => Slot.Observed is { RequiresRecoveryConfirmation: true };
        /// <inheritdoc />
        public string? ObservedFingerprint => Slot.Observed?.Fingerprint;

        /// <inheritdoc />
        public async Task<DocumentLoadStatus> LoadAsync(CancellationToken cancellationToken)
        {
            var result = await Slot.LoadAsync(cancellationToken).ConfigureAwait(false);
            return result.Status;
        }

        /// <inheritdoc />
        public Task<DocumentDeleteResult> DeleteObservedAsync(bool confirmRecovery, CancellationToken cancellationToken) =>
            Slot.DeleteObservedAsync(confirmRecovery, cancellationToken);

        /// <inheritdoc />
        public void Dispose() => Slot.Dispose();
    }

    private sealed class SlotRegistration(long registrationId, IGuardedSlotAdapter adapter, bool ownsSlot)
    {
        private readonly Lock _stateLock = new();
        private readonly SemaphoreSlim _gate = new(1, 1);
        private long _writeVersion;
        private long _stateVersion;
        private int _inFlightCount;
        private bool _closed;
        private bool _gateDisposed;
        private bool _disposeAdapterOnDrain;

        /// <summary>获取工作流范围内单调递增的槽位注册代际标识。</summary>
        public long RegistrationId { get; } = registrationId;
        /// <summary>获取槽位类型擦除适配器。</summary>
        public IGuardedSlotAdapter Adapter { get; } = adapter;
        /// <summary>获取工作流释放时是否同时释放底层槽位。</summary>
        public bool OwnsSlot { get; } = ownsSlot;
        /// <summary>获取槽位单调递增的写入版本号。</summary>
        public long WriteVersion => Volatile.Read(ref _writeVersion);
        /// <summary>获取槽位单调递增的观测状态版本号（加载、保存与删除均递增）。</summary>
        public long StateVersion => Volatile.Read(ref _stateVersion);

        /// <summary>递增槽位写入版本号与状态版本号以标记最新写入代际。</summary>
        public void IncrementWriteVersion()
        {
            Interlocked.Increment(ref _writeVersion);
            Interlocked.Increment(ref _stateVersion);
        }

        /// <summary>递增槽位状态版本号以标记最新加载或删除观测代际。</summary>
        public void IncrementStateVersion() => Interlocked.Increment(ref _stateVersion);

        /// <summary>获取槽位异步互斥门闸租约并在排空后安全释放。</summary>
        public async Task<GateLease> AcquireGateAsync(CancellationToken cancellationToken)
        {
            lock (_stateLock)
            {
                if (_closed)
                {
                    throw new ObjectDisposedException(nameof(GuardedSaveWorkflow), "The target save slot has been unregistered or disposed.");
                }

                _inFlightCount++;
            }

            try
            {
                await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                ReleaseInFlight();
                throw;
            }

            return new GateLease(this);
        }

        /// <summary>在槽位互斥门闸保护下加载文档并刷新观察状态。</summary>
        public async Task<DocumentLoadStatus> LoadAsync(CancellationToken cancellationToken)
        {
            var (status, _, _) = await LoadWithSnapshotAsync(cancellationToken).ConfigureAwait(false);
            return status;
        }

        /// <summary>在槽位互斥门闸保护下加载文档并返回加载状态、观测状态版本号与观察指纹。</summary>
        public async Task<(DocumentLoadStatus Status, long StateVersion, string? ObservedFingerprint)> LoadWithSnapshotAsync(
            CancellationToken cancellationToken)
        {
            using var lease = await AcquireGateAsync(cancellationToken).ConfigureAwait(false);
            var status = await Adapter.LoadAsync(cancellationToken).ConfigureAwait(false);
            var version = Interlocked.Increment(ref _stateVersion);
            return (status, version, Adapter.ObservedFingerprint);
        }

        /// <summary>关闭槽位准入并在全部在途操作完成后延迟释放门闸与适配器。</summary>
        public void Close(bool disposeAdapter)
        {
            var shouldDisposeNow = false;
            var shouldDisposeAdapterNow = false;
            lock (_stateLock)
            {
                _closed = true;
                if (disposeAdapter)
                {
                    _disposeAdapterOnDrain = true;
                }

                if (_inFlightCount == 0 && !_gateDisposed)
                {
                    _gateDisposed = true;
                    shouldDisposeNow = true;
                    shouldDisposeAdapterNow = _disposeAdapterOnDrain;
                }
            }

            if (shouldDisposeNow)
            {
                _gate.Dispose();
                if (shouldDisposeAdapterNow)
                {
                    Adapter.Dispose();
                }
            }
        }

        private void ReleaseGateAndInFlight()
        {
            _gate.Release();
            ReleaseInFlight();
        }

        private void ReleaseInFlight()
        {
            var shouldDisposeNow = false;
            var shouldDisposeAdapterNow = false;
            lock (_stateLock)
            {
                _inFlightCount--;
                if (_inFlightCount == 0 && _closed && !_gateDisposed)
                {
                    _gateDisposed = true;
                    shouldDisposeNow = true;
                    shouldDisposeAdapterNow = _disposeAdapterOnDrain;
                }
            }

            if (shouldDisposeNow)
            {
                _gate.Dispose();
                if (shouldDisposeAdapterNow)
                {
                    Adapter.Dispose();
                }
            }
        }

        /// <summary>单槽位互斥门闸的释放租约，在离开作用域时归还信号量并在排空后延迟释放底层门闸。</summary>
        internal sealed class GateLease(SlotRegistration owner) : IDisposable
        {
            private int _released;

            /// <inheritdoc />
            public void Dispose()
            {
                if (Interlocked.Exchange(ref _released, 1) == 0)
                {
                    owner.ReleaseGateAndInFlight();
                }
            }
        }
    }
}
