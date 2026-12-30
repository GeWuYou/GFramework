// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Typography;

/// <summary>
///     描述为 <see cref="Label" /> 应用字号与字体时对 <see cref="Label.LabelSettings" /> 的安全处理策略。
/// </summary>
public enum GodotLabelSettingsAction
{
    /// <summary>控件未配置 <see cref="LabelSettings" />，直接使用常规主题覆写。</summary>
    UseThemeOverrides = 0,

    /// <summary>控件使用尚未被当前协调器隔离拥有的 <see cref="LabelSettings" />，需先克隆再修改以避免污染共享资源。</summary>
    CloneAndMutate = 1,

    /// <summary>控件已绑定由当前协调器隔离克隆的 <see cref="LabelSettings" />，可直接就地更新。</summary>
    MutateOwned = 2,
}
