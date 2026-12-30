// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     描述单个 UI 按钮的可配置音效键覆写（悬停、焦点、点击与禁用点击）；任意字段为空时回退至 <see cref="GodotUiAudioOptions" /> 默认值。
/// </summary>
public sealed class GodotUiButtonCueOverrides
{
    /// <summary>获取或设置按钮点击音效键覆写。</summary>
    public string? ClickCueId
    {
        get; init;
    }

    /// <summary>获取或设置按钮悬停音效键覆写。</summary>
    public string? HoverCueId
    {
        get; init;
    }

    /// <summary>获取或设置按钮获得焦点音效键覆写。</summary>
    public string? FocusCueId
    {
        get; init;
    }

    /// <summary>获取或设置禁用按钮被点击时的反馈音效键覆写。</summary>
    public string? DisabledClickCueId
    {
        get; init;
    }
}
