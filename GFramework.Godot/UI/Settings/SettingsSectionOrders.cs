// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     为 <see cref="GodotSettingsShell" /> 提供标准的设置分组页签排序常量，
///     使内置与扩展设置节在未手工协调顺序时仍保持一致的展示次序。
/// </summary>
public static class SettingsSectionOrders
{
    /// <summary>常规设置分组默认排序值。</summary>
    public const int General = 100;

    /// <summary>音频设置分组默认排序值。</summary>
    public const int Audio = 200;

    /// <summary>画面与显示设置分组默认排序值。</summary>
    public const int Graphics = 300;

    /// <summary>画面与显示设置分组的语义别名（等同于 <see cref="Graphics" />）。</summary>
    public const int Video = Graphics;

    /// <summary>键位与控制器设置分组默认排序值。</summary>
    public const int Controls = 400;

    /// <summary>输入设置分组的语义别名（等同于 <see cref="Controls" />）。</summary>
    public const int Input = Controls;

    /// <summary>无障碍设置分组默认排序值。</summary>
    public const int Accessibility = 500;

    /// <summary>语言与本地化设置分组默认排序值。</summary>
    public const int Localization = 600;

    /// <summary>网络与联机设置分组默认排序值。</summary>
    public const int Network = 700;

    /// <summary>玩法体验设置分组默认排序值。</summary>
    public const int Gameplay = 800;

    /// <summary>高级与诊断设置分组默认排序值。</summary>
    public const int Advanced = 900;

    /// <summary>业务自定义设置分组的推荐起始排序基值。</summary>
    public const int CustomBase = 1000;
}
