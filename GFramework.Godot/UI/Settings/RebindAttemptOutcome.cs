// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     描述 <see cref="RebindRowController" /> 处理一次候选输入后的结果。
/// </summary>
/// <param name="Handled">是否已消费该输入。</param>
/// <param name="Applied">是否已直接写入目标存储或草稿。</param>
/// <param name="Conflict">若进入冲突确认态，返回冲突详情；否则为 <see langword="null" />。</param>
/// <param name="Rejected">当输入被作用域或保留键规则拒绝时为 <see langword="true" />。</param>
public sealed record RebindAttemptOutcome(
    bool Handled,
    bool Applied,
    RebindConflictInfo? Conflict = null,
    bool Rejected = false);
