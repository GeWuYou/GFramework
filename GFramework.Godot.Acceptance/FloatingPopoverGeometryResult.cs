// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     浮动气泡/悬浮卡片几何合理性校验的结构化结果。
/// </summary>
/// <param name="IsValid">不存在任何错误或告警问题时为 <see langword="true" />。</param>
/// <param name="BlankRatio">浮层内部未被内容矩形覆盖的留白面积占比（<c>[0, 1]</c>）。</param>
/// <param name="AspectRatio">浮层宽高的较大边与较小边之比（<c>&gt;= 1</c>；非法尺寸为 <c>0</c>）。</param>
/// <param name="Issues">检测到的几何异常问题列表。</param>
public sealed record FloatingPopoverGeometryResult(
    bool IsValid,
    float BlankRatio,
    float AspectRatio,
    IReadOnlyList<UiReadabilityIssue> Issues);
