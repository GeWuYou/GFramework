// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

public static partial class GodotUiLayoutMeasure
{
    private const float DefaultReferenceViewportHeightPx = 1080f;
    private const int MinRealWindowHeightPx = 240;

    /// <summary>
    ///     根据逻辑视口高度、物理窗口高度、是否为 <see cref="SubViewport" /> 及无头标志计算用于跨分辨率缩放 LOD 归一化的等效视口高度（纯托管数学函数）。
    ///     对根窗口按 <c>canvas_items</c> 拉伸比（<c>windowHeightPx / logicalViewportHeightPx</c>）折算真实屏幕像素密度，
    ///     对无头哑渲染器（如 <c>64×64</c>）安全回落至基准高度，对独立 <see cref="SubViewport" /> 直接使用其自身逻辑高度。
    /// </summary>
    /// <param name="logicalViewportHeightPx"><c>Viewport.GetVisibleRect().Size.Y</c>。</param>
    /// <param name="windowHeightPx">宿主窗口物理高度（像素）。</param>
    /// <param name="isSubViewport">目标视口是否为 <see cref="SubViewport" />。</param>
    /// <param name="isHeadless">当前是否运行于 Godot <c>headless</c> 显示服务器。</param>
    /// <param name="referenceHeightPx">基准参考高度（像素，默认 <c>1080f</c>）。</param>
    /// <returns>用于缩放 LOD 归一化的正有限等效视口高度（像素）。</returns>
    public static float ComputeEffectiveViewportHeightPx(
        float logicalViewportHeightPx,
        int windowHeightPx,
        bool isSubViewport,
        bool isHeadless,
        float referenceHeightPx = DefaultReferenceViewportHeightPx)
    {
        var safeRef = float.IsFinite(referenceHeightPx) && referenceHeightPx > 1f
            ? referenceHeightPx
            : DefaultReferenceViewportHeightPx;
        if (isSubViewport)
        {
            return float.IsFinite(logicalViewportHeightPx) && logicalViewportHeightPx > 1f
                ? logicalViewportHeightPx
                : safeRef;
        }

        if (isHeadless ||
            windowHeightPx < MinRealWindowHeightPx ||
            !float.IsFinite(logicalViewportHeightPx) ||
            logicalViewportHeightPx <= 1f)
        {
            return safeRef;
        }

        var stretchScale = Math.Clamp(windowHeightPx / logicalViewportHeightPx, 0.5f, 3.0f);
        return safeRef * stretchScale;
    }

    /// <summary>
    ///     根据逻辑视口二维尺寸、物理窗口二维尺寸、窗口内容缩放纵横比模式、是否为 <see cref="SubViewport" /> 及无头标志计算等效视口高度（纯托管数学函数），
    ///     准确处理 <see cref="Window.ContentScaleAspectEnum.Keep" /> 黑边/柱边模式与 <see cref="Window.ContentScaleAspectEnum.KeepWidth" /> 模式下的真实绘制缩放倍率。
    /// </summary>
    /// <param name="logicalViewportSizePx"><c>Viewport.GetVisibleRect().Size</c>。</param>
    /// <param name="windowSizePx">宿主窗口物理尺寸（像素）。</param>
    /// <param name="contentScaleAspect">宿主窗口的内容缩放纵横比策略。</param>
    /// <param name="isSubViewport">目标视口是否为 <see cref="SubViewport" />。</param>
    /// <param name="isHeadless">当前是否运行于 Godot <c>headless</c> 显示服务器。</param>
    /// <param name="referenceHeightPx">基准参考高度（像素，默认 <c>1080f</c>）。</param>
    /// <returns>用于缩放 LOD 归一化的正有限等效视口高度（像素）。</returns>
    public static float ComputeEffectiveViewportHeightPx(
        Vector2 logicalViewportSizePx,
        Vector2I windowSizePx,
        Window.ContentScaleAspectEnum contentScaleAspect,
        bool isSubViewport,
        bool isHeadless,
        float referenceHeightPx = DefaultReferenceViewportHeightPx)
    {
        var safeRef = float.IsFinite(referenceHeightPx) && referenceHeightPx > 1f
            ? referenceHeightPx
            : DefaultReferenceViewportHeightPx;
        if (isSubViewport)
        {
            return float.IsFinite(logicalViewportSizePx.Y) && logicalViewportSizePx.Y > 1f
                ? logicalViewportSizePx.Y
                : safeRef;
        }

        if (isHeadless ||
            windowSizePx.Y < MinRealWindowHeightPx ||
            !float.IsFinite(logicalViewportSizePx.Y) ||
            logicalViewportSizePx.Y <= 1f)
        {
            return safeRef;
        }

        var hasValidWidth = windowSizePx.X >= MinRealWindowHeightPx &&
                            float.IsFinite(logicalViewportSizePx.X) &&
                            logicalViewportSizePx.X > 1f;
        var heightScale = windowSizePx.Y / logicalViewportSizePx.Y;
        var rawScale = contentScaleAspect switch
        {
            Window.ContentScaleAspectEnum.Keep when hasValidWidth => MathF.Min(windowSizePx.X / logicalViewportSizePx.X, heightScale),
            Window.ContentScaleAspectEnum.KeepWidth when hasValidWidth => windowSizePx.X / logicalViewportSizePx.X,
            _ => heightScale,
        };
        var stretchScale = Math.Clamp(rawScale, 0.5f, 3.0f);
        return safeRef * stretchScale;
    }

    /// <summary>
    ///     解析 Godot <see cref="Viewport" /> 用于跨分辨率缩放 LOD 归一化的等效物理像素高度，
    ///     可直接传入 <see cref="GFramework.Gameplay.Common.Display.ZoomLodEvaluator.Evaluate" />。
    /// </summary>
    /// <param name="viewport">目标视口；为空时返回基准高度。</param>
    /// <param name="referenceHeightPx">基准参考高度（像素，默认 <c>1080f</c>）。</param>
    /// <returns>等效视口高度（像素）。</returns>
    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Viewport, Window, and DisplayServer APIs.")]
    public static float ResolveEffectiveViewportHeightPx(
        Viewport? viewport,
        float referenceHeightPx = DefaultReferenceViewportHeightPx)
    {
        var safeRef = float.IsFinite(referenceHeightPx) && referenceHeightPx > 1f
            ? referenceHeightPx
            : DefaultReferenceViewportHeightPx;
        if (viewport is null || !GodotObject.IsInstanceValid(viewport))
        {
            return safeRef;
        }

        var logicalSize = viewport.GetVisibleRect().Size;
        var isSubViewport = viewport is SubViewport;
        var isHeadless = string.Equals(DisplayServer.GetName(), "headless", StringComparison.OrdinalIgnoreCase);
        var window = viewport.GetWindow();
        var windowSize = window?.Size ?? Vector2I.Zero;
        var scaleAspect = window?.ContentScaleAspect ?? Window.ContentScaleAspectEnum.KeepHeight;
        return ComputeEffectiveViewportHeightPx(logicalSize, windowSize, scaleAspect, isSubViewport, isHeadless, safeRef);
    }
}
