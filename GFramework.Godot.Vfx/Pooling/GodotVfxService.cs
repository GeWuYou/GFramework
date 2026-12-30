// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using Godot;

namespace GFramework.Godot.Vfx.Pooling;

/// <summary>
///     薄 Godot 场景树视觉特效池化服务：持有纯托管 <see cref="VfxBudgetPool" /> 并按特效标识复用 <see cref="GodotVfxInstance" /> 节点。
/// </summary>
/// <remarks>
///     <para>线程安全：本节点仅允许在所属 Godot 场景树主线程中调用，且禁止在工厂、<see cref="GodotVfxInstance.OnVfxActivate" /> 或 <see cref="GodotVfxInstance.OnVfxDeactivate" /> 回调内重入服务方法。</para>
///     <para>失败语义：若工厂抛错、返回空值、子节点未能挂载至当前节点（例如父节点处于 <c>_Ready</c> 子节点遍历阶段）或激活回调抛错，服务会回滚本次预算与冷却记录、隐藏并销毁异常实例，避免预算与可见节点泄漏；批量停用时会隔离单个实例异常以保证其余槽位继续回收。</para>
/// </remarks>
/// <param name="maxActiveSlots">全局最大同时活跃特效槽位数（必须为正数）。</param>
public partial class GodotVfxService(int maxActiveSlots) : Node
{
    private readonly VfxBudgetPool _budgetPool = new(maxActiveSlots);
    private readonly Dictionary<string, Func<GodotVfxInstance>> _factories = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Stack<GodotVfxInstance>> _idleInstances = new(StringComparer.Ordinal);
    private readonly ActiveSlot[] _activeSlots = new ActiveSlot[maxActiveSlots];
    private readonly int[] _expiredScratch = new int[maxActiveSlots];
    private double _elapsedSimMsec;
    private bool _isMutating;

    /// <summary>
    ///     使用默认容量（<c>48</c> 个并发槽位）初始化特效池化服务。
    /// </summary>
    public GodotVfxService()
        : this(48)
    {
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
    ///     获取或设置激活特效实例位置时使用的坐标系（默认 <see cref="VfxCoordinateSpace.Local" />，写入 <see cref="Node2D.Position" />；
    ///     设为 <see cref="VfxCoordinateSpace.Global" /> 时写入 <see cref="Node2D.GlobalPosition" />）。
    /// </summary>
    public VfxCoordinateSpace CoordinateSpace { get; set; } = VfxCoordinateSpace.Local;

    /// <summary>
    ///     获取或设置是否在 <see cref="_Process" /> 中自动推进特效模拟时钟并回收过期实例（默认 <see langword="true" />）；
    ///     设为 <see langword="false" /> 时可由外部暂停/顿帧时钟显式调用 <see cref="Step(double)" /> 驱动。
    /// </summary>
    public bool AutoUpdate { get; set; } = true;

    /// <summary>
    ///     获取当前已累计的特效模拟时长（秒）。
    /// </summary>
    public double ElapsedSimulationSeconds => _elapsedSimMsec / 1000.0;

    /// <summary>
    ///     获取全局最大活跃特效槽位容量。
    /// </summary>
    public int Capacity => _budgetPool.Capacity;

    /// <summary>
    ///     获取当前处于活跃状态的特效槽位数。
    /// </summary>
    public int ActiveCount => _budgetPool.ActiveCount;

    /// <summary>
    ///     注册一类视觉特效的策略与节点创建工厂。
    /// </summary>
    /// <param name="policy">特效并发与限流策略。</param>
    /// <param name="factory">当空闲池为空时用于创建新实例的工厂委托。</param>
    /// <exception cref="ArgumentNullException"><paramref name="policy" /> 或 <paramref name="factory" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="InvalidOperationException">在特效生命周期回调中重入调用时抛出。</exception>
    public void RegisterEffect(VfxEffectPolicy policy, Func<GodotVfxInstance> factory)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(factory);
        EnsureNotMutating();

        _isMutating = true;
        try
        {
            _budgetPool.RegisterPolicy(policy);
            _factories[policy.EffectId] = factory;
        }
        finally
        {
            _isMutating = false;
        }
    }

    /// <summary>
    ///     按策略预算尝试在指定位置生成一个池化特效实例。
    /// </summary>
    /// <param name="request">生成请求载荷。</param>
    /// <returns>成功准入、挂载并激活实例时返回 <see langword="true" />；被预算拒绝或子节点当前无法挂载时返回 <see langword="false" />。</returns>
    /// <exception cref="InvalidOperationException">在特效生命周期回调中重入调用时抛出。</exception>
    public bool TrySpawn(VfxSpawnRequest request)
    {
        EnsureNotMutating();
        if (string.IsNullOrWhiteSpace(request.EffectId) || !_factories.TryGetValue(request.EffectId, out var factory))
        {
            return false;
        }

        _isMutating = true;
        try
        {
            var now = CurrentClockMsec();
            RecycleExpiredCore(now);

            if (!_budgetPool.TryBeginAcquire(in request, now, Density, ReducedMotion, out var decision, out var rollback))
            {
                return false;
            }

            if (!TryRentAndActivate(in request, factory, in decision, in rollback, out var instance))
            {
                return false;
            }

            var previousSlot = _activeSlots[decision.SlotIndex];
            _activeSlots[decision.SlotIndex] = new ActiveSlot(request.EffectId, instance);
            if (previousSlot.Instance is not null)
            {
                List<Exception>? evictionErrors = null;
                DeactivateAndReturn(previousSlot, ref evictionErrors);
                if (evictionErrors is { Count: > 0 })
                {
                    GD.PushError($"[GFramework.Godot.Vfx] Failed to deactivate preempted VFX '{previousSlot.EffectId}': {evictionErrors[0]}");
                }
            }

            return true;
        }
        finally
        {
            _isMutating = false;
        }
    }

    /// <summary>
    ///     立即停用并归还全部活跃特效实例，重置预算池计时状态。
    /// </summary>
    /// <exception cref="InvalidOperationException">在特效生命周期回调中重入调用时抛出。</exception>
    public void ClearAll()
    {
        EnsureNotMutating();
        _isMutating = true;
        List<Exception>? errors = null;
        try
        {
            for (var i = 0; i < _activeSlots.Length; i++)
            {
                if (_activeSlots[i].Instance is not null)
                {
                    var slot = _activeSlots[i];
                    _activeSlots[i] = default;
                    DeactivateAndReturn(slot, ref errors);
                }
            }
        }
        finally
        {
            _budgetPool.Reset();
            _isMutating = false;
        }

        RethrowIfAny(errors);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (!AutoUpdate)
        {
            return;
        }

        Step(delta);
    }

    /// <summary>
    ///     使用外部已缩放的模拟帧时间增量推进特效时钟并回收所有已过期实例（适合与顿帧/暂停时钟精确同步）。
    /// </summary>
    /// <param name="scaledDelta">经时间缩放/顿帧调节后的帧增量（秒）。</param>
    public void Step(double scaledDelta)
    {
        _elapsedSimMsec = AdvanceSimulationMsec(_elapsedSimMsec, scaledDelta);

        if (_isMutating)
        {
            return;
        }

        _isMutating = true;
        try
        {
            RecycleExpiredCore(CurrentClockMsec());
        }
        catch (Exception ex)
        {
            GD.PushError($"[GFramework.Godot.Vfx] Failed while recycling expired VFX instances: {ex}");
        }
        finally
        {
            _isMutating = false;
        }
    }

    /// <summary>
    ///     推进模拟时钟毫秒累计值（纯托管可测试辅助）。
    /// </summary>
    /// <param name="currentMsec">当前累计毫秒数。</param>
    /// <param name="scaledDeltaSeconds">帧增量时间（秒）。</param>
    /// <returns>更新后的累计毫秒数。</returns>
    internal static double AdvanceSimulationMsec(double currentMsec, double scaledDeltaSeconds)
    {
        if (!double.IsFinite(scaledDeltaSeconds) || scaledDeltaSeconds <= 0d)
        {
            return currentMsec;
        }

        return currentMsec + (scaledDeltaSeconds * 1000d);
    }

    /// <summary>
    ///     判断给定坐标系枚举是否应写入世界坐标 <see cref="Node2D.GlobalPosition" />（纯托管可测试辅助）。
    /// </summary>
    /// <param name="coordinateSpace">坐标系枚举。</param>
    /// <returns>使用世界坐标返回 <see langword="true" />。</returns>
    internal static bool ShouldUseGlobalPosition(VfxCoordinateSpace coordinateSpace) =>
        coordinateSpace == VfxCoordinateSpace.Global;

    private ulong CurrentClockMsec()
    {
        return _elapsedSimMsec >= 0d ? (ulong)_elapsedSimMsec : 0UL;
    }

    private void EnsureNotMutating()
    {
        if (_isMutating)
        {
            throw new InvalidOperationException("Re-entrant calls into GodotVfxService from VFX lifecycle or factory callbacks are not supported.");
        }
    }

    private void RecycleExpiredCore(ulong nowMsec)
    {
        var expiredCount = _budgetPool.ExpireAt(nowMsec, _expiredScratch);
        List<Exception>? errors = null;
        for (var i = 0; i < expiredCount; i++)
        {
            var index = _expiredScratch[i];
            var slot = _activeSlots[index];
            _activeSlots[index] = default;
            if (slot.Instance is not null)
            {
                DeactivateAndReturn(slot, ref errors);
            }
        }

        RethrowIfAny(errors);
    }

    private bool TryRentAndActivate(
        in VfxSpawnRequest request,
        Func<GodotVfxInstance> factory,
        in VfxBudgetDecision decision,
        in VfxBudgetPool.BudgetRollbackToken rollback,
        out GodotVfxInstance instance)
    {
        GodotVfxInstance? rented = null;
        try
        {
            rented = RentOrCreateInstance(request.EffectId, factory);
            if (rented is null)
            {
                _budgetPool.RollbackAcquire(in rollback);
                instance = null!;
                return false;
            }

            ApplyTransformAndActivate(rented, in request, in decision, CoordinateSpace);
            instance = rented;
            return true;
        }
        catch
        {
            if (rented is not null)
            {
                DiscardInstance(rented);
            }

            _budgetPool.RollbackAcquire(in rollback);
            throw;
        }
    }

    private GodotVfxInstance? RentOrCreateInstance(string effectId, Func<GodotVfxInstance> factory)
    {
        if (_idleInstances.TryGetValue(effectId, out var stack))
        {
            while (stack.Count > 0)
            {
                var candidate = stack.Pop();
                if (GodotObject.IsInstanceValid(candidate) && !candidate.IsQueuedForDeletion())
                {
                    return candidate;
                }
            }
        }

        var created = factory() ?? throw new InvalidOperationException($"VFX factory for '{effectId}' returned null.");
        created.Visible = false;
        AddChild(created);
        if (!ReferenceEquals(created.GetParent(), this))
        {
            DiscardInstance(created);
            return null;
        }

        return created;
    }

    private static void ApplyTransformAndActivate(
        GodotVfxInstance instance,
        in VfxSpawnRequest request,
        in VfxBudgetDecision decision,
        VfxCoordinateSpace coordinateSpace)
    {
        var posX = float.IsFinite(request.PositionX) ? request.PositionX : 0f;
        var posY = float.IsFinite(request.PositionY) ? request.PositionY : 0f;
        var rot = float.IsFinite(request.RotationRadians) ? request.RotationRadians : 0f;
        var scale = float.IsFinite(request.Scale) && request.Scale > 0f ? request.Scale : 1f;
        var pos = new Vector2(posX, posY);
        if (ShouldUseGlobalPosition(coordinateSpace))
        {
            instance.GlobalPosition = pos;
        }
        else
        {
            instance.Position = pos;
        }

        instance.Rotation = rot;
        instance.Scale = new Vector2(scale, scale);
        instance.Visible = true;
        instance.OnVfxActivate(request, decision.EffectiveIntensity, decision.EffectiveDurationSeconds);
    }

    private void DeactivateAndReturn(ActiveSlot slot, ref List<Exception>? errors)
    {
        if (slot.Instance is null || string.IsNullOrEmpty(slot.EffectId) || !GodotObject.IsInstanceValid(slot.Instance))
        {
            return;
        }

        try
        {
            slot.Instance.OnVfxDeactivate();
            if (!GodotObject.IsInstanceValid(slot.Instance) || slot.Instance.IsQueuedForDeletion())
            {
                return;
            }

            slot.Instance.Visible = false;
            if (!_idleInstances.TryGetValue(slot.EffectId, out var stack))
            {
                stack = new Stack<GodotVfxInstance>();
                _idleInstances[slot.EffectId] = stack;
            }

            stack.Push(slot.Instance);
        }
        catch (Exception ex)
        {
            DiscardInstance(slot.Instance);
            errors ??= [];
            errors.Add(ex);
        }
    }

    private static void DiscardInstance(GodotVfxInstance instance)
    {
        if (!GodotObject.IsInstanceValid(instance))
        {
            return;
        }

        instance.Visible = false;
        instance.GetParent()?.RemoveChild(instance);
        instance.QueueFree();
    }

    private static void RethrowIfAny(List<Exception>? errors)
    {
        if (errors is null || errors.Count == 0)
        {
            return;
        }

        if (errors.Count == 1)
        {
            ExceptionDispatchInfo.Capture(errors[0]).Throw();
        }

        throw new AggregateException("One or more VFX instances failed during deactivation.", errors);
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct ActiveSlot(string? EffectId, GodotVfxInstance? Instance);
}
