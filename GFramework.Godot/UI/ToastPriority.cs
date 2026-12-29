// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     轻提示消息的优先级，用于队列满载时决定保留或淘汰顺序。
/// </summary>
public enum ToastPriority
{
    /// <summary>低优先级辅助提示，满载时最先被淘汰。</summary>
    Low = 0,

    /// <summary>常规默认优先级。</summary>
    Normal = 1,

    /// <summary>高优先级重要提示（如奖励、存档结果）。</summary>
    High = 2,

    /// <summary>关键提示（如连接中断、数据保护警告），不会被低优先级提示挤出。</summary>
    Critical = 3,
}
