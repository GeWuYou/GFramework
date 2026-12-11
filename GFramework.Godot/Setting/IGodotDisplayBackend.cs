// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Godot;

namespace GFramework.Godot.Setting;

/// <summary>
///     定义 <see cref="GodotGraphicsSettings" /> 依赖的最小显示窗口后端能力，
///     以便在无原生 Godot 引擎的单元测试中验证窗口守卫与几何恢复语义。
/// </summary>
internal interface IGodotDisplayBackend
{
    /// <summary>
    ///     检查当前显示服务器是否处于无头（headless）模式。
    /// </summary>
    /// <returns>若处于 headless 模式则返回 <see langword="true" />。</returns>
    bool IsHeadless();

    /// <summary>
    ///     检查主窗口是否嵌入在编辑器或其他宿主窗口中。
    /// </summary>
    /// <returns>若主窗口为嵌入窗口则返回 <see langword="true" />。</returns>
    bool IsEmbeddedWindow();

    /// <summary>
    ///     获取当前主窗口模式。
    /// </summary>
    /// <returns>当前窗口模式。</returns>
    DisplayServer.WindowMode GetWindowMode();

    /// <summary>
    ///     获取当前主窗口尺寸。
    /// </summary>
    /// <returns>窗口像素尺寸。</returns>
    Vector2I GetWindowSize();

    /// <summary>
    ///     获取当前主窗口屏幕坐标。
    /// </summary>
    /// <returns>窗口左上角坐标。</returns>
    Vector2I GetWindowPosition();

    /// <summary>
    ///     设置主窗口无边框标志。
    /// </summary>
    /// <param name="borderless">是否无边框。</param>
    void SetWindowBorderless(bool borderless);

    /// <summary>
    ///     设置主窗口模式。
    /// </summary>
    /// <param name="mode">目标窗口模式。</param>
    void SetWindowMode(DisplayServer.WindowMode mode);

    /// <summary>
    ///     设置主窗口像素尺寸。
    /// </summary>
    /// <param name="size">目标尺寸。</param>
    void SetWindowSize(Vector2I size);

    /// <summary>
    ///     设置主窗口屏幕坐标。
    /// </summary>
    /// <param name="position">目标位置。</param>
    void SetWindowPosition(Vector2I position);

    /// <summary>
    ///     获取主显示器的像素尺寸。
    /// </summary>
    /// <returns>主屏幕尺寸。</returns>
    Vector2I GetPrimaryScreenSize();

    /// <summary>
    ///     获取主视口当前的内容缩放因子（<c>Window.ContentScaleFactor</c>）。
    /// </summary>
    /// <returns>当前内容缩放因子。</returns>
    float GetContentScaleFactor();

    /// <summary>
    ///     设置主视口的内容缩放因子（<c>Window.ContentScaleFactor</c>）。
    /// </summary>
    /// <param name="factor">大于 0 的有限缩放因子。</param>
    void SetContentScaleFactor(float factor);
}
