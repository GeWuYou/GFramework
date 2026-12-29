// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using GFramework.Core.Abstractions.Diagnostics;

namespace GFramework.Godot.UI;

/// <summary>
///     轻量级顶层帧率角标浮层（<see cref="CanvasLayer" />），隐藏时不执行每帧文本分配，
///     可供宿主直接挂载并绑定到设置项中的帧率显示开关。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Engine FPS counter.")]
public partial class GodotFpsOverlay : CanvasLayer
{
    private const double DefaultUpdateIntervalSeconds = 0.25;

    private PanelContainer? _panel;
    private Label? _label;
    private double _elapsed;
    private double _lastDisplayedFps = -1;
    private string? _lastDisplayedText;
    private bool _overlayVisible;
    private IRuntimePerformanceMonitor? _performanceMonitor;
    private bool _showDetailedMetrics;
    private Control.LayoutPreset _cornerPreset = Control.LayoutPreset.TopRight;
    private Vector2 _margin = new(10f, 10f);
    private StyleBox? _panelStyle;
    private int _fontSize = 13;
    private Color _fontColor = new(0.92f, 0.96f, 0.90f, 0.95f);
    private Func<double, RuntimePerformanceSnapshot?, bool, string>? _customFormatter;
    private Func<string?>? _extraLinesProvider;

    /// <summary>
    ///     获取或设置帧率文本刷新周期（秒），默认 <c>0.25</c> 秒。
    /// </summary>
    public double UpdateIntervalSeconds { get; set; } = DefaultUpdateIntervalSeconds;

    /// <summary>
    ///     获取或设置角标停靠预设（默认 <see cref="Control.LayoutPreset.TopRight" />）；修改后自动同步锚点与生长方向。
    /// </summary>
    public Control.LayoutPreset CornerPreset
    {
        get => _cornerPreset;
        set
        {
            _cornerPreset = value;
            ApplyPanelLayout();
        }
    }

    /// <summary>
    ///     获取或设置角标距屏幕边缘的像素外边距（默认 <c>(10, 10)</c>）。
    /// </summary>
    public Vector2 Margin
    {
        get => _margin;
        set
        {
            _margin = value;
            ApplyPanelLayout();
        }
    }

    /// <summary>
    ///     获取或设置自定义角标背景样式；为空时使用内置深色半透明圆角样式。
    /// </summary>
    public StyleBox? PanelStyle
    {
        get => _panelStyle;
        set
        {
            _panelStyle = value;
            ApplyPanelTheme();
        }
    }

    /// <summary>
    ///     获取或设置角标文本字号（默认 <c>13</c>）。
    /// </summary>
    public int FontSize
    {
        get => _fontSize;
        set
        {
            _fontSize = Math.Max(8, value);
            ApplyLabelTheme();
        }
    }

    /// <summary>
    ///     获取或设置角标文本颜色。
    /// </summary>
    public Color FontColor
    {
        get => _fontColor;
        set
        {
            _fontColor = value;
            ApplyLabelTheme();
        }
    }

    /// <summary>
    ///     获取或设置可选的自定义文本格式化器（参数为 FPS、性能快照与详细指标开关）。
    /// </summary>
    public Func<double, RuntimePerformanceSnapshot?, bool, string>? CustomFormatter
    {
        get => _customFormatter;
        set
        {
            _customFormatter = value;
            _lastDisplayedFps = -1;
            _lastDisplayedText = null;
            if (_overlayVisible)
            {
                RefreshDisplay();
            }
        }
    }

    /// <summary>
    ///     获取或设置可选的附加诊断行提供器；当返回非空白文本时将自动以换行方式追加在帧率文本下方。
    ///     修改或清空该属性会自动失效文本缓存并刷新显示。
    /// </summary>
    public Func<string?>? ExtraLinesProvider
    {
        get => _extraLinesProvider;
        set
        {
            _extraLinesProvider = value;
            _lastDisplayedFps = -1;
            _lastDisplayedText = null;
            if (_overlayVisible)
            {
                RefreshDisplay();
            }
        }
    }

    /// <summary>
    ///     获取或设置浮层显隐状态；隐藏时自动停止 <c>_Process</c> 轮询。
    /// </summary>
    public bool IsOverlayVisible
    {
        get => _overlayVisible;
        set
        {
            _overlayVisible = value;
            Visible = value;
            SetProcess(value);
            if (value)
            {
                _elapsed = UpdateIntervalSeconds;
                RefreshDisplay();
            }
        }
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        if (Layer <= 1)
        {
            Layer = 120;
        }

        ProcessMode = ProcessModeEnum.Always;
        EnsureLabel();
        Visible = _overlayVisible;
        SetProcess(_overlayVisible);
        if (_overlayVisible)
        {
            _elapsed = UpdateIntervalSeconds;
            RefreshDisplay();
        }
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (!_overlayVisible)
        {
            return;
        }

        _elapsed += delta;
        var interval = UpdateIntervalSeconds > 0.0 ? UpdateIntervalSeconds : DefaultUpdateIntervalSeconds;
        if (_elapsed < interval)
        {
            return;
        }

        _elapsed = 0.0;
        RefreshDisplay();
    }

    /// <summary>
    ///     可选绑定运行时性能监控器以在角标上追加精简帧耗时与告警计数；未绑定或关闭详情时保持原有纯 FPS 输出。
    /// </summary>
    /// <param name="monitor">运行时性能监控器，传 <see langword="null" /> 可解绑。</param>
    /// <param name="showDetailedMetrics">是否展示平均/P95 帧耗时与告警数。</param>
    public void AttachPerformanceMonitor(IRuntimePerformanceMonitor? monitor, bool showDetailedMetrics = false)
    {
        _performanceMonitor = monitor;
        _showDetailedMetrics = showDetailedMetrics;
        _lastDisplayedFps = -1;
        _lastDisplayedText = null;
        if (_overlayVisible)
        {
            RefreshDisplay();
        }
    }

    /// <summary>
    ///     格式化帧率显示字符串（纯托管辅助方法，便于测试与一致呈现）。
    /// </summary>
    /// <param name="framesPerSecond">当前帧率。</param>
    /// <returns>格式化后的显示文本。</returns>
    public static string FormatFps(double framesPerSecond)
    {
        var rounded = double.IsFinite(framesPerSecond) ? Math.Max(0, (int)Math.Round(framesPerSecond, MidpointRounding.ToEven)) : 0;
        return string.Create(CultureInfo.InvariantCulture, $"FPS {rounded}");
    }

    /// <summary>
    ///     结合可选性能快照格式化精简诊断帧率文本；未启用详细指标或快照为空时退回 <see cref="FormatFps" />。
    /// </summary>
    /// <param name="framesPerSecond">当前帧率。</param>
    /// <param name="snapshot">可选性能快照。</param>
    /// <param name="showDetails">是否附带平均/P95 毫秒耗时与告警计数。</param>
    /// <returns>格式化后的显示文本。</returns>
    public static string FormatDiagnosticFps(
        double framesPerSecond,
        RuntimePerformanceSnapshot? snapshot,
        bool showDetails)
    {
        var baseText = FormatFps(framesPerSecond);
        if (!showDetails || snapshot is null)
        {
            return baseText;
        }

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{baseText} | avg {snapshot.AverageFrameMs:0.0}ms p95 {snapshot.P95FrameMs:0.0}ms W:{snapshot.TotalAlertCount}");
    }

    /// <summary>
    ///     组合主帧率文本（可选使用自定义格式化器）与可选附加诊断行（纯托管辅助方法，便于单元测试）。
    /// </summary>
    /// <param name="framesPerSecond">当前帧率。</param>
    /// <param name="snapshot">可选性能快照。</param>
    /// <param name="showDetails">是否展示详细帧耗时与告警计数。</param>
    /// <param name="customFormatter">可选自定义主行格式化器。</param>
    /// <param name="extraLines">可选附加多行文本；为空或全空白时忽略。</param>
    /// <returns>最终用于展示的角标文本。</returns>
    public static string FormatOverlayText(
        double framesPerSecond,
        RuntimePerformanceSnapshot? snapshot,
        bool showDetails,
        Func<double, RuntimePerformanceSnapshot?, bool, string>? customFormatter = null,
        string? extraLines = null)
    {
        var primary = customFormatter is not null
            ? customFormatter(framesPerSecond, snapshot, showDetails)
            : FormatDiagnosticFps(framesPerSecond, snapshot, showDetails);
        if (string.IsNullOrWhiteSpace(extraLines))
        {
            return primary;
        }

        var trimmedExtra = extraLines.TrimEnd('\r', '\n');
        return string.IsNullOrEmpty(primary)
            ? trimmedExtra
            : $"{primary}\n{trimmedExtra}";
    }

    private void EnsureLabel()
    {
        if (_label is not null && GodotObject.IsInstanceValid(_label) &&
            _panel is not null && GodotObject.IsInstanceValid(_panel))
        {
            return;
        }

        _panel = new PanelContainer
        {
            Name = "FpsPanel",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        ApplyPanelTheme();

        _label = new Label
        {
            Name = "FpsLabel",
            HorizontalAlignment = IsRightAligned(_cornerPreset) ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Text = FormatFps(0),
        };
        ApplyLabelTheme();
        _panel.AddChild(_label);
        AddChild(_panel);
        ApplyPanelLayout();
    }

    private void ApplyPanelTheme()
    {
        if (_panel is null || !GodotObject.IsInstanceValid(_panel))
        {
            return;
        }

        var style = _panelStyle ?? CreateDefaultPanelStyle();
        _panel.AddThemeStyleboxOverride("panel", style);
    }

    private void ApplyLabelTheme()
    {
        if (_label is null || !GodotObject.IsInstanceValid(_label))
        {
            return;
        }

        _label.AddThemeFontSizeOverride("font_size", _fontSize);
        _label.AddThemeColorOverride("font_color", _fontColor);
    }

    private void ApplyPanelLayout()
    {
        if (_panel is null || !GodotObject.IsInstanceValid(_panel))
        {
            return;
        }

        _panel.SetAnchorsAndOffsetsPreset(_cornerPreset, Control.LayoutPresetMode.Minsize);
        var isRight = IsRightAligned(_cornerPreset);
        var isBottom = IsBottomAligned(_cornerPreset);
        _panel.GrowHorizontal = isRight ? Control.GrowDirection.Begin : Control.GrowDirection.End;
        _panel.GrowVertical = isBottom ? Control.GrowDirection.Begin : Control.GrowDirection.End;
        _panel.OffsetLeft = isRight ? -_margin.X : _margin.X;
        _panel.OffsetRight = isRight ? -_margin.X : _margin.X;
        _panel.OffsetTop = isBottom ? -_margin.Y : _margin.Y;
        _panel.OffsetBottom = isBottom ? -_margin.Y : _margin.Y;
        if (_label is not null && GodotObject.IsInstanceValid(_label))
        {
            _label.HorizontalAlignment = isRight ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        }

        _panel.ResetSize();
    }

    private static StyleBoxFlat CreateDefaultPanelStyle()
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.05f, 0.06f, 0.08f, 0.72f),
            ContentMarginLeft = 8f,
            ContentMarginRight = 8f,
            ContentMarginTop = 3f,
            ContentMarginBottom = 3f,
        };
        style.SetCornerRadiusAll(4);
        return style;
    }

    private static bool IsRightAligned(Control.LayoutPreset preset) =>
        preset is Control.LayoutPreset.TopRight or Control.LayoutPreset.BottomRight or Control.LayoutPreset.CenterRight;

    private static bool IsBottomAligned(Control.LayoutPreset preset) =>
        preset is Control.LayoutPreset.BottomLeft or Control.LayoutPreset.BottomRight or Control.LayoutPreset.CenterBottom;

    private void RefreshDisplay()
    {
        if (_label is null || !GodotObject.IsInstanceValid(_label))
        {
            return;
        }

        var fps = Math.Round(Engine.GetFramesPerSecond(), MidpointRounding.ToEven);
        var snapshot = _performanceMonitor is not null && _showDetailedMetrics
            ? _performanceMonitor.CaptureSnapshot()
            : null;
        var extraProvider = ExtraLinesProvider;
        if (CustomFormatter is null && snapshot is null && extraProvider is null && Math.Abs(fps - _lastDisplayedFps) < 0.5)
        {
            return;
        }

        var extraLines = extraProvider?.Invoke();
        var text = FormatOverlayText(fps, snapshot, _showDetailedMetrics, CustomFormatter, extraLines);
        _lastDisplayedFps = fps;
        if (string.Equals(text, _lastDisplayedText, StringComparison.Ordinal))
        {
            return;
        }

        _lastDisplayedText = text;
        SetLabelTextAndResize(text);
    }

    private void SetLabelTextAndResize(string text)
    {
        if (_label is null || !GodotObject.IsInstanceValid(_label))
        {
            return;
        }

        _label.Text = text;
        if (_panel is not null && GodotObject.IsInstanceValid(_panel))
        {
            _panel.ResetSize();
        }
    }
}
