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

    /// <summary>
    ///     指示是否跳过原生窗口模式、无边框标志、尺寸、位置与垂直同步修改（例如在隔离冒烟或固定分辨率截图场景下）。
    ///     默认为 <see langword="false" />；即使为 <see langword="true" />，若配置了 <see cref="GraphicsSettings.MaxFps" /> 仍会应用帧率上限。
    /// </summary>
    public bool SkipWindowGeometry
    {
        get;
        init;
    }

    /// <summary>
    ///     指示在窗口化模式下是否将目标尺寸按当前安全屏幕可用区域（<c>ScreenGetUsableRect</c>）夹取后再设置尺寸与居中。
    ///     默认为 <see langword="false" />，保留请求尺寸不截断的既有行为。
    /// </summary>
    public bool ClampWindowSizeToUsableRect
    {
        get;
        init;
    }

    /// <summary>
    ///     指示在启用 <see cref="SkipWindowGeometry" /> 时是否仍执行 UI 内容缩放钩子与 <see cref="OnApplied" /> 回调。
    ///     默认为 <see langword="false" />。
    /// </summary>
    public bool ApplyScaleWhenSkippingGeometry
    {
        get;
        init;
    }

    /// <summary>
    ///     可选显式目标窗口引用；指定后将纳入嵌入式窗口检测并作为 <c>ContentScaleFactor</c> 的读写目标。
    ///     为 <see langword="null" /> 时默认使用主 <c>SceneTree.Root</c>。
    /// </summary>
    public Window? TargetWindow
    {
        get;
        init;
    }
}
