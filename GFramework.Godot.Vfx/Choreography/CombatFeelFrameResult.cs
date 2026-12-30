// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Vfx.Choreography;

/// <summary>
///     <see cref="CombatFeelCoordinator.Step(double, int)" /> 返回的单帧打击感综合结果（含缩放后的模拟增量、顿帧状态、镜头震动与拥挤度）。
/// </summary>
/// <param name="EffectiveTimeScale">本帧受顿帧调节后的时间缩放（<c>[0, 1]</c>）。</param>
/// <param name="ScaledSimulationDelta">经过顿帧缩放后的模拟时间增量（秒）。</param>
/// <param name="IsHitstopActive">当前是否处于顿帧或局部慢放激活态。</param>
/// <param name="CameraShake">经过无障碍与震屏倍率缩放后的本帧镜头震动采样。</param>
/// <param name="Density">当前归一化场景反馈拥挤度（<c>[0, 1]</c>）。</param>
public readonly record struct CombatFeelFrameResult(
    float EffectiveTimeScale,
    double ScaledSimulationDelta,
    bool IsHitstopActive,
    CameraShakeSample CameraShake,
    float Density);
