// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Timing;

/// <summary>固定步长模拟的不可变参数。</summary>
public sealed record FixedTimestepOptions
{
    /// <summary>每步模拟秒数。</summary>
    public double StepSeconds { get; init; } = 0.05;

    /// <summary>单帧追帧上限。</summary>
    public int MaxStepsPerAdvance { get; init; } = 5;

    /// <summary>应用时间倍率之前的帧时长上限。</summary>
    public double MaxDeltaSeconds { get; init; } = double.MaxValue;

    /// <summary>额外允许的边界误差，单位为秒。</summary>
    public double ToleranceSeconds
    {
        get; init;
    }

    /// <summary>积压处理策略。</summary>
    public FixedTimestepOverflow Overflow
    {
        get; init;
    }

    /// <summary>是否允许零时长输入消费已有积压。</summary>
    public bool DrainOnZeroDelta
    {
        get; init;
    }
}
