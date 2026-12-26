// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     轻提示（Toast）消息的语义级别。
/// </summary>
public enum ToastSeverity
{
    /// <summary>普通信息提示。</summary>
    Info = 0,

    /// <summary>操作成功提示。</summary>
    Success = 1,

    /// <summary>警示或降级提示。</summary>
    Warning = 2,

    /// <summary>错误或失败提示。</summary>
    Error = 3,
}
