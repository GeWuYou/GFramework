// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Scene;

/// <summary>
///     开箱即用的顶层淡入淡出转场幕布（<see cref="CanvasLayer" /> + 全屏 <see cref="ColorRect" />）：
///     继承 <see cref="GodotSceneTransitionCurtain" /> 并自动提供输入拦截、可配置颜色/时长/层序、
///     无障碍减少动态直切以及异常/取消/离树时的自动解锁与清理。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot CanvasLayer, ColorRect, and SceneTree Tween runtime.")]
public partial class GodotFadeTransitionCurtain : GodotSceneTransitionCurtain
{
    /// <summary>默认转场幕布渲染层序（高于常规 UI 层，低于启动开屏与致命错误覆盖层）。</summary>
    public const int DefaultOverlayLayer = 110;

    /// <summary>默认闭幕淡出时长（秒）。</summary>
    public const double DefaultCloseDurationSeconds = 0.22;

    /// <summary>默认开幕淡入时长（秒）。</summary>
    public const double DefaultOpenDurationSeconds = 0.24;

    private Color _fadeColor = Colors.Black;
    private double _closeDurationSeconds = DefaultCloseDurationSeconds;
    private double _openDurationSeconds = DefaultOpenDurationSeconds;
    private int _overlayLayer = DefaultOverlayLayer;
    private float _currentProgress;
    private ColorRect? _backdrop;

    /// <summary>初始化使用默认黑色、层序 <see cref="DefaultOverlayLayer" /> 与标准时长的淡入淡出转场幕布。</summary>
    public GodotFadeTransitionCurtain()
    {
        Layer = _overlayLayer;
    }

    /// <summary>使用指定的颜色、闭幕/开幕时长、层序与无障碍模式初始化淡入淡出转场幕布。</summary>
    /// <param name="fadeColor">遮罩目标颜色（包含最大不透明度）。</param>
    /// <param name="closeDurationSeconds">闭幕淡出时长（秒；非正数表示瞬时切换）。</param>
    /// <param name="openDurationSeconds">开幕淡入时长（秒；非正数表示瞬时切换）。</param>
    /// <param name="overlayLayer">顶层 <see cref="CanvasLayer.Layer" /> 层序。</param>
    /// <param name="useReducedMotion">是否启用无障碍减少动态模式（跳过补间直接切换）。</param>
    public GodotFadeTransitionCurtain(
        Color fadeColor,
        double closeDurationSeconds = DefaultCloseDurationSeconds,
        double openDurationSeconds = DefaultOpenDurationSeconds,
        int overlayLayer = DefaultOverlayLayer,
        bool useReducedMotion = false)
    {
        _fadeColor = fadeColor;
        _closeDurationSeconds = NormalizeDurationSeconds(closeDurationSeconds);
        _openDurationSeconds = NormalizeDurationSeconds(openDurationSeconds);
        _overlayLayer = NormalizeOverlayLayer(overlayLayer);
        UseReducedMotion = useReducedMotion;
        Layer = _overlayLayer;
    }

    /// <summary>获取或设置淡入淡出遮罩的目标颜色（其 Alpha 分量决定满幕时的最大不透明度，默认纯黑）。</summary>
    public Color FadeColor
    {
        get => _fadeColor;
        set
        {
            _fadeColor = value;
            SyncBackdropColor();
        }
    }

    /// <summary>获取或设置闭幕淡出时长（秒，非有限或负值会被规范化为 <c>0</c>）。</summary>
    public double CloseDurationSeconds
    {
        get => _closeDurationSeconds;
        set => _closeDurationSeconds = NormalizeDurationSeconds(value);
    }

    /// <summary>获取或设置开幕淡入时长（秒，非有限或负值会被规范化为 <c>0</c>）。</summary>
    public double OpenDurationSeconds
    {
        get => _openDurationSeconds;
        set => _openDurationSeconds = NormalizeDurationSeconds(value);
    }

    /// <summary>获取或设置是否启用无障碍减少动态模式；启用时直接跳至起止透明度而不播放补间动画。</summary>
    public bool UseReducedMotion
    {
        get;
        set;
    }

    /// <summary>获取或设置幕布所在的 <see cref="CanvasLayer.Layer" /> 层序（夹取至 Godot 合法层序范围）。</summary>
    public int OverlayLayer
    {
        get => _overlayLayer;
        set
        {
            _overlayLayer = NormalizeOverlayLayer(value);
            Layer = _overlayLayer;
        }
    }

    /// <summary>获取内部创建的全屏 <see cref="ColorRect" /> 实例；尚未初始化时返回 <see langword="null" />。</summary>
    public ColorRect? BackdropRect => _backdrop is not null && GodotObject.IsInstanceValid(_backdrop) ? _backdrop : null;

    /// <inheritdoc />
    protected override Control Curtain => EnsureBackdrop();

    /// <inheritdoc />
    protected override double CloseSeconds => _closeDurationSeconds;

    /// <inheritdoc />
    protected override double OpenSeconds => _openDurationSeconds;

    /// <inheritdoc />
    protected override bool ReducedMotion => UseReducedMotion;

    /// <inheritdoc />
    public override void _Ready()
    {
        if (string.IsNullOrEmpty(Name))
        {
            Name = "GodotFadeTransitionCurtain";
        }

        ProcessMode = ProcessModeEnum.Always;
        Layer = _overlayLayer;
        _ = EnsureBackdrop();
    }

    /// <inheritdoc />
    protected override void SetProgress(float progress)
    {
        _currentProgress = float.IsFinite(progress) ? Math.Clamp(progress, 0f, 1f) : 0f;
        var backdrop = EnsureBackdrop();
        if (backdrop.Material is ShaderMaterial)
        {
            base.SetProgress(_currentProgress);
            return;
        }

        backdrop.Modulate = ComputeBackdropModulate(_currentProgress, _fadeColor.A);
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        base._ExitTree();
        if (_backdrop is not null && !GodotObject.IsInstanceValid(_backdrop))
        {
            _backdrop = null;
        }
    }

    /// <summary>将转场时长规范化为非负有限秒数（纯托管可测试辅助）。</summary>
    /// <param name="seconds">原始时长（秒）。</param>
    /// <returns>规范化后的非负有限时长。</returns>
    internal static double NormalizeDurationSeconds(double seconds) =>
        double.IsFinite(seconds) && seconds > 0d ? seconds : 0d;

    /// <summary>计算给定归一化进度与目标不透明度下的有效 Alpha 值（纯托管可测试辅助）。</summary>
    /// <param name="progress">归一化转场进度（<c>0..1</c>）。</param>
    /// <param name="targetAlpha">幕布满幕时的目标不透明度（<c>0..1</c>）。</param>
    /// <returns>夹取至 <c>[0, 1]</c> 的有效 Alpha 值。</returns>
    internal static float ComputeEffectiveAlpha(float progress, float targetAlpha)
    {
        var normalizedProgress = float.IsFinite(progress) ? Math.Clamp(progress, 0f, 1f) : 0f;
        var normalizedTarget = float.IsFinite(targetAlpha) ? Math.Clamp(targetAlpha, 0f, 1f) : 1f;
        return normalizedProgress * normalizedTarget;
    }

    /// <summary>根据当前归一化进度与目标不透明度计算背景 <c>Modulate</c> 颜色（纯托管可测试辅助）。</summary>
    /// <param name="progress">归一化转场进度（<c>0..1</c>）。</param>
    /// <param name="targetAlpha">幕布满幕时的目标不透明度（<c>0..1</c>）。</param>
    /// <returns>应用有效 Alpha 的白色调制颜色。</returns>
    internal static Color ComputeBackdropModulate(float progress, float targetAlpha) =>
        new(1f, 1f, 1f, ComputeEffectiveAlpha(progress, targetAlpha));

    /// <summary>将覆盖层层序夹取至 Godot <see cref="CanvasLayer.Layer" /> 允许的常规整数区间（纯托管可测试辅助）。</summary>
    /// <param name="layer">原始层序。</param>
    /// <returns>安全层序值。</returns>
    internal static int NormalizeOverlayLayer(int layer) => Math.Clamp(layer, -128, 128);

    private ColorRect EnsureBackdrop()
    {
        if (_backdrop is not null && GodotObject.IsInstanceValid(_backdrop))
        {
            return _backdrop;
        }

        var backdrop = new ColorRect
        {
            Name = "FadeBackdrop",
            Color = new Color(_fadeColor.R, _fadeColor.G, _fadeColor.B, 1f),
            Modulate = ComputeBackdropModulate(_currentProgress, _fadeColor.A),
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(backdrop);
        _backdrop = backdrop;
        return backdrop;
    }

    private void SyncBackdropColor()
    {
        if (_backdrop is not null && GodotObject.IsInstanceValid(_backdrop))
        {
            _backdrop.Color = new Color(_fadeColor.R, _fadeColor.G, _fadeColor.B, 1f);
            if (_backdrop.Material is not ShaderMaterial)
            {
                _backdrop.Modulate = ComputeBackdropModulate(_currentProgress, _fadeColor.A);
            }
        }
    }
}
