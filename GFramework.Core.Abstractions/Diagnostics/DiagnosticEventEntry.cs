// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     单条带单调序列号的结构化诊断事件条目（用于记录脱敏后的领域、存档、设置或崩溃事件）。
/// </summary>
/// <param name="Sequence">单调递增事件序列号。</param>
/// <param name="TimestampUtc">记录时刻的 UTC 时间戳。</param>
/// <param name="Category">事件分类名称（如 Storage、Settings、Crash）。</param>
/// <param name="Severity">事件严重级别（如 Info、Warning、Error、Fatal）。</param>
/// <param name="Message">已脱敏的事件说明文本。</param>
public sealed record DiagnosticEventEntry(
    long Sequence,
    DateTime TimestampUtc,
    string Category,
    string Severity,
    string Message);
