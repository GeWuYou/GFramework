// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Coroutine;

namespace GFramework.Core.Coroutine.Instructions;

/// <summary>
///     延迟等待指令，实现IYieldInstruction接口，用于协程中的时间延迟
/// </summary>
/// <param name="seconds">需要延迟的秒数</param>
public sealed class Delay(double seconds) : IYieldInstruction
{
    /// <summary>
    ///     剩余等待时间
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
    ///     由调度器在定时器从最小堆退回活跃队列时写回精确剩余秒数。
    /// </summary>
    /// <param name="remaining">剩余等待秒数；负值会被钳制为 <c>0</c>。</param>
    internal void SetRemainingSeconds(double remaining)
    {
        _remaining = Math.Max(0, remaining);
    }

    /// <summary>
    ///     更新延迟计时器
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
