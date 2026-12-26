// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace GFramework.Godot.Vfx.Pooling;

/// <summary>
///     纯托管确定性视觉特效预算治理器与槽位分配池：控制全局同时活跃特效上限、同类并发上限、
///     高密动态冷却拉长、优先级抢占与自动到期回收，不依赖任何 Godot 场景树节点。
/// </summary>
/// <remarks>
///     <para>线程安全：本类型<b>非线程安全</b>；若跨线程共享同一实例，调用方必须自行加锁同步。</para>
///     <para>失败语义：若调用方在 <see cref="TryAcquire" /> 返回准入后于下游创建或激活实例失败，必须调用 <see cref="ReleaseSlot" /> 释放槽位以免预算泄漏。</para>
/// </remarks>
public sealed class VfxBudgetPool
{
    private readonly SlotState[] _slots;
    private readonly Dictionary<string, PolicySnapshot> _policies = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ulong> _lastSpawnMsec = new(StringComparer.Ordinal);
    private ulong _sequence;

    /// <summary>
    ///     使用指定的全局最大并发槽位数初始化视觉特效预算池。
    /// </summary>
    /// <param name="maxActiveSlots">全局最大同时活跃特效槽位数（必须为正数，默认 <c>48</c>）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxActiveSlots" /> 非正数时抛出。</exception>
    public VfxBudgetPool(int maxActiveSlots = 48)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxActiveSlots);
        _slots = new SlotState[maxActiveSlots];
    }

    /// <summary>
    ///     获取全局最大槽位容量。
    /// </summary>
    public int Capacity => _slots.Length;

    /// <summary>
    ///     获取当前处于活跃状态的槽位数量。
    /// </summary>
    public int ActiveCount
    {
        get
        {
            var count = 0;
            for (var i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].Active)
                {
                    count++;
                }
            }

            return count;
        }
    }

    /// <summary>
    ///     注册或更新一类特效的预算策略（内部保存校验后的不可变快照，后续修改入参对象不会影响已注册策略）。
    /// </summary>
    /// <param name="policy">特效策略定义。</param>
    /// <exception cref="ArgumentNullException"><paramref name="policy" /> 为 <see langword="null" /> 时抛出。</exception>
    public void RegisterPolicy(VfxEffectPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        policy.Validate(nameof(policy));
        _policies[policy.EffectId] = new PolicySnapshot(
            policy.EffectId,
            policy.MaxConcurrent,
            policy.MinIntervalMsec,
            policy.MaxDensityAddedIntervalMsec,
            policy.Priority,
            policy.DefaultDurationSeconds,
            policy.RespectReducedMotion);
    }

    /// <summary>
    ///     回收所有到期时间小于等于 <paramref name="nowMsec" /> 的活跃槽位，并将被回收槽位下标写入调用方缓冲区（零堆分配）。
    /// </summary>
    /// <param name="nowMsec">当前单调时钟毫秒值。</param>
    /// <param name="expiredIndices">用于接收本次回收槽位下标的目标切片；若长度不足则只写入前 <c>expiredIndices.Length</c> 个下标（所有到期槽位仍会被回收）。</param>
    /// <returns>实际写入 <paramref name="expiredIndices" /> 的槽位数量。</returns>
    public int ExpireAt(ulong nowMsec, Span<int> expiredIndices)
    {
        var written = 0;
        for (var i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].Active && _slots[i].ExpiresAtMsec <= nowMsec)
            {
                _slots[i] = default;
                if (written < expiredIndices.Length)
                {
                    expiredIndices[written++] = i;
                }
            }
        }

        return written;
    }

    /// <summary>
    ///     回收所有到期时间小于等于 <paramref name="nowMsec" /> 的活跃槽位。
    /// </summary>
    /// <param name="nowMsec">当前单调时钟毫秒值。</param>
    /// <returns>本次被回收的槽位下标数组。</returns>
    public int[] ExpireAt(ulong nowMsec)
    {
        var buffer = _slots.Length <= 128
            ? stackalloc int[_slots.Length]
            : new int[_slots.Length];
        var count = ExpireAt(nowMsec, buffer);
        return count == 0 ? [] : buffer[..count].ToArray();
    }

    /// <summary>
    ///     尝试为特效生成请求申请一个预算槽位，执行限流、同类并发上限、高密衰减与优先级抢占。
    /// </summary>
    /// <param name="request">生成请求载荷。</param>
    /// <param name="nowMsec">当前单调时钟毫秒值。</param>
    /// <param name="density">当前战场或场景拥挤度（<c>[0, 1]</c>）。</param>
    /// <param name="reducedMotion">是否启用无障碍减少动态模式。</param>
    /// <returns>准入裁决与分配到的槽位信息。</returns>
    public VfxBudgetDecision TryAcquire(
        in VfxSpawnRequest request,
        ulong nowMsec,
        float density = 0f,
        bool reducedMotion = false)
    {
        _ = TryBeginAcquire(in request, nowMsec, density, reducedMotion, out var decision, out _);
        return decision;
    }

    /// <summary>
    ///     以事务方式尝试申请特效预算槽位，并返回用于失败回滚的快照令牌。
    /// </summary>
    /// <remarks>
    ///     返回的 <paramref name="rollback" /> 仅在本次调用之后、下一次池状态变更之前有效；若在后续池变更后再回滚旧令牌，将会覆盖较新的槽位与冷却状态。
    /// </remarks>
    /// <param name="request">生成请求载荷。</param>
    /// <param name="nowMsec">当前单调时钟毫秒值。</param>
    /// <param name="density">当前战场或场景拥挤度（<c>[0, 1]</c>）。</param>
    /// <param name="reducedMotion">是否启用无障碍减少动态模式。</param>
    /// <param name="decision">输出准入裁决与分配槽位信息。</param>
    /// <param name="rollback">输出用于回滚本次预占与冷却时间戳的快照令牌。</param>
    /// <returns>成功预占槽位时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    internal bool TryBeginAcquire(
        in VfxSpawnRequest request,
        ulong nowMsec,
        float density,
        bool reducedMotion,
        out VfxBudgetDecision decision,
        out BudgetRollbackToken rollback)
    {
        decision = VfxBudgetDecision.Rejected;
        rollback = default;
        if (string.IsNullOrWhiteSpace(request.EffectId))
        {
            return false;
        }

        _ = ExpireAt(nowMsec, []);

        var clampedDensity = float.IsFinite(density) ? Math.Clamp(density, 0f, 1f) : 0f;
        var hasPolicy = _policies.TryGetValue(request.EffectId, out var policy);
        var priority = request.PriorityOverride ?? (hasPolicy ? policy.Priority : 0);

        if (hasPolicy && IsCoolingDown(in policy, nowMsec, clampedDensity))
        {
            return false;
        }

        var (slotIndex, preempted) = SelectSlot(request.EffectId, hasPolicy ? policy : null, priority);
        if (slotIndex < 0)
        {
            return false;
        }

        var durationSec = ResolveDuration(request.DurationOverrideSeconds, hasPolicy ? policy : null);
        var intensity = ResolveIntensity(request.Intensity, clampedDensity, reducedMotion, hasPolicy ? policy : null);
        var durationMsec = (ulong)Math.Max(1d, Math.Round(durationSec * 1000d, MidpointRounding.AwayFromZero));
        var expiresAt = SaturatingAdd(nowMsec, durationMsec);
        var hadPreviousSpawn = _lastSpawnMsec.TryGetValue(request.EffectId, out var previousSpawnMsec);
        rollback = new BudgetRollbackToken(slotIndex, _slots[slotIndex], request.EffectId, hadPreviousSpawn, previousSpawnMsec);

        _slots[slotIndex] = new SlotState(
            Active: true,
            EffectId: request.EffectId,
            Priority: priority,
            ExpiresAtMsec: expiresAt,
            Sequence: ++_sequence);
        _lastSpawnMsec[request.EffectId] = nowMsec;

        decision = new VfxBudgetDecision(
            Admitted: true,
            SlotIndex: slotIndex,
            Preempted: preempted,
            EffectiveDurationSeconds: durationSec,
            EffectiveIntensity: intensity);
        return true;
    }

    /// <summary>
    ///     回滚最近一次 <see cref="TryBeginAcquire" /> 对槽位状态与同类冷却时间戳的写入。
    /// </summary>
    /// <remarks>
    ///     调用方必须保证自生成 <paramref name="rollback" /> 以来未对同一 <see cref="VfxBudgetPool" /> 实例执行其他写入或重置操作；否则旧令牌会覆盖当前池状态。
    /// </remarks>
    /// <param name="rollback">由紧邻的 <see cref="TryBeginAcquire" /> 调用返回的回滚令牌。</param>
    internal void RollbackAcquire(in BudgetRollbackToken rollback)
    {
        if ((uint)rollback.SlotIndex < (uint)_slots.Length)
        {
            _slots[rollback.SlotIndex] = rollback.PreviousSlot;
        }

        if (string.IsNullOrEmpty(rollback.EffectId))
        {
            return;
        }

        if (rollback.HadPreviousSpawn)
        {
            _lastSpawnMsec[rollback.EffectId] = rollback.PreviousSpawnMsec;
        }
        else
        {
            _lastSpawnMsec.Remove(rollback.EffectId);
        }
    }

    /// <summary>
    ///     手动释放指定下标的槽位。
    /// </summary>
    /// <param name="slotIndex">目标槽位下标。</param>
    public void ReleaseSlot(int slotIndex)
    {
        if ((uint)slotIndex < (uint)_slots.Length)
        {
            _slots[slotIndex] = default;
        }
    }

    /// <summary>
    ///     清空全部活跃槽位与限流记录（保留已注册策略）。
    /// </summary>
    public void Reset()
    {
        Array.Clear(_slots);
        _lastSpawnMsec.Clear();
        _sequence = 0UL;
    }

    private bool IsCoolingDown(in PolicySnapshot policy, ulong nowMsec, float density)
    {
        var added = (ulong)Math.Round(policy.MaxDensityAddedIntervalMsec * (double)density, MidpointRounding.AwayFromZero);
        var effectiveInterval = SaturatingAdd(policy.MinIntervalMsec, added);
        if (effectiveInterval == 0UL || !_lastSpawnMsec.TryGetValue(policy.EffectId, out var last))
        {
            return false;
        }

        return nowMsec >= last && (nowMsec - last) < effectiveInterval;
    }

    private (int SlotIndex, bool Preempted) SelectSlot(string effectId, PolicySnapshot? policy, int priority)
    {
        if (policy is { MaxConcurrent: > 0 } limited)
        {
            if (TrySelectSameEffectSlot(effectId, limited.MaxConcurrent, priority, out var sameResult))
            {
                return sameResult;
            }
        }

        for (var i = 0; i < _slots.Length; i++)
        {
            if (!_slots[i].Active)
            {
                return (i, false);
            }
        }

        var victim = FindPreemptableSlot(priority, effectIdFilter: null);
        return victim >= 0 ? (victim, true) : (-1, false);
    }

    private bool TrySelectSameEffectSlot(
        string effectId,
        int maxConcurrent,
        int priority,
        out (int SlotIndex, bool Preempted) result)
    {
        var sameCount = 0;
        for (var i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].Active && string.Equals(_slots[i].EffectId, effectId, StringComparison.Ordinal))
            {
                sameCount++;
            }
        }

        if (sameCount > maxConcurrent)
        {
            result = (-1, false);
            return true;
        }

        if (sameCount == maxConcurrent)
        {
            var victim = FindPreemptableSlot(priority, effectIdFilter: effectId);
            result = victim >= 0 ? (victim, true) : (-1, false);
            return true;
        }

        result = default;
        return false;
    }

    private int FindPreemptableSlot(int priority, string? effectIdFilter)
    {
        var victim = -1;
        for (var i = 0; i < _slots.Length; i++)
        {
            if (!_slots[i].Active || _slots[i].Priority > priority)
            {
                continue;
            }

            if (effectIdFilter is not null && !string.Equals(_slots[i].EffectId, effectIdFilter, StringComparison.Ordinal))
            {
                continue;
            }

            if (victim < 0 ||
                _slots[i].Priority < _slots[victim].Priority ||
                (_slots[i].Priority == _slots[victim].Priority && _slots[i].Sequence < _slots[victim].Sequence))
            {
                victim = i;
            }
        }

        return victim;
    }

    private static float ResolveDuration(float? overrideSeconds, PolicySnapshot? policy)
    {
        if (overrideSeconds is { } ov && float.IsFinite(ov) && ov > 0f)
        {
            return ov;
        }

        return policy?.DefaultDurationSeconds ?? 0.45f;
    }

    private static float ResolveIntensity(float requested, float density, bool reducedMotion, PolicySnapshot? policy)
    {
        var baseIntensity = float.IsFinite(requested) && requested > 0f ? requested : 1f;
        var densityScale = 1f - (0.45f * density);
        var motionScale = reducedMotion && (policy?.RespectReducedMotion ?? true) ? 0.45f : 1f;
        return MathF.Max(0.1f, baseIntensity * densityScale * motionScale);
    }

    private static ulong SaturatingAdd(ulong a, ulong b)
    {
        return b >= ulong.MaxValue - a ? ulong.MaxValue : a + b;
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct PolicySnapshot(
        string EffectId,
        int MaxConcurrent,
        ulong MinIntervalMsec,
        ulong MaxDensityAddedIntervalMsec,
        int Priority,
        float DefaultDurationSeconds,
        bool RespectReducedMotion);

    /// <summary>
    ///     预算池单个槽位的活跃占用状态快照。
    /// </summary>
    /// <param name="Active">槽位当前是否处于活跃占用状态。</param>
    /// <param name="EffectId">占用该槽位的特效标识键。</param>
    /// <param name="Priority">占用该槽位时的生效优先级。</param>
    /// <param name="ExpiresAtMsec">该槽位的单调时钟到期毫秒时间戳。</param>
    /// <param name="Sequence">用于同优先级最旧抢占判定的单调递增分配序号。</param>
    [StructLayout(LayoutKind.Auto)]
    internal readonly record struct SlotState(
        bool Active,
        string? EffectId,
        int Priority,
        ulong ExpiresAtMsec,
        ulong Sequence);

    /// <summary>
    ///     记录单次 <see cref="TryBeginAcquire" /> 修改前的槽位与冷却时间戳，用于下游节点创建或激活失败时的原子回滚。
    /// </summary>
    /// <param name="SlotIndex">本次被写入的目标槽位下标。</param>
    /// <param name="PreviousSlot">写入前该槽位的原始状态。</param>
    /// <param name="EffectId">本次请求的特效标识键。</param>
    /// <param name="HadPreviousSpawn">写入前该特效是否存在历史冷却时间戳。</param>
    /// <param name="PreviousSpawnMsec">写入前该特效的历史冷却时间戳（毫秒）。</param>
    [StructLayout(LayoutKind.Auto)]
    internal readonly record struct BudgetRollbackToken(
        int SlotIndex,
        SlotState PreviousSlot,
        string? EffectId,
        bool HadPreviousSpawn,
        ulong PreviousSpawnMsec);
}
