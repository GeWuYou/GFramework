// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Setting.Data;

namespace GFramework.Godot.Setting;

/// <summary>
///     配置 <see cref="GodotGraphicsSettings" /> 的可选 UI 内容缩放钩子与应用后通知行为。
/// </summary>
public sealed class GodotGraphicsSettingsOptions
{
    /// <summary>
    ///     根据当前窗口像素尺寸与图形设置计算主窗口 <c>ContentScaleFactor</c> 的可选委托。
    ///     返回有限正值时写入主窗口缩放因子；返回 <see langword="null" /> 或非正值时跳过更新。
    /// </summary>
    public Func<Vector2I, GraphicsSettings, float?>? ResolveContentScaleFactor
    {
        get;
        init;
    }

    /// <summary>
    ///     指示在嵌入式窗口（例如编辑器嵌入式运行或带嵌入式窗口的冒烟测试）中是否仍然执行 UI 内容缩放钩子与 <see cref="OnApplied" />。
    ///     默认为 <see langword="false" />。
    /// </summary>
    public bool ApplyScaleInEmbeddedWindow
    {
        get;
        init;
    }

    /// <summary>
    ///     在窗口模式、分辨率或 UI 缩放更新完成后触发的可选通知回调，参数为当前有效窗口尺寸与图形设置。
    /// </summary>
    public Action<Vector2I, GraphicsSettings>? OnApplied
    {
        get;
        init;
    }
}
