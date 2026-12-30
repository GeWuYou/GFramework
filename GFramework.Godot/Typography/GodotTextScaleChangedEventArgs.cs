// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Typography;

/// <summary>
///     包含 <see cref="GodotLocaleFontStack.TextScaleChanged" /> 事件变更后的最新文字缩放倍率。
/// </summary>
public sealed class GodotTextScaleChangedEventArgs(float textScale) : EventArgs
{
    /// <summary>获取生效后的文字缩放倍率。</summary>
    public float TextScale { get; } = textScale;
}
