// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Typography;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     表示多分辨率 × 文字缩放矩阵中的单个验收测试组合。
/// </summary>
/// <param name="Resolution">目标逻辑或帧缓冲分辨率（像素）。</param>
/// <param name="TextScalePreset">目标全局文字缩放档位。</param>
/// <param name="TextScaleFactor">对应的数值缩放系数（例如 <c>1.0f</c>、<c>1.15f</c>、<c>1.30f</c>）。</param>
/// <param name="Label">便于写入报告目录与清单的规范化组合标识（如 <c>1920x1080_Large_1.15x</c>）。</param>
public sealed record UiAuditMatrixEntry(
    Vector2I Resolution,
    GodotTextScalePreset TextScalePreset,
    float TextScaleFactor,
    string Label);
