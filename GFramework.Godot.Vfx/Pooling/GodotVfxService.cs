// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Godot;

namespace GFramework.Godot.Vfx.Pooling;

/// <summary>
///     薄 Godot 场景树视觉特效池化服务：持有纯托管 <see cref="VfxBudgetPool" /> 并按特效标识复用 <see cref="GodotVfxInstance" /> 节点。
/// </summary>
public partial class GodotVfxService : Node
{
    private readonly VfxBudgetPool _budgetPool;
    private readonly Dictionary<string, Func<GodotVfxInstance>> _factories = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Stack<GodotVfxInstance>> _idleInstances = new(StringComparer.Ordinal);
    private readonly ActiveSlot[] _activeSlots;

    /// <summary>
    ///     使用指定全局最大并发槽位容量初始化特效池化服务。
    /// </summary>
    /// <param name="maxActiveSlots">全局最大同时活跃特效槽位数（默认 <c>48</c>）。</param>
    public GodotVfxService(int maxActiveSlots = 48)
    {
        _budgetPool = new VfxBudgetPool(maxActiveSlots);
        _activeSlots = new ActiveSlot[maxActiveSlots];
    }

    /// <summary>
    ///     获取或设置当前战场/场景拥挤度（<c>[0, 1]</c>），可直接绑定至 <c>FeedbackDensityGovernor.Density</c>。
    /// </summary>
    public float Density
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置是否启用无障碍减少动态模式。
    /// </summary>
    public bool ReducedMotion
    {
        get; set;
    }

    /// <summary>
    ///     获取底层纯托管预算池实例。
    /// </summary>
    public VfxBudgetPool BudgetPool => _budgetPool;

    /// <summary>
    ///     注册一类视觉特效的策略与节点创建工厂。
    /// </summary>
    /// <param name="policy">特效并发与限流策略。</param>
    /// <param name="factory">当空闲池为空时用于创建新实例的工厂委托。</param>
    /// <exception cref="ArgumentNullException"><paramref name="policy" /> 或 <paramref name="factory" /> 为 <see langword="null" /> 时抛出。</exception>
    public void RegisterEffect(VfxEffectPolicy policy, Func<GodotVfxInstance> factory)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(factory);
        _budgetPool.RegisterPolicy(policy);
        _factories[policy.EffectId] = factory;
    }

    /// <summary>
    ///     按策略预算尝试在指定位置生成一个池化特效实例。
    /// </summary>
    /// <param name="request">生成请求载荷。</param>
    /// <returns>成功准入并激活实例时返回 <see langword="true" />。</returns>
    public bool TrySpawn(VfxSpawnRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.EffectId) || !_factories.TryGetValue(request.EffectId, out var factory))
        {
            return false;
        }

        var now = Time.GetTicksMsec();
        RecycleExpired(now);

        var decision = _budgetPool.TryAcquire(in request, now, Density, ReducedMotion);
        if (!decision.Admitted)
        {
            return false;
        }

        if (_activeSlots[decision.SlotIndex].Instance is not null)
        {
            ReturnSlotInstance(decision.SlotIndex);
        }

        var instance = RentInstance(request.EffectId, factory);
        var posX = float.IsFinite(request.PositionX) ? request.PositionX : 0f;
        var posY = float.IsFinite(request.PositionY) ? request.PositionY : 0f;
        var rot = float.IsFinite(request.RotationRadians) ? request.RotationRadians : 0f;
        var scale = float.IsFinite(request.Scale) && request.Scale > 0f ? request.Scale : 1f;
        instance.Position = new Vector2(posX, posY);
        instance.Rotation = rot;
        instance.Scale = new Vector2(scale, scale);
        instance.Visible = true;
        instance.OnVfxActivate(request, decision.EffectiveIntensity, decision.EffectiveDurationSeconds);
        _activeSlots[decision.SlotIndex] = new ActiveSlot(request.EffectId, instance);
        return true;
    }

    /// <summary>
    ///     立即停用并归还全部活跃特效实例，重置预算池计时状态。
    /// </summary>
    public void ClearAll()
    {
        for (var i = 0; i < _activeSlots.Length; i++)
        {
            if (_activeSlots[i].Instance is not null)
            {
                ReturnSlotInstance(i);
            }
        }

        _budgetPool.Reset();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        RecycleExpired(Time.GetTicksMsec());
    }

    private void RecycleExpired(ulong nowMsec)
    {
        var expired = _budgetPool.ExpireAt(nowMsec);
        for (var i = 0; i < expired.Length; i++)
        {
            ReturnSlotInstance(expired[i]);
        }
    }

    private GodotVfxInstance RentInstance(string effectId, Func<GodotVfxInstance> factory)
    {
        if (_idleInstances.TryGetValue(effectId, out var stack) && stack.Count > 0)
        {
            return stack.Pop();
        }

        var created = factory();
        created.Visible = false;
        AddChild(created);
        return created;
    }

    private void ReturnSlotInstance(int slotIndex)
    {
        var slot = _activeSlots[slotIndex];
        _activeSlots[slotIndex] = default;
        if (slot.Instance is null || string.IsNullOrEmpty(slot.EffectId))
        {
            return;
        }

        slot.Instance.OnVfxDeactivate();
        if (!_idleInstances.TryGetValue(slot.EffectId, out var stack))
        {
            stack = new Stack<GodotVfxInstance>();
            _idleInstances[slot.EffectId] = stack;
        }

        stack.Push(slot.Instance);
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct ActiveSlot(string? EffectId, GodotVfxInstance? Instance);
}
