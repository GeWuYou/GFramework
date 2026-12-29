// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     表示调试控制台输入补全浮窗中的单条候选建议项。
/// </summary>
/// <param name="InsertText">采纳该建议时写入输入框的文本。</param>
/// <param name="DisplayText">展示给用户的候选标签文本（为空时默认回退到 <paramref name="InsertText" />）。</param>
/// <param name="Description">可选的右侧说明文案。</param>
/// <param name="AppendSpaceOnAccept">采纳后是否自动追加空格以继续输入下一个参数。</param>
public sealed record GodotDebugConsoleSuggestion(
    string InsertText,
    string? DisplayText = null,
    string? Description = null,
    bool AppendSpaceOnAccept = false);
