// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Abstractions.Authority;

/// <summary>
///     表示按席位单调序号检查一条远程命令请求时的结果分类。
/// </summary>
public enum SequenceCheckOutcome
{
    /// <summary>
    ///     序号严格递增，允许执行命令。
    /// </summary>
    Accepted = 0,

    /// <summary>
    ///     序号等于最近一次已处理序号且存在缓存裁决，可直接返回幂等结果。
    /// </summary>
    IdempotentReplay = 1,

    /// <summary>
    ///     序号属于过期重放（小于最近已处理序号，或重复但无可用缓存裁决）。
    /// </summary>
    Replayed = 2,

    /// <summary>
    ///     序号本身非法（如小于等于 0 或等于 <see cref="long.MaxValue" />）。
    /// </summary>
    InvalidSequence = 3,
}
