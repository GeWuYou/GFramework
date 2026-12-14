// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Godot;

namespace GFramework.Godot.Vfx.Pooling;

/// <summary>
///     可复用的 Godot 2D 视觉特效实例节点基类：由 <see cref="GodotVfxService" /> 统一激活、复用与归还，避免高频 <c>Instantiate/QueueFree</c> 抖动。
/// </summary>
public abstract partial class GodotVfxInstance : Node2D
{
    /// <summary>
    ///     当特效被对象池准入激活时调用；子类可在此重置 <see cref="GpuParticles2D" />、着色器参数或动画状态。
    /// </summary>
    /// <param name="request">本次生成请求载荷。</param>
    /// <param name="effectiveIntensity">经拥挤度与无障碍模式调节后的有效强度。</param>
    /// <param name="effectiveDurationSeconds">生效存活时长（秒）。</param>
    public abstract void OnVfxActivate(VfxSpawnRequest request, float effectiveIntensity, float effectiveDurationSeconds);

    /// <summary>
    ///     当特效到期、被抢占或服务清空时调用；子类可在此停止粒子发射并隐藏视觉节点。
    /// </summary>
    public virtual void OnVfxDeactivate()
    {
        Visible = false;
    }
}
