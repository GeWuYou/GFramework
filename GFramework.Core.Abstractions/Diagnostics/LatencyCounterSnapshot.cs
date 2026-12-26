// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     单类低频关键操作（如存档导出、序列化写盘、关卡生成、字形预热）的耗时统计不可变快照。
/// </summary>
/// <param name="Name">操作名称标识。</param>
/// <param name="Count">累计采样次数。</param>
/// <param name="AverageMs">累计平均耗时（毫秒）。</param>
/// <param name="P95Ms">近期滚动窗口 P95 耗时（毫秒）。</param>
/// <param name="MaxMs">历史观测峰值耗时（毫秒）。</param>
public sealed record LatencyCounterSnapshot(
    string Name,
    long Count,
    double AverageMs,
    double P95Ms,
    double MaxMs);
