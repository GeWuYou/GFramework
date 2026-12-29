// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Data;

/// <summary>
///     配置 <see cref="GuardedSaveWorkflow{TProfile, TCheckpoint}" /> 的自动存档防抖与节流窗口参数。
/// </summary>
/// <param name="IdleSeconds">
///     自最近一次脏标记后需静默等待的秒数（默认 <c>2.0</c> 秒），用于在连续编辑或高频战斗期间合并多次变更。
/// </param>
/// <param name="MinIntervalSeconds">
///     相邻两次常规自动存档刷盘之间的最小间隔秒数（默认 <c>5.0</c> 秒），用于限制磁盘写入频率。
/// </param>
/// <param name="MaxDirtyAgeSeconds">
///     数据处于脏状态的最长等待秒数（默认 <c>30.0</c> 秒；设为 <c>0</c> 表示不启用强制超时刷盘），
///     防止持续高频变更导致自动存档无限期饥饿。
/// </param>
public sealed record AutoSaveDebounceOptions(
    double IdleSeconds = 2.0,
    double MinIntervalSeconds = 5.0,
    double MaxDirtyAgeSeconds = 30.0)
{
    /// <summary>
    ///     校验各项时间参数均为有限非负数。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentOutOfRangeException">任一时间参数为非有限值或负数时抛出。</exception>
    public void Validate(string paramName = "debounceOptions")
    {
        if (!double.IsFinite(IdleSeconds) || IdleSeconds < 0.0)
        {
            throw new ArgumentOutOfRangeException(paramName, IdleSeconds, "IdleSeconds must be finite and non-negative.");
        }

        if (!double.IsFinite(MinIntervalSeconds) || MinIntervalSeconds < 0.0)
        {
            throw new ArgumentOutOfRangeException(paramName, MinIntervalSeconds, "MinIntervalSeconds must be finite and non-negative.");
        }

        if (!double.IsFinite(MaxDirtyAgeSeconds) || MaxDirtyAgeSeconds < 0.0)
        {
            throw new ArgumentOutOfRangeException(paramName, MaxDirtyAgeSeconds, "MaxDirtyAgeSeconds must be finite and non-negative.");
        }
    }
}
