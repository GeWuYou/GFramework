// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     表示一条轻提示（Toast）消息的数据载荷。
/// </summary>
/// <param name="Id">队列分配的单调递增唯一标识。</param>
/// <param name="Text">展示文本内容。</param>
/// <param name="Severity">语义级别。</param>
/// <param name="DurationSeconds">总展示时长（秒）。</param>
/// <param name="RemainingSeconds">当前剩余展示时长（秒）。</param>
/// <param name="DeduplicationKey">可选去重键；相同键再次入队时会刷新文本与剩余时长。</param>
/// <param name="RepeatCount">同一去重键被合并触发的累计次数（至少为 1）。</param>
public sealed record ToastMessage(
    long Id,
    string Text,
    ToastSeverity Severity,
    double DurationSeconds,
    double RemainingSeconds,
    string? DeduplicationKey = null,
    int RepeatCount = 1)
{
    /// <summary>获取消息优先级（默认 <see cref="ToastPriority.Normal" />），用于满载时的淘汰判定。</summary>
    public ToastPriority Priority { get; init; } = ToastPriority.Normal;

    /// <summary>获取该消息当前是否暂停过期倒计时（例如鼠标悬停阅读时）。</summary>
    public bool IsExpirationPaused
    {
        get;
        init;
    }
}
