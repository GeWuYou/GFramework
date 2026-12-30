// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Typography;

/// <summary>
///     包含 <see cref="GodotLocaleFontStack.LocaleSynced" /> 或 <see cref="GodotTextScaleCoordinator{TRole, TPreset}.FontStackSynced" />
///     事件所同步的目标语言代码。
/// </summary>
public sealed class GodotLocaleSyncedEventArgs(string locale) : EventArgs
{
    /// <summary>获取规范化后的目标语言代码。</summary>
    public string Locale { get; } = locale ?? string.Empty;
}
