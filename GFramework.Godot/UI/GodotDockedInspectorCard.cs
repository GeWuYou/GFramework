// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Game.UI;

namespace GFramework.Godot.UI;

/// <summary>
///     基于纯 C# <see cref="DockedCardLayoutSolver" /> 构建的 Godot 停靠检查卡片容器（<see cref="PanelContainer" />）：
///     支持按停靠锚位或目标矩形自动钳位至逻辑视口安全区，并可选接入 <see cref="HudAvoidRectRegistry" />
///     动态避让顶部资源栏、小地图与底部操作栏等常驻 HUD 区域。
/// </summary>
public partial class GodotDockedInspectorCard : PanelContainer
{
    private readonly UiSubscriptionScope _scope = new();
    private long _layoutGeneration;

    /// <summary>获取或设置首选停靠锚位（默认 <see cref="DockedCardAnchor.BottomRight" />）。</summary>
    public DockedCardAnchor DockAnchor { get; set; } = DockedCardAnchor.BottomRight;

    /// <summary>获取或设置卡片距逻辑视口边缘的统一安全留白（像素，默认 <c>12f</c>；设置 <see cref="ViewportInsets" /> 时由逐边留白接管）。</summary>
    public float ViewportMargin { get; set; } = 12f;

    /// <summary>获取或设置可选的逐边视口安全留白；为空时回退使用四边相等的 <see cref="ViewportMargin" />。</summary>
    public SafeAreaInsets? ViewportInsets
    {
        get;
        set;
    }

    /// <summary>获取或设置卡片与避让障碍物或目标锚点之间的最小间距（像素，默认 <c>8f</c>）。</summary>
    public float ObstacleGap { get; set; } = 8f;

    /// <summary>获取或设置卡片内部自动换行标签的最大排版宽度（像素，默认 <c>360f</c>）。</summary>
    public float MaxWidth { get; set; } = 360f;

    /// <summary>获取或设置是否将超出逻辑视口安全区的卡片尺寸同步夹取至安全区以内（默认 <see langword="false" />）。</summary>
    public bool ClampSizeToViewport
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的 HUD 避让矩形注册表；非空时在布局求解期间自动避开已注册 HUD 区域。</summary>
    public HudAvoidRectRegistry? AvoidRegistry
    {
        get;
        set;
    }

    /// <summary>获取或设置当 <see cref="DockAnchor" /> 为 <see cref="DockedCardAnchor.AnchorTarget" /> 时的目标锚点矩形。</summary>
    public Rect2? TargetAnchorRect
    {
        get;
        set;
    }

    /// <summary>获取最近一次停靠布局求解结果。</summary>
    public DockedCardLayoutResult LastLayoutResult
    {
        get;
        private set;
    }

    /// <summary>
    ///     使用 <see cref="DockedCardLayoutSolver" /> 计算卡片在逻辑视口安全区与可选 <see cref="HudAvoidRectRegistry" />
    ///     约束下的停靠矩形（纯托管可测试数学函数）。
    /// </summary>
    /// <param name="cardSize">卡片逻辑尺寸。</param>
    /// <param name="viewportRect">当前逻辑视口矩形。</param>
    /// <param name="anchor">首选停靠锚位。</param>
    /// <param name="viewportInsets">可选逐边安全区留白。</param>
    /// <param name="viewportMargin">统一安全留白（仅在 <paramref name="viewportInsets" /> 为空时使用）。</param>
    /// <param name="obstacleGap">卡片与障碍物/目标锚点之间的间距。</param>
    /// <param name="avoidRegistry">可选 HUD 避让矩形注册表。</param>
    /// <param name="targetRect">可选目标锚点矩形。</param>
    /// <param name="clampSizeToViewport">是否夹取超出安全区的卡片尺寸。</param>
    /// <returns>布局求解结果。</returns>
    public static DockedCardLayoutResult ComputeDockedLayout(
        Vector2 cardSize,
        Rect2 viewportRect,
        DockedCardAnchor anchor = DockedCardAnchor.BottomRight,
        SafeAreaInsets? viewportInsets = null,
        float viewportMargin = 12f,
        float obstacleGap = 8f,
        HudAvoidRectRegistry? avoidRegistry = null,
        Rect2? targetRect = null,
        bool clampSizeToViewport = false)
    {
        var insets = viewportInsets is { } custom
            ? new UiLayoutInsets(custom.Left, custom.Top, custom.Right, custom.Bottom)
            : UiLayoutInsets.Uniform(float.IsFinite(viewportMargin) ? MathF.Max(0f, viewportMargin) : 12f);

        IReadOnlyList<UiLayoutRect>? obstacles = null;
        if (avoidRegistry is not null)
        {
            var active = avoidRegistry.CollectActiveRects();
            if (active.Count > 0)
            {
                var converted = new UiLayoutRect[active.Count];
                for (var i = 0; i < active.Count; i++)
                {
                    converted[i] = ToLayoutRect(active[i]);
                }

                obstacles = converted;
            }
        }

        var request = new DockedCardLayoutRequest(
            new UiLayoutSize(cardSize.X, cardSize.Y),
            ToLayoutRect(viewportRect))
        {
            Anchor = anchor,
            TargetRect = targetRect is { } target ? ToLayoutRect(target) : null,
            SafeInsets = insets,
            ObstacleGap = obstacleGap,
            ClampSizeToViewport = clampSizeToViewport,
            AvoidRects = obstacles,
        };

        return DockedCardLayoutSolver.Solve(request);
    }

    /// <summary>将无头 <see cref="UiLayoutRect" /> 转换为 Godot <see cref="Rect2" />。</summary>
    /// <param name="rect">纯托管布局矩形。</param>
    /// <returns>等价的 <see cref="Rect2" />。</returns>
    public static Rect2 ToRect2(UiLayoutRect rect) =>
        new(rect.X, rect.Y, rect.Width, rect.Height);

    /// <summary>将 Godot <see cref="Rect2" /> 转换为无头 <see cref="UiLayoutRect" />。</summary>
    /// <param name="rect">Godot 矩形。</param>
    /// <returns>等价的 <see cref="UiLayoutRect" />。</returns>
    public static UiLayoutRect ToLayoutRect(Rect2 rect) =>
        new(rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y);

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Viewport runtime.")]
    public override void _Ready()
    {
        TopLevel = true;
        Visible = false;
        MouseFilter = MouseFilterEnum.Stop;
        _scope.OnViewportResized(this, OnViewportResized);
        _scope.BindToTreeLifecycle(this);
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree runtime.")]
    public override void _ExitTree()
    {
        _layoutGeneration++;
        base._ExitTree();
    }

    /// <summary>显示停靠检查卡并在即时布局及下一帧容器测量收敛后执行停靠与 HUD 避让求解。</summary>
    /// <param name="targetRect">可选目标锚点矩形（在 <see cref="DockedCardAnchor.AnchorTarget" /> 模式下使用）。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control and Viewport runtime.")]
    public void ShowDocked(Rect2? targetRect = null)
    {
        if (!GodotObject.IsInstanceValid(this) || !IsInsideTree())
        {
            return;
        }

        if (targetRect.HasValue)
        {
            TargetAnchorRect = targetRect;
        }

        var generation = ++_layoutGeneration;
        Visible = true;
        RefreshLayout();
        Callable.From(() => RefreshLayoutIfCurrent(generation)).CallDeferred();
    }

    /// <summary>隐藏停靠检查卡并失效待执行的延迟二次重排。</summary>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control runtime.")]
    public void HideCard()
    {
        _layoutGeneration++;
        Visible = false;
    }

    /// <summary>按当前逻辑视口尺寸与已注册 HUD 避让区立即重算并应用卡片位置与尺寸。</summary>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control and Viewport runtime.")]
    public void RefreshLayout()
    {
        if (!GodotObject.IsInstanceValid(this) || !IsInsideTree())
        {
            return;
        }

        var viewportRect = GodotUiLayoutMeasure.ResolveLogicalViewportRect(this);
        if (viewportRect.Size.X <= 0.5f || viewportRect.Size.Y <= 0.5f)
        {
            viewportRect = GetViewport()?.GetVisibleRect() ?? new Rect2(Vector2.Zero, new Vector2(1280f, 720f));
        }

        var wrapWidth = ComputeWrapWidth(viewportRect, ViewportInsets, ViewportMargin, MaxWidth);
        GodotUiLayoutMeasure.SyncWrappedLabelWidths(this, wrapWidth);
        ResetSize();

        var minSize = GetCombinedMinimumSize();
        var cardSize = new Vector2(
            MathF.Max(minSize.X, CustomMinimumSize.X),
            MathF.Max(minSize.Y, CustomMinimumSize.Y));

        var result = ComputeDockedLayout(
            cardSize,
            viewportRect,
            DockAnchor,
            ViewportInsets,
            ViewportMargin,
            ObstacleGap,
            AvoidRegistry,
            TargetAnchorRect,
            ClampSizeToViewport);
        LastLayoutResult = result;
        var placed = ToRect2(result.Rect);
        Position = placed.Position;
        Size = placed.Size;
    }

    /// <summary>
    ///     计算停靠检查卡内部自动换行标签的可用排版宽度（纯托管可测试辅助），
    ///     与 <see cref="ComputeDockedLayout" /> 保持一致：配置 <paramref name="viewportInsets" /> 时按其左右留白扣减，否则扣减双倍 <paramref name="viewportMargin" />。
    /// </summary>
    /// <param name="viewportRect">逻辑视口矩形。</param>
    /// <param name="viewportInsets">可选逐边安全区留白。</param>
    /// <param name="viewportMargin">统一安全留白。</param>
    /// <param name="maxWidth">卡片最大排版宽度。</param>
    /// <returns>不小于 <c>1f</c> 的目标换行宽度（像素）。</returns>
    internal static float ComputeWrapWidth(
        Rect2 viewportRect,
        SafeAreaInsets? viewportInsets,
        float viewportMargin,
        float maxWidth)
    {
        var horizontalInsets = viewportInsets is { } insets
            ? Math.Max(0, insets.Left) + Math.Max(0, insets.Right)
            : (float.IsFinite(viewportMargin) ? MathF.Max(0f, viewportMargin) : 12f) * 2f;
        var available = MathF.Max(1f, viewportRect.Size.X - horizontalInsets);
        return float.IsFinite(maxWidth) && maxWidth > 1f
            ? MathF.Min(maxWidth, available)
            : available;
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Disposes Godot lifecycle subscriptions.")]
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _scope.Dispose();
        }

        base.Dispose(disposing);
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control runtime.")]
    private void OnViewportResized()
    {
        if (Visible && IsInsideTree())
        {
            RefreshLayout();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control runtime.")]
    private void RefreshLayoutIfCurrent(long generation)
    {
        if (generation == _layoutGeneration &&
            GodotObject.IsInstanceValid(this) &&
            Visible &&
            IsInsideTree())
        {
            RefreshLayout();
        }
    }
}
