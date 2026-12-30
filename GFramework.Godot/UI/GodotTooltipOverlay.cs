// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     基于 <see cref="CanvasLayer" /> 的非阻塞悬停提示覆盖层：
///     支持悬停延迟与连续切项短延迟、通过 <see cref="GodotUiLayoutMeasure.ComputeClampedPopoverRect(Rect2, Vector2, Rect2, float, float)" /> 整像素防越界定位以及 <c>ThemeTypeVariation</c> 主题变体定制。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree, CanvasLayer, and Control runtime.")]
public partial class GodotTooltipOverlay : CanvasLayer
{
    private PanelContainer? _panel;
    private Label? _titleLabel;
    private Label? _bodyLabel;

    /// <summary>初始化悬停提示覆盖层（默认层级 <c>100</c>，常驻处理模式）。</summary>
    public GodotTooltipOverlay()
    {
        Layer = 100;
        ProcessMode = ProcessModeEnum.Always;
    }

    /// <summary>获取底层纯托管悬停状态机。</summary>
    public TooltipHoverStateMachine StateMachine { get; } = new();

    /// <summary>获取或设置首次悬停延迟（秒，默认 <c>0.35</c>）。</summary>
    public double HoverDelaySeconds
    {
        get => StateMachine.HoverDelaySeconds;
        set => StateMachine.HoverDelaySeconds = value;
    }

    /// <summary>获取或设置连续切项短延迟（秒，默认 <c>0.08</c>）。</summary>
    public double SwitchDelaySeconds
    {
        get => StateMachine.SwitchDelaySeconds;
        set => StateMachine.SwitchDelaySeconds = value;
    }

    /// <summary>获取或设置提示面板最大排版宽度（像素，默认 <c>320f</c>）。</summary>
    public float MaxWidth { get; set; } = 320f;

    /// <summary>获取或设置提示框距视口边缘的最小留白（像素，默认 <c>8f</c>）。</summary>
    public float ViewportMargin { get; set; } = 8f;

    /// <summary>获取或设置提示框与锚点控件之间的间距（像素，默认 <c>6f</c>）。</summary>
    public float AnchorGap { get; set; } = 6f;

    /// <summary>获取或设置面板主题类型变体名称。</summary>
    public string? PanelThemeTypeVariation
    {
        get;
        set;
    }

    /// <summary>获取或设置标题标签主题类型变体名称。</summary>
    public string? TitleThemeTypeVariation
    {
        get;
        set;
    }

    /// <summary>获取或设置正文标签主题类型变体名称。</summary>
    public string? BodyThemeTypeVariation
    {
        get;
        set;
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        Name = "GodotTooltipOverlay";
        _panel = new PanelContainer
        {
            Name = "TooltipPanel",
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        if (!string.IsNullOrWhiteSpace(PanelThemeTypeVariation))
        {
            _panel.ThemeTypeVariation = PanelThemeTypeVariation;
        }
        else
        {
            _panel.AddThemeStyleboxOverride(
                "panel",
                GodotStyleBoxFactory.CreateCard(GodotThemeTokens.CreateDefaultDark()));
        }

        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 4);
        _panel.AddChild(box);

        _titleLabel = new Label
        {
            Name = "TooltipTitle",
            Visible = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        if (!string.IsNullOrWhiteSpace(TitleThemeTypeVariation))
        {
            _titleLabel.ThemeTypeVariation = TitleThemeTypeVariation;
        }

        _bodyLabel = new Label
        {
            Name = "TooltipBody",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        if (!string.IsNullOrWhiteSpace(BodyThemeTypeVariation))
        {
            _bodyLabel.ThemeTypeVariation = BodyThemeTypeVariation;
        }

        box.AddChild(_titleLabel);
        box.AddChild(_bodyLabel);
        AddChild(_panel);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (StateMachine.Update(delta))
        {
            SyncVisualState();
        }
    }

    /// <summary>请求为指定控件展示悬停提示。</summary>
    /// <param name="anchor">锚点控件。</param>
    /// <param name="body">正文内容。</param>
    /// <param name="title">可选标题。</param>
    public void ShowForControl(Control anchor, string body, string? title = null)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        if (!GodotObject.IsInstanceValid(anchor) || !anchor.IsInsideTree())
        {
            return;
        }

        ShowAtRect(anchor, body, anchor.GetGlobalRect(), title);
    }

    /// <summary>请求在指定全局矩形旁展示悬停提示。</summary>
    /// <param name="targetKey">悬停目标键。</param>
    /// <param name="body">正文内容。</param>
    /// <param name="anchorRect">锚点全局矩形。</param>
    /// <param name="title">可选标题。</param>
    public void ShowAtRect(object targetKey, string body, Rect2 anchorRect, string? title = null)
    {
        if (StateMachine.RequestShow(targetKey, body, anchorRect, title))
        {
            SyncVisualState();
        }
    }

    /// <summary>隐藏悬停提示；提供 <paramref name="targetKey" /> 时仅当目标匹配才隐藏。</summary>
    /// <param name="targetKey">可选目标键。</param>
    public void HideTooltip(object? targetKey = null)
    {
        if (StateMachine.RequestHide(targetKey))
        {
            SyncVisualState();
        }
    }

    private void SyncVisualState()
    {
        if (_panel is null || !GodotObject.IsInstanceValid(_panel))
        {
            return;
        }

        if (!StateMachine.IsVisible)
        {
            _panel.Visible = false;
            return;
        }

        var safeMaxWidth = MathF.Max(120f, MaxWidth);
        if (_titleLabel is not null && GodotObject.IsInstanceValid(_titleLabel))
        {
            _titleLabel.Text = StateMachine.ActiveTitle;
            _titleLabel.Visible = !string.IsNullOrWhiteSpace(StateMachine.ActiveTitle);
            _titleLabel.CustomMinimumSize = new Vector2(MathF.Min(safeMaxWidth, 240f), 0f);
        }

        if (_bodyLabel is not null && GodotObject.IsInstanceValid(_bodyLabel))
        {
            _bodyLabel.Text = StateMachine.ActiveBody;
            _bodyLabel.Visible = !string.IsNullOrWhiteSpace(StateMachine.ActiveBody);
            _bodyLabel.CustomMinimumSize = new Vector2(MathF.Min(safeMaxWidth, 240f), 0f);
        }

        _panel.Visible = true;
        GodotUiLayoutMeasure.SyncWrappedLabelWidths(_panel, safeMaxWidth);
        var minSize = _panel.GetCombinedMinimumSize();
        var contentSize = new Vector2(MathF.Min(safeMaxWidth, MathF.Max(minSize.X, 1f)), MathF.Max(minSize.Y, 1f));
        var viewportSize = GodotUiLayoutMeasure.ResolveLogicalViewportSize(_panel);
        var viewportRect = viewportSize.X > 1f && viewportSize.Y > 1f
            ? new Rect2(Vector2.Zero, viewportSize)
            : GetViewport()?.GetVisibleRect() ?? new Rect2(Vector2.Zero, new Vector2(1280f, 720f));
        var placed = TooltipHoverStateMachine.ComputeSnappedRect(
            StateMachine.ActiveAnchor,
            contentSize,
            viewportRect,
            ViewportMargin,
            AnchorGap);
        _panel.Position = placed.Position;
        _panel.Size = placed.Size;
    }
}
