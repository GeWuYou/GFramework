// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     表示按 <see cref="CanvasLayer" /> 或可见分组作用域划分的重叠检查候选控件条目。
/// </summary>
/// <typeparam name="TTag">调用方用于标识控件的载荷类型（例如节点路径或控件引用）。</typeparam>
/// <param name="Tag">候选控件标识载荷。</param>
/// <param name="ScopeKey">所属渲染层或可见分组键；仅相同作用域键的控件之间才会判定重叠。</param>
/// <param name="Rect">控件的全局屏幕矩形。</param>
public readonly record struct UiOverlapCandidate<TTag>(TTag Tag, string ScopeKey, Rect2 Rect);
