// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     响应式模态弹窗的语义宽度档位预设，供 <see cref="GodotUiLayoutMeasure" /> 在不同视口尺寸下计算一致且不越界的模态宽度。
/// </summary>
public enum ModalWidthTier
{
    /// <summary>紧凑型模态（确认框、简短提示，建议范围 <c>360–480px</c>）。</summary>
    Compact = 0,

    /// <summary>标准型模态（常规表单、详情卡，建议范围 <c>520–680px</c>）。</summary>
    Standard = 1,

    /// <summary>宽幅模态（设置弹窗、双栏对比，建议范围 <c>720–920px</c>）。</summary>
    Wide = 2,

    /// <summary>超宽模态（图鉴、编队或复杂工作台，建议范围 <c>920–1180px</c>）。</summary>
    ExtraWide = 3,
}
