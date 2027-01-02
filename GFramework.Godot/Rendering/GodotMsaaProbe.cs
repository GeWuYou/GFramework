// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Rendering;

/// <summary>
///     MSAA 抗锯齿等级兼容性探针与安全回退工具：根据渲染后端（如 <c>gl_compatibility</c> 与 <c>forward_plus</c>）及无头模式
///     推导安全可用的 <see cref="Viewport.Msaa" /> 等级，避免不兼容驱动上离屏帧缓冲报错或黑屏。
/// </summary>
public static class GodotMsaaProbe
{
    /// <summary>
    ///     根据请求的 2D MSAA 等级、渲染后端名称与无头模式推导安全回退后的 2D MSAA 等级（纯托管静态方法，便于单元测试）。
    ///     在无头模式或 <c>gl_compatibility</c> 后端（不支持 2D MSAA）下统一返回 <see cref="Viewport.Msaa.Disabled" />。
    /// </summary>
    /// <param name="requested">期望开启的 2D MSAA 等级。</param>
    /// <param name="renderingMethod">Godot 渲染方法标识（如 <c>forward_plus</c>、<c>mobile</c>、<c>gl_compatibility</c>）。</param>
    /// <param name="isHeadless">当前是否运行于无头渲染模式。</param>
    /// <returns>安全可用的 2D MSAA 等级。</returns>
    public static Viewport.Msaa ResolveSafeMsaa2D(
        Viewport.Msaa requested,
        string? renderingMethod,
        bool isHeadless = false)
    {
        if (isHeadless ||
            requested <= Viewport.Msaa.Disabled ||
            string.Equals(renderingMethod, "gl_compatibility", StringComparison.OrdinalIgnoreCase))
        {
            return Viewport.Msaa.Disabled;
        }

        return requested > Viewport.Msaa.Msaa8X ? Viewport.Msaa.Msaa8X : requested;
    }

    /// <summary>
    ///     根据请求的 3D MSAA 等级、渲染后端名称与无头模式推导安全回退后的 3D MSAA 等级（纯托管静态方法，便于单元测试）。
    ///     在 <c>gl_compatibility</c> 后端下封顶至 <see cref="Viewport.Msaa.Msaa4X" />，在无头模式下返回 <see cref="Viewport.Msaa.Disabled" />。
    /// </summary>
    /// <param name="requested">期望开启的 3D MSAA 等级。</param>
    /// <param name="renderingMethod">Godot 渲染方法标识（如 <c>forward_plus</c>、<c>mobile</c>、<c>gl_compatibility</c>）。</param>
    /// <param name="isHeadless">当前是否运行于无头渲染模式。</param>
    /// <returns>安全可用的 3D MSAA 等级。</returns>
    public static Viewport.Msaa ResolveSafeMsaa3D(
        Viewport.Msaa requested,
        string? renderingMethod,
        bool isHeadless = false)
    {
        if (isHeadless || requested <= Viewport.Msaa.Disabled)
        {
            return Viewport.Msaa.Disabled;
        }

        if (string.Equals(renderingMethod, "gl_compatibility", StringComparison.OrdinalIgnoreCase) &&
            requested > Viewport.Msaa.Msaa4X)
        {
            return Viewport.Msaa.Msaa4X;
        }

        return requested > Viewport.Msaa.Msaa8X ? Viewport.Msaa.Msaa8X : requested;
    }

    /// <summary>
    ///     根据请求的 MSAA 等级、渲染后端名称与无头模式推导安全回退后的 MSAA 等级（纯托管静态方法，便于单元测试）。
    ///     为保持既有兼容契约委托给 <see cref="ResolveSafeMsaa3D" />；2D 视口请显式调用 <see cref="ResolveSafeMsaa2D" />。
    /// </summary>
    /// <param name="requested">期望开启的 MSAA 等级。</param>
    /// <param name="renderingMethod">Godot 渲染方法标识（如 <c>forward_plus</c>、<c>mobile</c>、<c>gl_compatibility</c>）。</param>
    /// <param name="isHeadless">当前是否运行于无头渲染模式。</param>
    /// <returns>安全可用的 MSAA 等级。</returns>
    public static Viewport.Msaa ResolveSafeMsaa(
        Viewport.Msaa requested,
        string? renderingMethod,
        bool isHeadless = false) =>
        ResolveSafeMsaa3D(requested, renderingMethod, isHeadless);

    /// <summary>检测当前运行环境的渲染后端并安全应用 MSAA 等级到目标视口。</summary>
    /// <param name="viewport">目标视口。</param>
    /// <param name="requested2D">期望 2D MSAA 等级。</param>
    /// <param name="requested3D">期望 3D MSAA 等级。</param>
    /// <returns>实际应用后的 (2D, 3D) MSAA 等级。</returns>
    [ExcludeFromCodeCoverage(Justification = "Queries live Godot DisplayServer, ProjectSettings, and Viewport.")]
    public static (Viewport.Msaa Applied2D, Viewport.Msaa Applied3D) ApplySafeMsaa(
        Viewport viewport,
        Viewport.Msaa requested2D,
        Viewport.Msaa requested3D = Viewport.Msaa.Disabled)
    {
        ArgumentNullException.ThrowIfNull(viewport);
        var isHeadless = string.Equals(DisplayServer.GetName(), "headless", StringComparison.OrdinalIgnoreCase);
        var method = ProjectSettings.GetSetting("rendering/renderer/rendering_method", "forward_plus").AsString();
        var safe2D = ResolveSafeMsaa2D(requested2D, method, isHeadless);
        var safe3D = ResolveSafeMsaa3D(requested3D, method, isHeadless);
        viewport.Msaa2D = safe2D;
        viewport.Msaa3D = safe3D;
        return (safe2D, safe3D);
    }
}
