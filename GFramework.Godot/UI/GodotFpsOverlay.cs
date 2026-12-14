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

    private Label? _label;
    private double _elapsed;
    private double _lastDisplayedFps = -1;
    private bool _overlayVisible;
    private IRuntimePerformanceMonitor? _performanceMonitor;
    private bool _showDetailedMetrics;

    /// <summary>
    ///     获取或设置帧率文本刷新周期（秒），默认 <c>0.25</c> 秒。
    /// </summary>
    public double UpdateIntervalSeconds { get; set; } = DefaultUpdateIntervalSeconds;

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

    private void EnsureLabel()
    {
        if (_label is not null && GodotObject.IsInstanceValid(_label))
        {
            return;
        }

        var panel = new PanelContainer
        {
            Name = "FpsPanel",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        panel.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        panel.OffsetLeft = -96f;
        panel.OffsetTop = 10f;
        panel.OffsetRight = -10f;
        panel.OffsetBottom = 38f;

        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.05f, 0.06f, 0.08f, 0.72f),
            ContentMarginLeft = 8f,
            ContentMarginRight = 8f,
            ContentMarginTop = 3f,
            ContentMarginBottom = 3f,
        };
        style.SetCornerRadiusAll(4);
        panel.AddThemeStyleboxOverride("panel", style);

        _label = new Label
        {
            Name = "FpsLabel",
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Text = FormatFps(0),
        };
        _label.AddThemeFontSizeOverride("font_size", 13);
        _label.AddThemeColorOverride("font_color", new Color(0.92f, 0.96f, 0.90f, 0.95f));
        panel.AddChild(_label);
        AddChild(panel);
    }

    private void RefreshDisplay()
    {
        if (_label is null || !GodotObject.IsInstanceValid(_label))
        {
            return;
        }

        var fps = Math.Round(Engine.GetFramesPerSecond(), MidpointRounding.ToEven);
        if (_performanceMonitor is not null && _showDetailedMetrics)
        {
            _lastDisplayedFps = fps;
            _label.Text = FormatDiagnosticFps(fps, _performanceMonitor.CaptureSnapshot(), showDetails: true);
            return;
        }

        if (Math.Abs(fps - _lastDisplayedFps) < 0.5)
        {
            return;
        }

        _lastDisplayedFps = fps;
        _label.Text = FormatFps(fps);
    }
}
