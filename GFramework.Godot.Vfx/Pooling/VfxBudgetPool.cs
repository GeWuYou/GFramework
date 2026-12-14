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
public sealed class VfxBudgetPool
{
    private readonly SlotState[] _slots;
    private readonly Dictionary<string, VfxEffectPolicy> _policies = new(StringComparer.Ordinal);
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
    ///     注册或更新一类特效的预算策略。
    /// </summary>
    /// <param name="policy">特效策略定义。</param>
    /// <exception cref="ArgumentNullException"><paramref name="policy" /> 为 <see langword="null" /> 时抛出。</exception>
    public void RegisterPolicy(VfxEffectPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        policy.Validate(nameof(policy));
        _policies[policy.EffectId] = policy;
    }

    /// <summary>
    ///     回收所有到期时间小于等于 <paramref name="nowMsec" /> 的活跃槽位。
    /// </summary>
    /// <param name="nowMsec">当前单调时钟毫秒值。</param>
    /// <returns>本次被回收的槽位下标数组。</returns>
    public int[] ExpireAt(ulong nowMsec)
    {
        var expired = new List<int>();
        for (var i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].Active && _slots[i].ExpiresAtMsec <= nowMsec)
            {
                _slots[i] = default;
                expired.Add(i);
            }
        }

        return expired.ToArray();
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
        if (string.IsNullOrWhiteSpace(request.EffectId))
        {
            return VfxBudgetDecision.Rejected;
        }

        _ = ExpireAt(nowMsec);

        var clampedDensity = float.IsFinite(density) ? Math.Clamp(density, 0f, 1f) : 0f;
        var hasPolicy = _policies.TryGetValue(request.EffectId, out var policy);
        var priority = request.PriorityOverride ?? policy?.Priority ?? 0;

        if (hasPolicy && IsCoolingDown(policy!, nowMsec, clampedDensity))
        {
            return VfxBudgetDecision.Rejected;
        }

        var (slotIndex, preempted) = SelectSlot(request.EffectId, policy, priority);
        if (slotIndex < 0)
        {
            return VfxBudgetDecision.Rejected;
        }

        var durationSec = ResolveDuration(request.DurationOverrideSeconds, policy);
        var intensity = ResolveIntensity(request.Intensity, clampedDensity, reducedMotion, policy);
        var durationMsec = (ulong)Math.Max(1d, Math.Round(durationSec * 1000d, MidpointRounding.AwayFromZero));
        var expiresAt = SaturatingAdd(nowMsec, durationMsec);

        _slots[slotIndex] = new SlotState(
            Active: true,
            EffectId: request.EffectId,
            Priority: priority,
            ExpiresAtMsec: expiresAt,
            Sequence: ++_sequence);
        _lastSpawnMsec[request.EffectId] = nowMsec;

        return new VfxBudgetDecision(
            Admitted: true,
            SlotIndex: slotIndex,
            Preempted: preempted,
            EffectiveDurationSeconds: durationSec,
            EffectiveIntensity: intensity);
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

    private bool IsCoolingDown(VfxEffectPolicy policy, ulong nowMsec, float density)
    {
        var added = (ulong)Math.Round(policy.MaxDensityAddedIntervalMsec * (double)density, MidpointRounding.AwayFromZero);
        var effectiveInterval = SaturatingAdd(policy.MinIntervalMsec, added);
        if (effectiveInterval == 0UL || !_lastSpawnMsec.TryGetValue(policy.EffectId, out var last))
        {
            return false;
        }

        return nowMsec >= last && (nowMsec - last) < effectiveInterval;
    }

    private (int SlotIndex, bool Preempted) SelectSlot(string effectId, VfxEffectPolicy? policy, int priority)
    {
        if (policy is not null && policy.MaxConcurrent > 0)
        {
            var sameCount = 0;
            var oldestSameSlot = -1;
            var oldestSameSeq = ulong.MaxValue;
            for (var i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].Active && string.Equals(_slots[i].EffectId, effectId, StringComparison.Ordinal))
                {
                    sameCount++;
                    if (_slots[i].Sequence < oldestSameSeq)
                    {
                        oldestSameSeq = _slots[i].Sequence;
                        oldestSameSlot = i;
                    }
                }
            }

            if (sameCount >= policy.MaxConcurrent)
            {
                return oldestSameSlot >= 0 ? (oldestSameSlot, true) : (-1, false);
            }
        }

        for (var i = 0; i < _slots.Length; i++)
        {
            if (!_slots[i].Active)
            {
                return (i, false);
            }
        }

        var victim = -1;
        for (var i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].Priority > priority)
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

        return victim >= 0 ? (victim, true) : (-1, false);
    }

    private static float ResolveDuration(float? overrideSeconds, VfxEffectPolicy? policy)
    {
        if (overrideSeconds is { } ov && float.IsFinite(ov) && ov > 0f)
        {
            return ov;
        }

        return policy?.DefaultDurationSeconds ?? 0.45f;
    }

    private static float ResolveIntensity(float requested, float density, bool reducedMotion, VfxEffectPolicy? policy)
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
    private readonly record struct SlotState(
        bool Active,
        string? EffectId,
        int Priority,
        ulong ExpiresAtMsec,
        ulong Sequence);
}
