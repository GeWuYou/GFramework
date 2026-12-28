// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Testing;

/// <summary>
///     描述 <see cref="HeadlessSceneHarness.StepUntilAsync" /> 的条件等待执行结果。
/// </summary>
/// <param name="ConditionMet">条件是否在最大帧数预算内达成。</param>
/// <param name="FramesStepped">本次等待实际推进的帧数。</param>
/// <param name="SimulatedElapsedSeconds">本次等待期间驱动器累计推进的模拟秒数。</param>
public sealed record SceneWaitResult(
    bool ConditionMet,
    int FramesStepped,
    double SimulatedElapsedSeconds);
