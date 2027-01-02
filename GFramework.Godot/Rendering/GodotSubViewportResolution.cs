// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Rendering;

/// <summary>
///     为手动管理渲染大小的 <see cref="SubViewport" /> 同步逻辑坐标和渲染像素尺寸。
/// </summary>
public static class GodotSubViewportResolution
{
    /// <summary>
    ///     按宿主控件的布局大小和所在视口的拉伸比例同步子视口分辨率。
    /// </summary>
    /// <param name="host">提供逻辑布局尺寸的宿主控件。</param>
    /// <param name="viewport">使用独立渲染尺寸的子视口。</param>
    /// <param name="minPixels">每轴渲染像素下限，至少为 2。</param>
    /// <param name="maxPixels">每轴渲染像素上限，不小于 <paramref name="minPixels" />。</param>
    /// <exception cref="ArgumentOutOfRangeException">渲染像素下限小于 2，或上限小于下限。</exception>
    /// <remarks>
    ///     请在 Godot 主线程的布局完成后调用，并在宿主布局或窗口拉伸变化后重新调用。
    ///     忽略无效对象、任一逻辑轴未超过 2 的尺寸，以及被启用拉伸的
    ///     <see cref="SubViewportContainer" /> 管理的子视口。节点生命周期和抗锯齿由调用方管理。
    /// </remarks>
    public static void Sync(Control host, SubViewport? viewport, int minPixels = 64, int maxPixels = 4096)
    {
        Sync(host, viewport, minPixels, maxPixels, requestedMsaa2D: null, requestedMsaa3D: null);
    }

    /// <summary>
    ///     按宿主控件的布局大小和所在视口的拉伸比例同步子视口分辨率，并可选按当前渲染后端安全应用 2D/3D MSAA 抗锯齿等级。
    /// </summary>
    /// <param name="host">提供逻辑布局尺寸的宿主控件。</param>
    /// <param name="viewport">使用独立渲染尺寸的子视口。</param>
    /// <param name="minPixels">每轴渲染像素下限，至少为 2。</param>
    /// <param name="maxPixels">每轴渲染像素上限，不小于 <paramref name="minPixels" />。</param>
    /// <param name="requestedMsaa2D">可选 2D MSAA 等级（通过 <see cref="GodotMsaaProbe.ResolveSafeMsaa2D" /> 按渲染后端安全夹取；为空时不修改）。</param>
    /// <param name="requestedMsaa3D">可选 3D MSAA 等级（通过 <see cref="GodotMsaaProbe.ResolveSafeMsaa3D" /> 按渲染后端安全夹取；为空时不修改）。</param>
    /// <exception cref="ArgumentOutOfRangeException">渲染像素下限小于 2，或上限小于下限。</exception>
    public static void Sync(
        Control host,
        SubViewport? viewport,
        int minPixels,
        int maxPixels,
        Viewport.Msaa? requestedMsaa2D,
        Viewport.Msaa? requestedMsaa3D = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(minPixels, 2);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxPixels, minPixels);

        if (viewport is null || !GodotObject.IsInstanceValid(host) || !GodotObject.IsInstanceValid(viewport) ||
            host.IsQueuedForDeletion() || viewport.IsQueuedForDeletion() ||
            viewport.GetParent() is SubViewportContainer { Stretch: true })
        {
            return;
        }

        var parentViewport = host.IsInsideTree() ? host.GetViewport() : null;
        var stretchScale = parentViewport?.GetStretchTransform().Scale ?? Vector2.One;
        if (CalculateSizes(host.Size, stretchScale, minPixels, maxPixels) is not { } sizes)
        {
            return;
        }

        // 独立设置逻辑尺寸，让相机与输入坐标不随渲染目标像素密度变化。
        if (viewport.Size2DOverride != sizes.Logical)
        {
            viewport.Size2DOverride = sizes.Logical;
        }

        if (!viewport.Size2DOverrideStretch)
        {
            viewport.Size2DOverrideStretch = true;
        }

        if (viewport.Size != sizes.Physical)
        {
            viewport.Size = sizes.Physical;
        }

        if (requestedMsaa2D.HasValue || requestedMsaa3D.HasValue)
        {
            ApplyOptionalMsaa(viewport, requestedMsaa2D, requestedMsaa3D);
        }
    }

    private static void ApplyOptionalMsaa(
        SubViewport viewport,
        Viewport.Msaa? requestedMsaa2D,
        Viewport.Msaa? requestedMsaa3D)
    {
        var isHeadless = string.Equals(DisplayServer.GetName(), "headless", StringComparison.OrdinalIgnoreCase);
        var method = ProjectSettings.GetSetting("rendering/renderer/rendering_method", "forward_plus").AsString();
        var (safe2D, safe3D) = ResolveRequestedMsaa(requestedMsaa2D, requestedMsaa3D, method, isHeadless);
        if (safe2D.HasValue && viewport.Msaa2D != safe2D.Value)
        {
            viewport.Msaa2D = safe2D.Value;
        }

        if (safe3D.HasValue && viewport.Msaa3D != safe3D.Value)
        {
            viewport.Msaa3D = safe3D.Value;
        }
    }

    /// <summary>
    ///     按目标渲染后端与无头模式安全解析可选 2D/3D MSAA 抗锯齿配置（纯托管可测试辅助）。
    /// </summary>
    /// <param name="requestedMsaa2D">可选 2D MSAA 等级。</param>
    /// <param name="requestedMsaa3D">可选 3D MSAA 等级。</param>
    /// <param name="renderingMethod">Godot 渲染方法标识（如 <c>gl_compatibility</c>、<c>forward_plus</c>）。</param>
    /// <param name="isHeadless">是否运行于无头渲染器。</param>
    /// <returns>解析后的可选安全 2D/3D MSAA 等级（未请求的轴保持 <see langword="null" />）。</returns>
    internal static (Viewport.Msaa? Safe2D, Viewport.Msaa? Safe3D) ResolveRequestedMsaa(
        Viewport.Msaa? requestedMsaa2D,
        Viewport.Msaa? requestedMsaa3D,
        string? renderingMethod,
        bool isHeadless = false)
    {
        var safe2D = requestedMsaa2D.HasValue
            ? GodotMsaaProbe.ResolveSafeMsaa2D(requestedMsaa2D.Value, renderingMethod, isHeadless)
            : (Viewport.Msaa?)null;
        var safe3D = requestedMsaa3D.HasValue
            ? GodotMsaaProbe.ResolveSafeMsaa3D(requestedMsaa3D.Value, renderingMethod, isHeadless)
            : (Viewport.Msaa?)null;
        return (safe2D, safe3D);
    }

    /// <summary>计算保持逻辑坐标所需的覆盖尺寸及经拉伸后应分配的整数像素尺寸。</summary>
    /// <param name="logicalSize">宿主控件的逻辑宽高。</param>
    /// <param name="stretchScale">宿主所在视口沿两轴的拉伸比例。</param>
    /// <param name="minPixels">已验证的渲染像素下限。</param>
    /// <param name="maxPixels">已验证的渲染像素上限。</param>
    /// <returns>逻辑与物理尺寸。布局尚未产生有效尺寸或比例不可用时返回空值。</returns>
    internal static (Vector2I Logical, Vector2I Physical)? CalculateSizes(
        Vector2 logicalSize, Vector2 stretchScale, int minPixels, int maxPixels)
    {
        if (!logicalSize.IsFinite() || logicalSize.X <= 2f || logicalSize.Y <= 2f || !stretchScale.IsFinite())
        {
            return null;
        }

        var logical = new Vector2I(
            (int)Math.Min((double)MathF.Round(logicalSize.X, MidpointRounding.ToEven), int.MaxValue),
            (int)Math.Min((double)MathF.Round(logicalSize.Y, MidpointRounding.ToEven), int.MaxValue));
        var physical = new Vector2I(
            CalculatePhysicalAxis(logicalSize.X, stretchScale.X, minPixels, maxPixels),
            CalculatePhysicalAxis(logicalSize.Y, stretchScale.Y, minPixels, maxPixels));
        return (logical, physical);
    }

    private static int CalculatePhysicalAxis(float logicalSize, float scale, int minPixels, int maxPixels)
    {
        // 用拉伸比例的幅度决定像素密度，同时避免低比例窗口分配过小的渲染目标。
        var pixelSize = MathF.Round(logicalSize * MathF.Max(0.5f, MathF.Abs(scale)), MidpointRounding.ToEven);
        return (int)Math.Clamp((double)pixelSize, minPixels, maxPixels);
    }
}
