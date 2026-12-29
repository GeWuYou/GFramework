// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Common.Persistence;

/// <summary>
///     配置 <see cref="DirtyFlushDebouncePolicy" /> 的脏态防抖静默期、最小刷盘间隔与最大脏态滞留时长。
/// </summary>
/// <param name="IdleSeconds">
///     自最近一次脏标记后需静默等待的秒数（默认 <c>2.0</c> 秒），用于在高频连续变更期间合并写入。
/// </param>
/// <param name="MinIntervalSeconds">
///     相邻两次常规刷盘预约之间的最小间隔秒数（默认 <c>5.0</c> 秒），用于限制持久化写入频率。
/// </param>
/// <param name="MaxDirtyAgeSeconds">
///     数据处于脏状态的最长等待秒数（默认 <c>30.0</c> 秒；设为 <c>0</c> 表示不启用饥饿逃生超时），
///     防止持续高频变更导致脏状态无限期无法刷盘。
/// </param>
/// <remarks>
///     该值对象位于零引擎、零 DI 依赖的 <c>GFramework.Gameplay.Common</c> 程序集中，
///     可直接在纯领域层（<c>GF_Arch_001</c> 合规）内与 <see cref="DirtyFlushDebouncePolicy" /> 配合使用。
/// </remarks>
public sealed record DirtyFlushDebounceOptions(
    double IdleSeconds = 2.0,
    double MinIntervalSeconds = 5.0,
    double MaxDirtyAgeSeconds = 30.0)
{
    /// <summary>
    ///     校验所有时间窗参数均为有限非负数；当任一参数非法时抛出异常。
    /// </summary>
    /// <param name="paramName">异常中报告的参数名称，默认 <c>"options"</c>。</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <see cref="IdleSeconds" />、<see cref="MinIntervalSeconds" /> 或 <see cref="MaxDirtyAgeSeconds" />
    ///     为非有限值或负数时抛出。
    /// </exception>
    public void Validate(string paramName = "options")
    {
        if (!double.IsFinite(IdleSeconds) || IdleSeconds < 0.0)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                IdleSeconds,
                "IdleSeconds must be finite and non-negative.");
        }

        if (!double.IsFinite(MinIntervalSeconds) || MinIntervalSeconds < 0.0)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                MinIntervalSeconds,
                "MinIntervalSeconds must be finite and non-negative.");
        }

        if (!double.IsFinite(MaxDirtyAgeSeconds) || MaxDirtyAgeSeconds < 0.0)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                MaxDirtyAgeSeconds,
                "MaxDirtyAgeSeconds must be finite and non-negative.");
        }
    }
}
