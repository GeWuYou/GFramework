// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     单条 UI 可读性或布局检测记录。
/// </summary>
/// <param name="Severity">严重级别：<c>"error"</c> 或 <c>"warning"</c>。</param>
/// <param name="Category">问题分类（例如 <c>blank_frame</c>、<c>overlap</c>、<c>viewport_clip</c>、<c>truncation</c>、<c>unlocalized</c>、<c>small_target</c>、<c>contrast</c>）。</param>
/// <param name="NodePath">触发问题的节点路径或区域标识。</param>
/// <param name="Message">简洁可诊断的问题说明。</param>
public sealed record UiReadabilityIssue(
    string Severity,
    string Category,
    string NodePath,
    string Message);
