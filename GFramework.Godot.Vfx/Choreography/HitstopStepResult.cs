// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Vfx.Choreography;

/// <summary>
///     单帧顿帧控制器步进结果，提供有效时间缩放与缩放后的帧时间增量。
/// </summary>
/// <param name="EffectiveTimeScale">当前帧有效时间缩放系数（<c>[0, 1]</c>）。</param>
/// <param name="ScaledDeltaSeconds">经顿帧时间缩放后的逻辑/表现增量时间（秒）。</param>
/// <param name="IsHitstopActive">当前是否仍处于顿帧激活状态。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct HitstopStepResult(
    float EffectiveTimeScale,
    double ScaledDeltaSeconds,
    bool IsHitstopActive);
