// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Vfx.Pooling;

/// <summary>
///     <see cref="VfxBudgetPool" /> 对单次特效生成请求的准入裁决结果。
/// </summary>
/// <param name="Admitted">是否准入并分配了槽位。</param>
/// <param name="SlotIndex">分配到的全局槽位下标；拒绝时为 <c>-1</c>。</param>
/// <param name="Preempted">是否通过抢占更低优先级或更早旧槽位获得名额。</param>
/// <param name="EffectiveDurationSeconds">生效的存活时长（秒）。</param>
/// <param name="EffectiveIntensity">经拥挤度与无障碍模式调节后的有效强度。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct VfxBudgetDecision(
    bool Admitted,
    int SlotIndex,
    bool Preempted,
    float EffectiveDurationSeconds,
    float EffectiveIntensity)
{
    /// <summary>
    ///     获取标准拒绝裁决（<see cref="Admitted" /> 为 <see langword="false" />，<see cref="SlotIndex" /> 为 <c>-1</c>）。
    /// </summary>
    public static VfxBudgetDecision Rejected => new(
        Admitted: false,
        SlotIndex: -1,
        Preempted: false,
        EffectiveDurationSeconds: 0f,
        EffectiveIntensity: 0f);
}
