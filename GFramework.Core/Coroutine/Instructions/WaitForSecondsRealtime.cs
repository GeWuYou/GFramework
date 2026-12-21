// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Coroutine;

namespace GFramework.Core.Coroutine.Instructions;

/// <summary>
///     基于真实时间的等待指令（不受时间缩放影响）
///     适用于需要精确计时的场景，如UI动画、计时器等
/// </summary>
/// <param name="seconds">需要等待的秒数</param>
public sealed class WaitForSecondsRealtime(double seconds) : IYieldInstruction
{
    /// <summary>
    ///     剩余等待时间（真实时间）
    /// </summary>
    private double _remaining = Math.Max(0, seconds);

    /// <summary>
    ///     获取当前剩余等待秒数，供调度器将定时器压入最小堆。
    /// </summary>
    internal double RemainingSeconds => _remaining;

    /// <summary>
    ///     由调度器在最小堆定时到期时直接标记完成。
    /// </summary>
    internal void CompleteTimer()
    {
        _remaining = 0;
    }

    /// <summary>
    ///     更新延迟计时器（使用真实时间）
    /// </summary>
    /// <param name="deltaTime">时间增量</param>
    public void Update(double deltaTime)
    {
        _remaining -= deltaTime;
    }

    /// <summary>
    ///     获取延迟是否完成
    /// </summary>
    public bool IsDone => _remaining <= 0;
}
