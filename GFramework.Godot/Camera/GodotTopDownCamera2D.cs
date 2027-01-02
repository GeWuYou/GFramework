// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Godot.Input;

namespace GFramework.Godot.Camera;

/// <summary>
///     通用 2D 俯视策略相机控制器：支持滚轮缩放、中键/右键拖拽（区分短按与拖拽阈值）、方向键平移、
///     窗口焦点感知的边缘滚动、自适应世界边界夹取、屏幕震动偏移与电影式平滑运镜。
/// </summary>
public partial class GodotTopDownCamera2D : Camera2D
{
    private const int MaxCachedActionNames = 32;
    private const float PostDragEdgePanCooldownSeconds = 0.12f;
    private const byte PanUpKeyboardBit = 1 << 0;
    private const byte PanDownKeyboardBit = 1 << 1;
    private const byte PanLeftKeyboardBit = 1 << 2;
    private const byte PanRightKeyboardBit = 1 << 3;
    private readonly Dictionary<string, StringName> _actionNameCache = new(StringComparer.Ordinal);
    private GodotTopDownCameraOptions _options = new();
    private Rect2 _worldBounds = new(0f, 0f, 1600f, 1200f);
    private float _minZoom = 0.50f;
    private bool _middleDragging;
    private bool _rightPending;
    private bool _rightDragging;
    private InputEventMouseButton? _consumedRightDragReleaseEvent;
    private byte _keyboardTriggeredPanMask;
    private Vector2 _rightDownScreen;
    private Vector2 _lastMouseScreen;
    private bool _edgePanEnabled = true;
    private float _panSpeedScale = 1.0f;
    private float _zoomSpeedScale = 1.0f;
    private bool _edgePanSuppressed;
    private bool _inputBlocked;
    private bool _mouseInWindow = true;
    private bool _hasMouseMovedInViewport;
    private float _edgePanHoldTime;
    private float _edgePanCooldownRemaining;
    private float _targetZoom = 1.0f;
    private bool _hasTargetZoom;
    private Vector2 _zoomAnchorScreenPosition;
    private bool _useCursorAnchorForSmoothZoom;
    private Tween? _panTween;
    private Window? _boundWindow;

    /// <summary>获取或设置相机行为参数选项。</summary>
    public GodotTopDownCameraOptions Options
    {
        get => _options;
        set
        {
            _options = value ?? throw new ArgumentNullException(nameof(value));
            _minZoom = ComputeMinZoomForExtent(MathF.Max(_worldBounds.Size.X, _worldBounds.Size.Y), _options);
        }
    }

    /// <summary>获取当前世界边界对应的自适应最小缩放倍率。</summary>
    public float CurrentMinZoom => _minZoom;

    /// <summary>获取当前世界边界矩形。</summary>
    public Rect2 WorldBounds => _worldBounds;

    /// <summary>获取或设置是否启用屏幕边缘滚动。</summary>
    public bool EdgePanEnabled
    {
        get => _edgePanEnabled;
        set => _edgePanEnabled = value;
    }

    /// <summary>获取或设置是否临时抑制边缘滚动（例如鼠标悬停在 HUD 面板上时）。</summary>
    public bool EdgePanSuppressed
    {
        get => _edgePanSuppressed;
        set => _edgePanSuppressed = value;
    }

    /// <summary>获取当前生效的平移速度倍率（只读探测属性，便于测试与诊断）。</summary>
    public float PanSpeedScale => _panSpeedScale;

    /// <summary>获取当前生效的缩放速度倍率（只读探测属性，便于测试与诊断）。</summary>
    public float ZoomSpeedScale => _zoomSpeedScale;

    /// <summary>获取当前相机输入是否处于阻塞状态（只读探测属性）。</summary>
    public bool IsInputBlocked => _inputBlocked;

    /// <summary>获取当前是否正处于中键或右键拖拽平移状态（只读探测属性）。</summary>
    public bool IsDragging => _middleDragging || _rightDragging;

    /// <summary>获取跳转聚焦后剩余的边缘滚动冷却时间（秒，只读探测属性）。</summary>
    public float EdgePanCooldownRemaining => _edgePanCooldownRemaining;

    /// <summary>获取当前边缘滚动连续驻留坡道计时（秒，只读探测属性）。</summary>
    public float EdgePanHoldTime => _edgePanHoldTime;

    /// <summary>获取指针当前是否位于窗口内（只读探测属性）。</summary>
    public bool IsMouseInWindow => _mouseInWindow;

    /// <summary>获取当前是否存在正在运行的平滑运镜补间（只读探测属性）。</summary>
    public bool HasSmoothPanTween => _panTween is not null && GodotObject.IsInstanceValid(_panTween);

    /// <summary>获取平滑滚轮缩放当前追踪的目标缩放倍率（只读探测属性）。</summary>
    public float TargetZoom => _targetZoom;

    /// <summary>
    ///     捕获当前相机状态的不可变探测快照（供集成测试与调试覆盖层原子读取）。
    /// </summary>
    /// <returns>相机探测快照。</returns>
    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Camera2D transform properties.")]
    public TopDownCameraProbeSnapshot CaptureProbeSnapshot()
    {
        return new TopDownCameraProbeSnapshot(
            Position,
            Zoom.X,
            _targetZoom,
            _minZoom,
            _worldBounds,
            _inputBlocked,
            IsDragging,
            _edgePanEnabled,
            _edgePanSuppressed,
            _edgePanHoldTime,
            _edgePanCooldownRemaining,
            _mouseInWindow,
            HasSmoothPanTween,
            _panSpeedScale,
            _zoomSpeedScale);
    }

    /// <summary>
    ///     确定性注入窗口指针状态（供无头或自动化集成测试在不移动系统光标的前提下测试边缘滚动）。
    /// </summary>
    /// <param name="mouseInWindow">指针是否位于窗口内。</param>
    /// <param name="hasMouseMovedInViewport">视口内是否已收到指针移动事件。</param>
    public void SetProbeWindowState(bool mouseInWindow, bool hasMouseMovedInViewport = true)
    {
        _mouseInWindow = mouseInWindow;
        _hasMouseMovedInViewport = hasMouseMovedInViewport;
        if (!mouseInWindow)
        {
            _edgePanHoldTime = 0f;
        }
    }

    /// <summary>
    ///     判定当前按下的修饰键集合是否命中全局或单类操作的修饰键抑制配置（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="activeModifiers">当前按下的键盘修饰键位标志。</param>
    /// <param name="globalSuppressModifiers">全局修饰键抑制掩码。</param>
    /// <param name="actionSuppressModifiers">具体操作（键盘平移/拖拽/滚轮）的附加修饰键抑制掩码。</param>
    /// <returns>命中任意已配置的抑制修饰键时返回 <see langword="true" />。</returns>
    public static bool IsModifierSuppressed(
        CameraInputModifiers activeModifiers,
        CameraInputModifiers globalSuppressModifiers,
        CameraInputModifiers actionSuppressModifiers = CameraInputModifiers.None)
    {
        var mask = globalSuppressModifiers | actionSuppressModifiers;
        return mask != CameraInputModifiers.None && (activeModifiers & mask) != CameraInputModifiers.None;
    }

    /// <summary>将四个布尔修饰键状态组合为 <see cref="CameraInputModifiers" /> 位标志（纯托管静态辅助）。</summary>
    /// <param name="ctrlPressed">是否按下 Ctrl。</param>
    /// <param name="altPressed">是否按下 Alt。</param>
    /// <param name="shiftPressed">是否按下 Shift。</param>
    /// <param name="metaPressed">是否按下 Meta/Command。</param>
    /// <returns>组合后的修饰键位标志。</returns>
    public static CameraInputModifiers CombineModifiers(
        bool ctrlPressed,
        bool altPressed = false,
        bool shiftPressed = false,
        bool metaPressed = false)
    {
        var flags = CameraInputModifiers.None;
        if (ctrlPressed)
        {
            flags |= CameraInputModifiers.Ctrl;
        }

        if (altPressed)
        {
            flags |= CameraInputModifiers.Alt;
        }

        if (shiftPressed)
        {
            flags |= CameraInputModifiers.Shift;
        }

        if (metaPressed)
        {
            flags |= CameraInputModifiers.Meta;
        }

        return flags;
    }

    /// <summary>
    ///     无引擎确定性相机单帧推进探针（纯托管静态方法）：串联帧间隔夹取、跳转冷却衰减、平滑缩放、
    ///     修饰键抑制感知的键盘平移以及边界夹取，供单元测试与确定性回放验证完整运动契约。
    /// </summary>
    /// <param name="position">当前世界坐标。</param>
    /// <param name="zoom">当前缩放倍率。</param>
    /// <param name="targetZoom">当前目标缩放倍率。</param>
    /// <param name="worldBounds">世界边界矩形。</param>
    /// <param name="options">相机选项配置。</param>
    /// <param name="deltaSeconds">原始帧时间增量（秒）。</param>
    /// <param name="keyboardDirection">键盘平移方向输入。</param>
    /// <param name="activeModifiers">当前按下的键盘修饰键。</param>
    /// <param name="isInputBlocked">是否处于输入阻塞状态。</param>
    /// <param name="isTextInputFocused">焦点是否位于文本输入框。</param>
    /// <param name="panSpeedScale">平移速度倍率（默认 <c>1f</c>）。</param>
    /// <param name="edgePanCooldownRemaining">当前剩余的跳转后边缘滚动冷却时间（秒）。</param>
    /// <returns>推进后的位置、缩放、目标缩放与剩余冷却时间。</returns>
    public static (Vector2 NextPosition, float NextZoom, float NextTargetZoom, float NextEdgeCooldown) StepDeterministicFrame(
        Vector2 position,
        float zoom,
        float targetZoom,
        Rect2 worldBounds,
        GodotTopDownCameraOptions? options,
        double deltaSeconds,
        Vector2 keyboardDirection,
        CameraInputModifiers activeModifiers = CameraInputModifiers.None,
        bool isInputBlocked = false,
        bool isTextInputFocused = false,
        float panSpeedScale = 1.0f,
        float edgePanCooldownRemaining = 0f)
    {
        var opt = options ?? new GodotTopDownCameraOptions();
        var dt = ClampDeltaSeconds(deltaSeconds, opt.MaxDeltaSeconds);
        var nextCooldown = ComputePostJumpCooldownRemaining(edgePanCooldownRemaining, dt);
        var minZoom = ComputeMinZoomForExtent(MathF.Max(worldBounds.Size.X, worldBounds.Size.Y), opt);
        var externalSuppressed = opt.PanSuppressPredicate?.Invoke() ?? false;
        var nextZoom = Math.Clamp(zoom, minZoom, opt.MaxZoom);
        var nextTarget = Math.Clamp(targetZoom, minZoom, opt.MaxZoom);

        if (opt.SmoothZoomEnabled)
        {
            var (resolvedZoom, resolvedTarget, _) = ResolveSmoothZoomFrame(
                nextZoom,
                nextTarget,
                useCursorAnchor: false,
                isInputBlocked,
                externalSuppressed,
                minZoom,
                opt.MaxZoom,
                opt.SmoothZoomSpeed,
                dt);
            nextZoom = resolvedZoom;
            nextTarget = resolvedTarget;
        }

        var nextPos = position;
        var modifierSuppressed = IsModifierSuppressed(
            activeModifiers,
            opt.SuppressInputModifiers,
            opt.SuppressKeyboardPanModifiers);
        if (!modifierSuppressed &&
            !ShouldSuppressKeyboardPan(isInputBlocked, isTextInputFocused, opt.SuppressPanWhenTextInputFocused, externalSuppressed) &&
            keyboardDirection != Vector2.Zero)
        {
            var safeScale = Math.Clamp(panSpeedScale, 0.5f, 2.0f);
            nextPos += keyboardDirection.Normalized() * (opt.KeyboardPanSpeed * safeScale / MathF.Max(minZoom, nextZoom)) * dt;
        }

        nextPos = ClampPosition(nextPos, worldBounds, opt.BoundsPaddingPx);
        return (nextPos, nextZoom, nextTarget, nextCooldown);
    }

    /// <summary>
    ///     夹取帧时间增量以防止断点恢复或长卡顿造成相机位置与缩放瞬移（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="deltaSeconds">原始帧时间增量（秒）。</param>
    /// <param name="maxDeltaSeconds">允许的最大单帧时间上限（秒，默认 <c>0.05f</c>）。</param>
    /// <returns>非负且不超过上限的帧时间增量。</returns>
    public static float ClampDeltaSeconds(double deltaSeconds, float maxDeltaSeconds = 0.05f)
    {
        if (!double.IsFinite(deltaSeconds) || deltaSeconds <= 0.0)
        {
            return 0f;
        }

        var dt = (float)deltaSeconds;
        if (!float.IsFinite(maxDeltaSeconds) || maxDeltaSeconds <= 0f)
        {
            return dt;
        }

        return MathF.Min(dt, maxDeltaSeconds);
    }

    /// <summary>
    ///     使用帧率无关指数阻尼 <c>1 - exp(-speed * dt)</c> 推进平滑缩放倍率（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="currentZoom">当前缩放倍率。</param>
    /// <param name="targetZoom">目标缩放倍率。</param>
    /// <param name="speed">指数逼近速率系数（非正数时直接跳至目标值）。</param>
    /// <param name="deltaSeconds">夹取后的帧时间增量（秒）。</param>
    /// <param name="snapThreshold">收敛吸附阈值（默认 <c>0.0005f</c>）。</param>
    /// <returns>本帧平滑后的缩放倍率。</returns>
    public static float StepExponentialZoom(
        float currentZoom,
        float targetZoom,
        float speed,
        float deltaSeconds,
        float snapThreshold = 0.0005f)
    {
        if (!float.IsFinite(targetZoom))
        {
            return currentZoom;
        }

        if (!float.IsFinite(currentZoom))
        {
            return targetZoom;
        }

        if (!float.IsFinite(speed) || speed <= 0f)
        {
            return targetZoom;
        }

        if (!float.IsFinite(deltaSeconds) || deltaSeconds <= 0f)
        {
            return currentZoom;
        }

        var alpha = 1f - MathF.Exp(-speed * deltaSeconds);
        var next = currentZoom + ((targetZoom - currentZoom) * alpha);
        var threshold = float.IsFinite(snapThreshold) && snapThreshold >= 0f ? snapThreshold : 0.0005f;
        return MathF.Abs(targetZoom - next) <= threshold ? targetZoom : next;
    }

    /// <summary>
    ///     结合窗口焦点状态与实时鼠标按键物理状态消除粘滞拖拽（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="middleDragging">当前中键拖拽标记。</param>
    /// <param name="rightPending">当前右键待判定拖拽标记。</param>
    /// <param name="rightDragging">当前右键拖拽标记。</param>
    /// <param name="isMiddlePressed">底层输入系统报告的中键物理按下状态。</param>
    /// <param name="isRightPressed">底层输入系统报告的右键物理按下状态。</param>
    /// <param name="hasWindowFocus">窗口当前是否持有焦点。</param>
    /// <returns>修正后的拖拽状态三元组。</returns>
    public static (bool MiddleDragging, bool RightPending, bool RightDragging) ResolveStickyDragState(
        bool middleDragging,
        bool rightPending,
        bool rightDragging,
        bool isMiddlePressed,
        bool isRightPressed,
        bool hasWindowFocus)
    {
        if (!hasWindowFocus)
        {
            return (false, false, false);
        }

        var nextMiddle = middleDragging && isMiddlePressed;
        var nextRightPending = rightPending && isRightPressed;
        var nextRightDragging = rightDragging && isRightPressed;
        return (nextMiddle, nextRightPending, nextRightDragging);
    }

    /// <summary>
    ///     判定当前帧是否应抑制平滑滚轮缩放（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="isInputBlocked">是否处于显式输入阻塞态。</param>
    /// <param name="externalGateSuppressed">外部抑制闸门回调是否返回 <see langword="true" />。</param>
    /// <returns>输入阻塞或外部抑制闸门激活时返回 <see langword="true" />。</returns>
    public static bool ShouldSuppressSmoothZoom(bool isInputBlocked, bool externalGateSuppressed)
    {
        return isInputBlocked || externalGateSuppressed;
    }

    /// <summary>
    ///     评估单帧平滑滚轮缩放状态推进结果（纯托管静态方法，便于单元测试）：
    ///     当正在执行脚本运镜/缩放补间（<paramref name="hasActiveSmoothPanTween" /> 为 <see langword="true" />）时，
    ///     保留脚本目标缩放且不推进滚轮平滑缩放（即使当前处于输入阻塞态，也不会用中间帧缩放覆盖脚本目标）；
    ///     当无活跃补间且输入阻塞或外部抑制闸门激活时，立即冻结当前缩放并将排队中的目标缩放吸附回 <paramref name="currentZoom" />、
    ///     清除光标锚点标志，防止打开模态弹窗后镜头在背后继续缩放或漂移。
    /// </summary>
    /// <param name="currentZoom">当前缩放倍率。</param>
    /// <param name="targetZoom">排队中的平滑目标缩放倍率。</param>
    /// <param name="useCursorAnchor">当前是否启用光标锚点缩放补偿。</param>
    /// <param name="isInputBlocked">是否处于显式输入阻塞态。</param>
    /// <param name="externalGateSuppressed">外部抑制闸门回调是否返回 <see langword="true" />。</param>
    /// <param name="minZoom">允许的最小缩放倍率。</param>
    /// <param name="maxZoom">允许的最大缩放倍率。</param>
    /// <param name="smoothZoomSpeed">平滑指数缩放速率系数。</param>
    /// <param name="deltaSeconds">夹取后的帧时间增量（秒）。</param>
    /// <param name="hasActiveSmoothPanTween">当前是否存在正在运行的脚本运镜/缩放补间。</param>
    /// <returns>
    ///     包含本帧输出缩放 <c>NextZoom</c>、更新后目标缩放 <c>NextTargetZoom</c> 以及是否保留光标锚点 <c>KeepCursorAnchor</c> 的三元组。
    /// </returns>
    public static (float NextZoom, float NextTargetZoom, bool KeepCursorAnchor) ResolveSmoothZoomFrame(
        float currentZoom,
        float targetZoom,
        bool useCursorAnchor,
        bool isInputBlocked,
        bool externalGateSuppressed,
        float minZoom,
        float maxZoom,
        float smoothZoomSpeed,
        float deltaSeconds,
        bool hasActiveSmoothPanTween = false)
    {
        if (hasActiveSmoothPanTween)
        {
            return (currentZoom, targetZoom, false);
        }

        if (ShouldSuppressSmoothZoom(isInputBlocked, externalGateSuppressed))
        {
            return (currentZoom, currentZoom, false);
        }

        var clampedTarget = Math.Clamp(targetZoom, minZoom, maxZoom);
        if (MathF.Abs(clampedTarget - currentZoom) <= 0.0001f)
        {
            return (currentZoom, clampedTarget, false);
        }

        var nextZoom = StepExponentialZoom(currentZoom, clampedTarget, smoothZoomSpeed, deltaSeconds);
        var keepAnchor = useCursorAnchor && MathF.Abs(clampedTarget - nextZoom) > 0.0001f;
        return (nextZoom, clampedTarget, keepAnchor);
    }

    /// <summary>
    ///     判定当前帧是否应抑制键盘平移（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="isInputBlocked">是否处于显式输入阻塞态。</param>
    /// <param name="isTextInputFocused">当前焦点是否位于文本输入控件。</param>
    /// <param name="suppressWhenTextFocused">选项是否要求在文本输入聚焦时抑制平移。</param>
    /// <param name="externalGateSuppressed">外部抑制闸门回调是否返回 <see langword="true" />。</param>
    /// <returns>应抑制键盘平移时返回 <see langword="true" />。</returns>
    public static bool ShouldSuppressKeyboardPan(
        bool isInputBlocked,
        bool isTextInputFocused,
        bool suppressWhenTextFocused,
        bool externalGateSuppressed)
    {
        return isInputBlocked || externalGateSuppressed || (suppressWhenTextFocused && isTextInputFocused);
    }

    /// <summary>
    ///     判定当前帧是否应抑制屏幕边缘滚动（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="isInputBlocked">是否处于显式输入阻塞态。</param>
    /// <param name="edgePanEnabled">边缘滚动总开关是否开启。</param>
    /// <param name="edgePanSuppressed">是否通过属性显式临时抑制边缘滚动。</param>
    /// <param name="isHoveringBlockingGui">光标当前是否悬停在拦截鼠标的 GUI 控件上。</param>
    /// <param name="suppressOverGui">选项是否要求悬停 GUI 时抑制边缘滚动。</param>
    /// <param name="externalGateSuppressed">外部抑制闸门回调是否返回 <see langword="true" />。</param>
    /// <returns>应抑制边缘滚动时返回 <see langword="true" />。</returns>
    public static bool ShouldSuppressEdgePan(
        bool isInputBlocked,
        bool edgePanEnabled,
        bool edgePanSuppressed,
        bool isHoveringBlockingGui,
        bool suppressOverGui,
        bool externalGateSuppressed)
    {
        return isInputBlocked ||
               !edgePanEnabled ||
               edgePanSuppressed ||
               externalGateSuppressed ||
               (suppressOverGui && isHoveringBlockingGui);
    }

    /// <summary>计算推进 <paramref name="deltaSeconds" /> 后的剩余跳转后边缘滚动冷却时间（纯托管静态方法，便于单元测试）。</summary>
    /// <param name="currentCooldownSeconds">当前剩余冷却秒数。</param>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <returns>推进后的剩余冷却秒数（不小于 <c>0f</c>）。</returns>
    public static float ComputePostJumpCooldownRemaining(float currentCooldownSeconds, float deltaSeconds)
    {
        if (!float.IsFinite(currentCooldownSeconds) || currentCooldownSeconds <= 0f)
        {
            return 0f;
        }

        if (!float.IsFinite(deltaSeconds) || deltaSeconds <= 0f)
        {
            return currentCooldownSeconds;
        }

        return MathF.Max(0f, currentCooldownSeconds - deltaSeconds);
    }

    /// <summary>按世界像素跨度计算自适应最小缩放下限（纯托管静态方法，便于单元测试）。</summary>
    /// <param name="maxWorldExtentPx">世界边界宽高的较大值（像素）。</param>
    /// <param name="options">可选相机参数。</param>
    /// <returns>位于 <c>[AbsoluteMinZoom, DefaultMinZoom]</c> 之间的缩放下限。</returns>
    public static float ComputeMinZoomForExtent(float maxWorldExtentPx, GodotTopDownCameraOptions? options = null)
    {
        var opt = options ?? new GodotTopDownCameraOptions();
        var refExtent = MathF.Max(1f, opt.ZoomScaleReferenceExtentPx);
        var extent = MathF.Max(refExtent, maxWorldExtentPx);
        return Math.Clamp(opt.DefaultMinZoom * MathF.Sqrt(refExtent / extent), opt.AbsoluteMinZoom, opt.DefaultMinZoom);
    }

    /// <summary>
    ///     计算以屏幕光标为锚点从 <paramref name="oldZoom" /> 缩放到 <paramref name="newZoom" /> 后的新相机中心世界坐标，
    ///     使光标指向的世界点在缩放前后保持同一屏幕位置（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="cameraPosition">缩放前相机世界坐标。</param>
    /// <param name="viewportSize">视口像素尺寸。</param>
    /// <param name="cursorScreenPosition">光标在视口中的像素坐标。</param>
    /// <param name="oldZoom">缩放前缩放倍率（正数）。</param>
    /// <param name="newZoom">缩放后缩放倍率（正数）。</param>
    /// <returns>保持光标世界锚点不变的新相机世界坐标。</returns>
    public static Vector2 ComputeCursorAnchoredZoomPosition(
        Vector2 cameraPosition,
        Vector2 viewportSize,
        Vector2 cursorScreenPosition,
        float oldZoom,
        float newZoom)
    {
        if (!float.IsFinite(oldZoom) || !float.IsFinite(newZoom) || oldZoom <= 0.0001f || newZoom <= 0.0001f)
        {
            return cameraPosition;
        }

        var cursorOffsetFromCenter = cursorScreenPosition - (viewportSize * 0.5f);
        var worldUnderCursor = cameraPosition + (cursorOffsetFromCenter / oldZoom);
        return worldUnderCursor - (cursorOffsetFromCenter / newZoom);
    }

    /// <summary>将世界坐标夹取到含留白的世界边界内（纯托管静态方法，便于单元测试）。</summary>
    /// <param name="position">目标世界坐标。</param>
    /// <param name="worldBounds">世界边界矩形。</param>
    /// <param name="paddingPx">四边留白像素宽度。</param>
    /// <returns>夹取后的世界坐标。</returns>
    public static Vector2 ClampPosition(Vector2 position, Rect2 worldBounds, float paddingPx = 140f)
    {
        var pad = MathF.Max(0f, paddingPx);
        return new Vector2(
            Math.Clamp(position.X, worldBounds.Position.X - pad, worldBounds.End.X + pad),
            Math.Clamp(position.Y, worldBounds.Position.Y - pad, worldBounds.End.Y + pad));
    }

    /// <summary>根据鼠标位置与视口尺寸计算归一化边缘滚动方向向量（纯托管静态方法，便于单元测试）。</summary>
    /// <param name="mousePosition">鼠标在视口中的像素坐标。</param>
    /// <param name="viewportSize">视口像素尺寸。</param>
    /// <param name="marginPx">边缘触发带宽度（像素）。</param>
    /// <returns>各分量在 <c>[-1, 1]</c> 范围内的边缘推力向量。</returns>
    public static Vector2 ComputeEdgePanVector(Vector2 mousePosition, Vector2 viewportSize, float marginPx)
    {
        if (marginPx <= 0f || viewportSize.X <= marginPx * 2f || viewportSize.Y <= marginPx * 2f)
        {
            return Vector2.Zero;
        }

        if (mousePosition.X < -2f || mousePosition.Y < -2f ||
            mousePosition.X > viewportSize.X + 2f || mousePosition.Y > viewportSize.Y + 2f)
        {
            return Vector2.Zero;
        }

        var vec = Vector2.Zero;
        if (mousePosition.X <= marginPx)
        {
            vec.X = -Mathf.Lerp(0.55f, 1f, Math.Clamp((marginPx - mousePosition.X) / marginPx, 0f, 1f));
        }
        else if (mousePosition.X >= viewportSize.X - marginPx)
        {
            vec.X = Mathf.Lerp(0.55f, 1f, Math.Clamp((mousePosition.X - (viewportSize.X - marginPx)) / marginPx, 0f, 1f));
        }

        if (mousePosition.Y <= marginPx)
        {
            vec.Y = -Mathf.Lerp(0.55f, 1f, Math.Clamp((marginPx - mousePosition.Y) / marginPx, 0f, 1f));
        }
        else if (mousePosition.Y >= viewportSize.Y - marginPx)
        {
            vec.Y = Mathf.Lerp(0.55f, 1f, Math.Clamp((mousePosition.Y - (viewportSize.Y - marginPx)) / marginPx, 0f, 1f));
        }

        return vec;
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Window runtime.")]
    public override void _EnterTree()
    {
        BindWindow();
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Window runtime.")]
    public override void _Ready()
    {
        Enabled = true;
        PositionSmoothingEnabled = false;
        BindWindow();
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Window runtime.")]
    public override void _ExitTree()
    {
        CancelSmoothPan();
        ClearDragState();
        UnbindWindow();
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Window notification stream.")]
    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut || what == NotificationWMWindowFocusOut)
        {
            ClearDragState();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Window runtime.")]
    private void BindWindow()
    {
        var window = GetWindow();
        if (ReferenceEquals(_boundWindow, window) &&
            _boundWindow is not null &&
            GodotObject.IsInstanceValid(_boundWindow))
        {
            return;
        }

        UnbindWindow();
        if (window is not null && GodotObject.IsInstanceValid(window))
        {
            _boundWindow = window;
            _boundWindow.MouseEntered += OnWindowMouseEntered;
            _boundWindow.MouseExited += OnWindowMouseExited;
            _boundWindow.FocusExited += OnWindowFocusExited;
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Window runtime.")]
    private void UnbindWindow()
    {
        if (_boundWindow is not null)
        {
            if (GodotObject.IsInstanceValid(_boundWindow))
            {
                _boundWindow.MouseEntered -= OnWindowMouseEntered;
                _boundWindow.MouseExited -= OnWindowMouseExited;
                _boundWindow.FocusExited -= OnWindowFocusExited;
            }

            _boundWindow = null;
        }
    }

    /// <summary>设置平移与缩放速度倍率（夹取至 <c>[0.5, 2.0]</c>）。</summary>
    /// <param name="panSpeedScale">平移速度倍率。</param>
    /// <param name="zoomSpeedScale">滚轮缩放速度倍率。</param>
    public void SetSpeedScales(float panSpeedScale, float zoomSpeedScale)
    {
        _panSpeedScale = Math.Clamp(panSpeedScale, 0.5f, 2.0f);
        _zoomSpeedScale = Math.Clamp(zoomSpeedScale, 0.5f, 2.0f);
    }

    /// <summary>设置是否阻塞所有相机输入（阻塞时立即清除拖拽状态，并在首次进入阻塞时清理失步的平移动作）。</summary>
    /// <param name="blocked">是否阻塞。</param>
    public void SetInputBlocked(bool blocked)
    {
        var enteredBlocked = !_inputBlocked && blocked;
        _inputBlocked = blocked;
        if (blocked)
        {
            ClearDragState();
            if (enteredBlocked)
            {
                ReleaseStalePanActions(forceReleaseWhenUnfocused: true);
            }
        }
    }

    /// <summary>按新世界边界初始化相机位置与默认缩放。</summary>
    /// <param name="worldBounds">世界像素边界。</param>
    /// <param name="focusWorld">初始聚焦的世界坐标。</param>
    /// <param name="initialZoom">可选初始缩放倍率；为空时使用 <see cref="GodotTopDownCameraOptions.DefaultFrameZoom" />。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Camera2D transform properties.")]
    public void FrameMap(Rect2 worldBounds, Vector2 focusWorld, float? initialZoom = null)
    {
        CancelSmoothPan();
        _worldBounds = worldBounds;
        _minZoom = ComputeMinZoomForExtent(MathF.Max(worldBounds.Size.X, worldBounds.Size.Y), _options);
        var zoom = Math.Clamp(initialZoom ?? _options.DefaultFrameZoom, _minZoom, _options.MaxZoom);
        Position = focusWorld;
        Zoom = new Vector2(zoom, zoom);
        SyncTargetZoom(zoom);
        ClampToBounds();
    }

    /// <summary>动态更新世界边界与自适应最小缩放，不重置当前视角位置与缩放比例。</summary>
    /// <param name="worldBounds">新世界边界。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Camera2D transform properties.")]
    public void UpdateWorldBounds(Rect2 worldBounds)
    {
        if (_worldBounds == worldBounds)
        {
            return;
        }

        _worldBounds = worldBounds;
        _minZoom = ComputeMinZoomForExtent(MathF.Max(worldBounds.Size.X, worldBounds.Size.Y), _options);
        if (Zoom.X < _minZoom)
        {
            Zoom = new Vector2(_minZoom, _minZoom);
        }

        if (_hasTargetZoom && _targetZoom < _minZoom)
        {
            _targetZoom = _minZoom;
        }

        ClampToBounds();
    }

    /// <summary>应用外部屏幕震动偏移量（仅更新 <see cref="Camera2D.Offset" />，不修改旋转角）。</summary>
    /// <param name="offset">像素偏移量。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Camera2D Offset.")]
    public void ApplyShakeOffset(Vector2 offset) => Offset = offset;

    /// <summary>应用外部屏幕震动像素偏移与可选旋转弧度（可直接消费 <c>CameraShakeSample</c>）。</summary>
    /// <param name="offset">像素偏移量。</param>
    /// <param name="rotationRadians">相机旋转震动弧度（开启 <see cref="Camera2D.IgnoreRotation" /> 为 <see langword="false" /> 时生效）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Camera2D Offset and Rotation.")]
    public void ApplyShake(Vector2 offset, float rotationRadians = 0f)
    {
        Offset = offset;
        if (float.IsFinite(rotationRadians))
        {
            Rotation = rotationRadians;
        }
    }

    /// <summary>将相机瞬间移动至目标世界坐标并夹取到边界内。</summary>
    /// <param name="worldPos">目标世界坐标。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Camera2D Position.")]
    public void CenterAtWorld(Vector2 worldPos) => CenterAtWorld(worldPos, edgePanCooldownSeconds: 0f);

    /// <summary>
    ///     将相机瞬间移动至目标世界坐标并夹取到边界内，同时可选触发一段跳转后边缘滚动冷却时间，
    ///     防止点击小地图或快捷键跳转时因指针停留在屏幕边缘而立即漂移。
    /// </summary>
    /// <param name="worldPos">目标世界坐标。</param>
    /// <param name="edgePanCooldownSeconds">跳转后抑制边缘滚动的冷却时长（秒；非正数不触发冷却）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Camera2D Position.")]
    public void CenterAtWorld(Vector2 worldPos, float edgePanCooldownSeconds)
    {
        CancelSmoothPan();
        Position = worldPos;
        ClampToBounds();
        TriggerEdgePanCooldown(edgePanCooldownSeconds);
    }

    /// <summary>手动触发一段边缘滚动抑制冷却并重置边缘坡道计时。</summary>
    /// <param name="cooldownSeconds">冷却秒数（非正数或非有限值忽略）。</param>
    public void TriggerEdgePanCooldown(float cooldownSeconds)
    {
        if (!float.IsFinite(cooldownSeconds) || cooldownSeconds <= 0f)
        {
            return;
        }

        _edgePanCooldownRemaining = MathF.Max(_edgePanCooldownRemaining, cooldownSeconds);
        _edgePanHoldTime = 0f;
    }

    /// <summary>平滑缓动平移至目标世界坐标（玩家手动平移或拖拽会自动中止）。</summary>
    /// <param name="worldPos">目标世界坐标。</param>
    /// <param name="durationSeconds">过渡时长（秒，默认 <c>0.42f</c>）。</param>
    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Tween APIs.")]
    public void SmoothPanToWorld(Vector2 worldPos, float durationSeconds = 0.42f)
    {
        CancelSmoothPan();
        var clamped = ClampPosition(worldPos, _worldBounds, _options.BoundsPaddingPx);
        if (!IsInsideTree() || durationSeconds <= 0.02f)
        {
            Position = clamped;
            return;
        }

        var tween = CreateTween();
        _panTween = tween;
        tween.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(this, CachedPaths.Position, clamped, durationSeconds);
        tween.Finished += () => OnSmoothPanTweenFinished(tween);
    }

    /// <summary>立即设置相机世界坐标与缩放倍率。</summary>
    /// <param name="worldPos">目标世界坐标。</param>
    /// <param name="zoom">目标缩放倍率。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Camera2D Position and Zoom.")]
    public void SetCameraImmediate(Vector2 worldPos, float zoom)
    {
        CancelSmoothPan();
        var clampedZoom = Math.Clamp(zoom, _minZoom, _options.MaxZoom);
        Zoom = new Vector2(clampedZoom, clampedZoom);
        SyncTargetZoom(clampedZoom);
        Position = worldPos;
        ClampToBounds();
    }

    /// <summary>平滑同步平移并缩放至目标世界坐标与缩放倍率。</summary>
    /// <param name="worldPos">目标世界坐标。</param>
    /// <param name="targetZoom">目标缩放倍率。</param>
    /// <param name="durationSeconds">过渡时长（秒）。</param>
    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Tween APIs.")]
    public void SmoothMoveAndZoom(Vector2 worldPos, float targetZoom, float durationSeconds)
    {
        CancelSmoothPan();
        var clampedPos = ClampPosition(worldPos, _worldBounds, _options.BoundsPaddingPx);
        var clampedZoom = Math.Clamp(targetZoom, _minZoom, _options.MaxZoom);
        SyncTargetZoom(clampedZoom);
        var zoomVec = new Vector2(clampedZoom, clampedZoom);
        if (!IsInsideTree() || durationSeconds <= 0.02f)
        {
            Zoom = zoomVec;
            Position = clampedPos;
            return;
        }

        var tween = CreateTween();
        _panTween = tween;
        tween.SetParallel(parallel: true);
        tween.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(this, CachedPaths.Position, clampedPos, durationSeconds);
        tween.TweenProperty(this, CachedPaths.Zoom, zoomVec, durationSeconds);
        tween.Finished += () => OnSmoothPanTweenFinished(tween);
    }

    /// <summary>获取当前相机在世界坐标系中的可见矩形。</summary>
    /// <returns>世界坐标系可见矩形。</returns>
    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Viewport and Camera2D state.")]
    public Rect2 GetVisibleWorldRect()
    {
        var vpSize = GetEffectiveViewportSize();
        var safeZoomX = MathF.Max(_options.AbsoluteMinZoom, Zoom.X);
        var safeZoomY = MathF.Max(_options.AbsoluteMinZoom, Zoom.Y);
        var worldSize = new Vector2(vpSize.X / safeZoomX, vpSize.Y / safeZoomY);
        return new Rect2(Position - (worldSize * 0.5f), worldSize);
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot InputEvent stream.")]
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey keyEvent)
        {
            TrackKeyboardPanActionOrigin(keyEvent);
        }
        else if (@event is InputEventMouseMotion mm)
        {
            _hasMouseMovedInViewport = true;
            // 已开始的拖拽移动在 _Input 阶段持续跟手，防止指针滑过阻断型 HUD 控件时被 GUI 吞掉移动事件导致卡顿；
            // 拖拽发起（MouseButton Pressed）仍严格留在 _UnhandledInput 中，避免在 HUD 上起手误拖地图。
            if (ShouldHandleActiveDragMotionInInput(
                    _inputBlocked,
                    IsExternallySuppressed(),
                    _middleDragging,
                    _rightPending,
                    _rightDragging))
            {
                HandleMouseMotion(mm);
            }
        }
        else if (@event is InputEventMouseButton mb)
        {
            if (mb.Pressed && mb.ButtonIndex == MouseButton.Right)
            {
                _consumedRightDragReleaseEvent = null;
                return;
            }

            if (mb.Pressed)
            {
                return;
            }

            // 在 _Input 中统一接收鼠标抬起事件，防止拖拽过程中指针移到 HUD 控件上方松开时导致拖拽状态卡死。
            if (mb.ButtonIndex == MouseButton.Middle)
            {
                if (_middleDragging)
                {
                    TriggerEdgePanCooldown(PostDragEdgePanCooldownSeconds);
                }

                _middleDragging = false;
            }
            else if (mb.ButtonIndex == MouseButton.Right)
            {
                var wasRightDragging = _rightDragging;
                _rightPending = false;
                _rightDragging = false;
                if (wasRightDragging)
                {
                    _consumedRightDragReleaseEvent = mb;
                    TriggerEdgePanCooldown(PostDragEdgePanCooldownSeconds);
                    GetViewport()?.SetInputAsHandled();
                }
            }
        }
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree frame loop.")]
    public override void _Process(double delta)
    {
        _consumedRightDragReleaseEvent = null;
        var dt = ClampDeltaSeconds(delta, _options.MaxDeltaSeconds);
        if (_edgePanCooldownRemaining > 0f)
        {
            _edgePanCooldownRemaining = ComputePostJumpCooldownRemaining(_edgePanCooldownRemaining, dt);
        }

        ReconcileStickyDragState();

        var externalSuppressed = IsExternallySuppressed();
        if (ShouldSuppressSmoothZoom(_inputBlocked, externalSuppressed))
        {
            ClearDragState();
            if (!HasSmoothPanTween)
            {
                SyncTargetZoom(Zoom.X);
            }

            return;
        }

        UpdateSmoothZoom(dt, externalSuppressed);

        var isTextInputFocused = GetViewport()?.GuiGetFocusOwner() is LineEdit or TextEdit or CodeEdit;
        var activeModifiers = ReadCurrentKeyboardModifiers();
        var keyboardModifierSuppressed = IsModifierSuppressed(
            activeModifiers,
            _options.SuppressInputModifiers,
            _options.SuppressKeyboardPanModifiers);
        if (!keyboardModifierSuppressed &&
            !ShouldSuppressKeyboardPan(
                _inputBlocked,
                isTextInputFocused,
                _options.SuppressPanWhenTextInputFocused,
                externalSuppressed))
        {
            var arrowDir = ReadArrowPanDirection();
            if (arrowDir != Vector2.Zero)
            {
                CancelSmoothPan();
                HandleManualPanFollowCancellation();
                _edgePanHoldTime = 0f;
                Position += arrowDir.Normalized() * (_options.KeyboardPanSpeed * _panSpeedScale / MathF.Max(_minZoom, Zoom.X)) * dt;
                ClampToBounds();
                return;
            }
        }

        var pannedByEdge = UpdateEdgePan(dt, externalSuppressed);
        if (!pannedByEdge)
        {
            UpdateTargetFollow(dt);
        }
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot InputEvent stream.")]
    public override void _UnhandledInput(InputEvent @event)
    {
        if (_inputBlocked || IsExternallySuppressed())
        {
            return;
        }

        if (@event is InputEventMouseButton mb)
        {
            HandleMouseButton(mb);
        }
    }

    /// <summary>
    ///     判断当前处于激活或待触发状态的鼠标拖拽移动是否应在 <see cref="_Input" /> 阶段直接消费（纯托管可测试辅助）。
    ///     拖拽发起仍严格位于 <see cref="_UnhandledInput" />，仅已发起拖拽的持续移动经过 <see cref="_Input" /> 以避免跨 HUD 卡顿。
    /// </summary>
    /// <param name="isInputBlocked">相机输入是否已被显式阻塞。</param>
    /// <param name="externalSuppressed">外部抑制谓词（如模态面板打开）是否处于激活状态。</param>
    /// <param name="middleDragging">中键拖拽是否正在进行。</param>
    /// <param name="rightPending">右键拖拽是否已按下等待越过阈值。</param>
    /// <param name="rightDragging">右键拖拽是否已越过阈值正在进行。</param>
    /// <returns>应当在 <see cref="_Input" /> 中推进拖拽移动时返回 <see langword="true" />。</returns>
    internal static bool ShouldHandleActiveDragMotionInInput(
        bool isInputBlocked,
        bool externalSuppressed,
        bool middleDragging,
        bool rightPending,
        bool rightDragging) =>
        !isInputBlocked && !externalSuppressed && (middleDragging || rightPending || rightDragging);

    /// <summary>
    ///     推进单帧鼠标拖拽移动状态并计算屏幕位移增量（纯托管可测试辅助）：
    ///     右键越过 <paramref name="rightDragThresholdPx" /> 阈值进入拖拽的当帧保留相对于上次鼠标位置的完整位移，
    ///     避免提前覆盖上次坐标而吞掉跨阈值首帧位移造成拖曳卡滞。
    /// </summary>
    /// <param name="middleDragging">中键是否正在拖拽。</param>
    /// <param name="rightPending">右键是否已按下。</param>
    /// <param name="rightDragging">右键是否已进入拖拽态。</param>
    /// <param name="rightDownScreen">右键按下时的屏幕坐标。</param>
    /// <param name="lastMouseScreen">上一帧记录的屏幕坐标。</param>
    /// <param name="currentMouseScreen">当前帧鼠标屏幕坐标。</param>
    /// <param name="rightDragThresholdPx">右键判定为拖拽的最小像素距离阈值。</param>
    /// <returns>更新后的右键拖拽标志、屏幕位移增量、下一帧参考坐标以及本帧是否发生了平移。</returns>
    internal static (bool RightDragging, Vector2 ScreenDelta, Vector2 NextLastMouseScreen, bool DidPan) ResolveDragMotionStep(
        bool middleDragging,
        bool rightPending,
        bool rightDragging,
        Vector2 rightDownScreen,
        Vector2 lastMouseScreen,
        Vector2 currentMouseScreen,
        float rightDragThresholdPx) =>
        ResolveDragMotionStep(
            middleDragging,
            rightPending,
            rightDragging,
            rightDownScreen,
            lastMouseScreen,
            currentMouseScreen,
            rightDragThresholdPx,
            isModifierSuppressed: false);

    /// <summary>
    ///     推进单帧鼠标拖拽移动状态并支持修饰键抑制（纯托管可测试辅助）：
    ///     当拖拽期间按下配置的抑制修饰键时暂停平移并持续更新 <c>NextLastMouseScreen</c> 基线，
    ///     确保松开修饰键后相机不会因累积位移而瞬间跳变。
    /// </summary>
    /// <param name="middleDragging">中键是否正在拖拽。</param>
    /// <param name="rightPending">右键是否已按下。</param>
    /// <param name="rightDragging">右键是否已进入拖拽态。</param>
    /// <param name="rightDownScreen">右键按下时的屏幕坐标。</param>
    /// <param name="lastMouseScreen">上一帧记录的屏幕坐标。</param>
    /// <param name="currentMouseScreen">当前帧鼠标屏幕坐标。</param>
    /// <param name="rightDragThresholdPx">右键判定为拖拽的最小像素距离阈值。</param>
    /// <param name="isModifierSuppressed">当前是否按下了抑制拖拽平移的键盘修饰键。</param>
    /// <returns>更新后的右键拖拽标志、屏幕位移增量、下一帧参考坐标以及本帧是否发生了平移。</returns>
    internal static (bool RightDragging, Vector2 ScreenDelta, Vector2 NextLastMouseScreen, bool DidPan) ResolveDragMotionStep(
        bool middleDragging,
        bool rightPending,
        bool rightDragging,
        Vector2 rightDownScreen,
        Vector2 lastMouseScreen,
        Vector2 currentMouseScreen,
        float rightDragThresholdPx,
        bool isModifierSuppressed)
    {
        if (isModifierSuppressed)
        {
            return (rightDragging, Vector2.Zero, currentMouseScreen, DidPan: false);
        }

        var nextRightDragging = rightDragging;
        if (rightPending && !rightDragging)
        {
            var safeThreshold = float.IsFinite(rightDragThresholdPx) ? MathF.Max(0f, rightDragThresholdPx) : 0f;
            if (currentMouseScreen.DistanceTo(rightDownScreen) > safeThreshold)
            {
                nextRightDragging = true;
            }
        }

        if (middleDragging || nextRightDragging)
        {
            return (nextRightDragging, currentMouseScreen - lastMouseScreen, currentMouseScreen, DidPan: true);
        }

        return (nextRightDragging, Vector2.Zero, lastMouseScreen, DidPan: false);
    }

    private void OnWindowMouseEntered() => _mouseInWindow = true;

    private void OnWindowMouseExited()
    {
        _mouseInWindow = false;
        _edgePanHoldTime = 0f;
    }

    private void OnWindowFocusExited()
    {
        ClearDragState();
        ReleaseStalePanActions(forceReleaseWhenUnfocused: true);
    }

    /// <summary>
    ///     判定当前键盘平移动作是否真实处于按住状态（纯托管可测试辅助）：
    ///     窗口失焦时返回 <see langword="false" />；对于已确认由键盘触发且仅包含可核对键盘绑定的动作，
    ///     若物理键、逻辑键与键帽标签均已抬起（如输入法切换或长卡顿丢弃抬起事件导致动作锁死）则返回 <see langword="false" />，
    ///     同时完整保留虚拟按钮或脚本通过 <c>Input.ActionPress</c> 触发的合成动作。
    /// </summary>
    /// <param name="actionPressed"><c>Input.IsActionPressed</c> 返回的当前缓存状态。</param>
    /// <param name="hasWindowFocus">宿主窗口当前是否拥有输入焦点。</param>
    /// <param name="wasTriggeredByKeyboard">该平移动作是否由真实键盘按下事件触发。</param>
    /// <param name="hasKeyBindingsOnly">该输入动作是否仅包含可核对的键盘按键绑定（不含手柄、鼠标或无法核对的绑定）。</param>
    /// <param name="hasHeldBoundKey">在仅键盘绑定时，是否至少存在一个对应物理键、逻辑键或键帽标签当前仍处于按下状态。</param>
    /// <returns>平移动作应继续生效返回 <see langword="true" />；已失步需自愈释放返回 <see langword="false" />。</returns>
    internal static bool ResolvePanActionPressed(
        bool actionPressed,
        bool hasWindowFocus,
        bool wasTriggeredByKeyboard,
        bool hasKeyBindingsOnly,
        bool hasHeldBoundKey) =>
        actionPressed && hasWindowFocus && (!wasTriggeredByKeyboard || !hasKeyBindingsOnly || hasHeldBoundKey);

    /// <summary>
    ///     判定右键抬起事件是否属于刚刚结束的右键拖拽并应被消费（纯托管可测试辅助），
    ///     通过事件身份而非整帧号匹配避免同帧后续普通右键短按被误消费。
    /// </summary>
    /// <param name="wasRightDragging">当前方法读取到的拖拽标志。</param>
    /// <param name="matchesConsumedReleaseEvent">当前事件实例是否与 <c>_Input</c> 阶段已记录的拖拽抬起事件为同一对象。</param>
    /// <returns>应将本次右键抬起标记为已消费返回 <see langword="true" />。</returns>
    internal static bool ShouldConsumeRightDragRelease(
        bool wasRightDragging,
        bool matchesConsumedReleaseEvent) =>
        wasRightDragging || matchesConsumedReleaseEvent;

    /// <summary>判定当前鼠标拖拽或右键待触发拖拽状态是否应抑制屏幕边缘滚动（纯托管可测试辅助）。</summary>
    /// <param name="middleDragging">中键拖拽是否正在进行。</param>
    /// <param name="rightPending">右键是否已按下等待判定拖拽阈值。</param>
    /// <param name="rightDragging">右键拖拽是否正在进行。</param>
    /// <returns>存在任一进行中或待判定的鼠标拖拽状态返回 <see langword="true" />。</returns>
    internal static bool IsActiveDragSuppressingEdgePan(
        bool middleDragging,
        bool rightPending,
        bool rightDragging) =>
        middleDragging || rightPending || rightDragging;

    /// <summary>
    ///     判定操作系统屏幕坐标下的指针是否仍位于目标原生窗口矩形内（纯托管可测试辅助），
    ///     用于在非限窗模式下防止漏收 <c>MouseExited</c> 事件导致边缘滚动持续漂移。
    /// </summary>
    /// <param name="mouseScreenPos">操作系统全局屏幕指针坐标。</param>
    /// <param name="windowPos">原生窗口左上角屏幕坐标。</param>
    /// <param name="windowSize">原生窗口像素尺寸。</param>
    /// <returns>指针位于有效窗口矩形内返回 <see langword="true" />。</returns>
    internal static bool IsScreenPointInsideWindowRect(
        Vector2I mouseScreenPos,
        Vector2I windowPos,
        Vector2I windowSize) =>
        windowSize.X > 0 &&
        windowSize.Y > 0 &&
        mouseScreenPos.X >= windowPos.X &&
        mouseScreenPos.X < windowPos.X + windowSize.X &&
        mouseScreenPos.Y >= windowPos.Y &&
        mouseScreenPos.Y < windowPos.Y + windowSize.Y;

    /// <summary>
    ///     沿悬停控件到根控件的父级链判定是否应阻断相机滚轮缩放（纯托管可测试辅助）：
    ///     只要链上存在任一 <see cref="Control.MouseFilterEnum.Stop" /> 控件即阻断，纯 <see cref="Control.MouseFilterEnum.Pass" /> /
    ///     <see cref="Control.MouseFilterEnum.Ignore" /> 透明容器链则放行。
    /// </summary>
    /// <param name="filtersFromHoveredToRoot">从当前悬停控件起沿父级向上的 <c>MouseFilter</c> 序列。</param>
    /// <returns>链上存在 <see cref="Control.MouseFilterEnum.Stop" /> 控件返回 <see langword="true" />。</returns>
    internal static bool ShouldBlockWheelForHoveredGuiChain(ReadOnlySpan<Control.MouseFilterEnum> filtersFromHoveredToRoot)
    {
        for (var i = 0; i < filtersFromHoveredToRoot.Length; i++)
        {
            if (filtersFromHoveredToRoot[i] == Control.MouseFilterEnum.Stop)
            {
                return true;
            }
        }

        return false;
    }

    private void ClearDragState()
    {
        _middleDragging = false;
        _rightPending = false;
        _rightDragging = false;
        _edgePanHoldTime = 0f;
    }

    [ExcludeFromCodeCoverage(Justification = "Calls live Godot InputMap and Input.ActionRelease APIs.")]
    private void ReleaseStalePanActions(bool forceReleaseWhenUnfocused)
    {
        if (!GodotObject.IsInstanceValid(this) || !IsInsideTree())
        {
            return;
        }

        ReleaseStalePanActionIfNeeded(_options.PanUpAction, PanUpKeyboardBit, forceReleaseWhenUnfocused);
        ReleaseStalePanActionIfNeeded(_options.PanDownAction, PanDownKeyboardBit, forceReleaseWhenUnfocused);
        ReleaseStalePanActionIfNeeded(_options.PanLeftAction, PanLeftKeyboardBit, forceReleaseWhenUnfocused);
        ReleaseStalePanActionIfNeeded(_options.PanRightAction, PanRightKeyboardBit, forceReleaseWhenUnfocused);
    }

    [ExcludeFromCodeCoverage(Justification = "Calls live Godot InputMap and Input.ActionRelease APIs.")]
    private void ReleaseStalePanActionIfNeeded(string? actionName, byte keyboardBit, bool forceReleaseWhenUnfocused)
    {
        if (string.IsNullOrWhiteSpace(actionName))
        {
            return;
        }

        var cachedAction = GetCachedActionName(actionName);
        if (!InputMap.HasAction(cachedAction) || !global::Godot.Input.IsActionPressed(cachedAction))
        {
            _keyboardTriggeredPanMask &= (byte)~keyboardBit;
            return;
        }

        var wasTriggeredByKeyboard = (_keyboardTriggeredPanMask & keyboardBit) != 0;
        var window = GetWindow();
        var hasWindowFocus = !forceReleaseWhenUnfocused && (window is null || !GodotObject.IsInstanceValid(window) || window.HasFocus());
        var (hasKeyBindingsOnly, hasHeldBoundKey) = InspectBoundKeyState(cachedAction);
        if (!ResolvePanActionPressed(actionPressed: true, hasWindowFocus, wasTriggeredByKeyboard, hasKeyBindingsOnly, hasHeldBoundKey))
        {
            global::Godot.Input.ActionRelease(cachedAction);
            _keyboardTriggeredPanMask &= (byte)~keyboardBit;
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot InputEventKey action matches.")]
    private void TrackKeyboardPanActionOrigin(InputEventKey keyEvent)
    {
        TrackKeyboardPanActionOriginFor(_options.PanUpAction, PanUpKeyboardBit, keyEvent);
        TrackKeyboardPanActionOriginFor(_options.PanDownAction, PanDownKeyboardBit, keyEvent);
        TrackKeyboardPanActionOriginFor(_options.PanLeftAction, PanLeftKeyboardBit, keyEvent);
        TrackKeyboardPanActionOriginFor(_options.PanRightAction, PanRightKeyboardBit, keyEvent);
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot InputEventKey action matches.")]
    private void TrackKeyboardPanActionOriginFor(string? actionName, byte keyboardBit, InputEventKey keyEvent)
    {
        if (string.IsNullOrWhiteSpace(actionName))
        {
            return;
        }

        var cachedAction = GetCachedActionName(actionName);
        if (!InputMap.HasAction(cachedAction) || !keyEvent.IsAction(cachedAction))
        {
            return;
        }

        if (keyEvent.Pressed)
        {
            _keyboardTriggeredPanMask |= keyboardBit;
        }
        else
        {
            _keyboardTriggeredPanMask &= (byte)~keyboardBit;
        }
    }

    private void SyncTargetZoom(float zoom)
    {
        _targetZoom = zoom;
        _hasTargetZoom = true;
        _useCursorAnchorForSmoothZoom = false;
    }

    private bool IsExternallySuppressed()
    {
        return _options.PanSuppressPredicate?.Invoke() ?? false;
    }

    [ExcludeFromCodeCoverage(Justification = "Queries live Godot Input and Window focus state.")]
    private void ReconcileStickyDragState()
    {
        if (!_middleDragging && !_rightPending && !_rightDragging)
        {
            return;
        }

        var window = GetWindow();
        var hasFocus = window is null || !GodotObject.IsInstanceValid(window) || window.HasFocus();
        var (middle, rightPending, rightDragging) = ResolveStickyDragState(
            _middleDragging,
            _rightPending,
            _rightDragging,
            global::Godot.Input.IsMouseButtonPressed(MouseButton.Middle),
            global::Godot.Input.IsMouseButtonPressed(MouseButton.Right),
            hasFocus);
        _middleDragging = middle;
        _rightPending = rightPending;
        _rightDragging = rightDragging;
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Camera2D Zoom and Position.")]
    private void UpdateSmoothZoom(float dt, bool externalSuppressed)
    {
        if (!_options.SmoothZoomEnabled || !_hasTargetZoom || HasSmoothPanTween)
        {
            return;
        }

        var currentZoom = Zoom.X;
        var (nextZoom, nextTargetZoom, keepCursorAnchor) = ResolveSmoothZoomFrame(
            currentZoom,
            _targetZoom,
            _useCursorAnchorForSmoothZoom,
            _inputBlocked,
            externalSuppressed,
            _minZoom,
            _options.MaxZoom,
            _options.SmoothZoomSpeed,
            dt,
            HasSmoothPanTween);
        _targetZoom = nextTargetZoom;
        if (MathF.Abs(nextZoom - currentZoom) <= 0.00001f)
        {
            _useCursorAnchorForSmoothZoom = keepCursorAnchor;
            return;
        }

        if (_useCursorAnchorForSmoothZoom && _options.ZoomTowardCursor)
        {
            Position = ComputeCursorAnchoredZoomPosition(
                Position,
                GetEffectiveViewportSize(),
                _zoomAnchorScreenPosition,
                currentZoom,
                nextZoom);
        }

        Zoom = new Vector2(nextZoom, nextZoom);
        ClampToBounds();
        _useCursorAnchorForSmoothZoom = keepCursorAnchor;
    }

    /// <summary>立即取消正在进行的平滑运镜或缩放补间，并将目标缩放同步至当前缩放以避免回弹。</summary>
    public void CancelSmoothPan()
    {
        var hadActiveTween = _panTween is not null && GodotObject.IsInstanceValid(_panTween);
        if (hadActiveTween)
        {
            _panTween!.Kill();
        }

        _panTween = null;
        if (hadActiveTween && GodotObject.IsInstanceValid(this) && IsInsideTree())
        {
            SyncTargetZoom(Zoom.X);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Invoked by live Godot Tween.Finished signal.")]
    private void OnSmoothPanTweenFinished(Tween finishedTween)
    {
        if (!ReferenceEquals(_panTween, finishedTween))
        {
            return;
        }

        _panTween = null;
        if (GodotObject.IsInstanceValid(this) && IsInsideTree())
        {
            SyncTargetZoom(Zoom.X);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Input state.")]
    private Vector2 ReadArrowPanDirection()
    {
        var dir = Vector2.Zero;
        if (IsPanInputPressed(_options.PanUpAction, PanUpKeyboardBit, Key.Up))
        {
            dir.Y -= 1f;
        }

        if (IsPanInputPressed(_options.PanDownAction, PanDownKeyboardBit, Key.Down))
        {
            dir.Y += 1f;
        }

        if (IsPanInputPressed(_options.PanLeftAction, PanLeftKeyboardBit, Key.Left))
        {
            dir.X -= 1f;
        }

        if (IsPanInputPressed(_options.PanRightAction, PanRightKeyboardBit, Key.Right))
        {
            dir.X += 1f;
        }

        return dir;
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Input state.")]
    private bool IsPanInputPressed(string? actionName, byte keyboardBit, Key fallbackKey)
    {
        if (!string.IsNullOrWhiteSpace(actionName))
        {
            var cachedAction = GetCachedActionName(actionName);
            if (InputMap.HasAction(cachedAction))
            {
                if (!global::Godot.Input.IsActionPressed(cachedAction))
                {
                    _keyboardTriggeredPanMask &= (byte)~keyboardBit;
                    return false;
                }

                var wasTriggeredByKeyboard = (_keyboardTriggeredPanMask & keyboardBit) != 0;
                var window = GetWindow();
                var hasWindowFocus = window is null || !GodotObject.IsInstanceValid(window) || window.HasFocus();
                var (hasKeyBindingsOnly, hasHeldBoundKey) = InspectBoundKeyState(cachedAction);
                if (!ResolvePanActionPressed(actionPressed: true, hasWindowFocus, wasTriggeredByKeyboard, hasKeyBindingsOnly, hasHeldBoundKey))
                {
                    global::Godot.Input.ActionRelease(cachedAction);
                    _keyboardTriggeredPanMask &= (byte)~keyboardBit;
                    return false;
                }

                return true;
            }
        }

        return global::Godot.Input.IsKeyPressed(fallbackKey);
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot InputMap and physical/logical/label key state.")]
    private static (bool HasKeyBindingsOnly, bool HasHeldBoundKey) InspectBoundKeyState(StringName actionName)
    {
        var events = InputMap.ActionGetEvents(actionName);
        if (events.Count == 0)
        {
            return (HasKeyBindingsOnly: false, HasHeldBoundKey: false);
        }

        var hasHeldKey = false;
        for (var i = 0; i < events.Count; i++)
        {
            if (events[i] is not InputEventKey keyEv)
            {
                return (HasKeyBindingsOnly: false, HasHeldBoundKey: false);
            }

            var hasPhysical = keyEv.PhysicalKeycode is not (Key.None or Key.Unknown);
            var hasLogical = keyEv.Keycode is not (Key.None or Key.Unknown);
            var hasLabel = keyEv.KeyLabel is not (Key.None or Key.Unknown);
            if (!hasPhysical && !hasLogical && !hasLabel)
            {
                return (HasKeyBindingsOnly: false, HasHeldBoundKey: false);
            }

            if ((hasPhysical && global::Godot.Input.IsPhysicalKeyPressed(keyEv.PhysicalKeycode)) ||
                (hasLogical && global::Godot.Input.IsKeyPressed(keyEv.Keycode)) ||
                (hasLabel && global::Godot.Input.IsKeyLabelPressed(keyEv.KeyLabel)))
            {
                hasHeldKey = true;
            }
        }

        return (HasKeyBindingsOnly: true, HasHeldBoundKey: hasHeldKey);
    }

    [ExcludeFromCodeCoverage(Justification = "Allocates Godot StringName in live Godot runtime.")]
    private StringName GetCachedActionName(string actionName)
    {
        if (_actionNameCache.TryGetValue(actionName, out var cached))
        {
            return cached;
        }

        var created = new StringName(actionName);
        if (_actionNameCache.Count < MaxCachedActionNames)
        {
            _actionNameCache[actionName] = created;
        }

        return created;
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Window and Viewport state.")]
    private bool UpdateEdgePan(float dt, bool externalSuppressed)
    {
        if (_edgePanCooldownRemaining > 0f)
        {
            _edgePanHoldTime = 0f;
            return false;
        }

        var hoveringGui = IsHoveringBlockingGui();
        if (ShouldSuppressEdgePan(
                _inputBlocked,
                _edgePanEnabled,
                _edgePanSuppressed,
                hoveringGui,
                _options.SuppressEdgePanOverGui,
                externalSuppressed) ||
            !_mouseInWindow ||
            !_hasMouseMovedInViewport ||
            IsActiveDragSuppressingEdgePan(_middleDragging, _rightPending, _rightDragging))
        {
            _edgePanHoldTime = 0f;
            return false;
        }

        if (!_injectedMousePosition.HasValue && !IsLiveWindowFocusedWithCursorInside())
        {
            _edgePanHoldTime = 0f;
            return false;
        }

        if (!TryGetEffectiveMousePosition(out var mousePosition))
        {
            _edgePanHoldTime = 0f;
            return false;
        }

        var edgeVec = ComputeEdgePanVector(mousePosition, GetEffectiveViewportSize(), _options.EdgePanMarginPx);
        if (edgeVec == Vector2.Zero)
        {
            _edgePanHoldTime = 0f;
            return false;
        }

        var rampDuration = MathF.Max(0.01f, _options.EdgePanRampSeconds);
        _edgePanHoldTime = MathF.Min(rampDuration, _edgePanHoldTime + dt);
        var ramp = Math.Clamp(_edgePanHoldTime / rampDuration, 0.25f, 1f);
        var len = edgeVec.Length();
        var scaled = len > 1f ? edgeVec / len : edgeVec;
        HandleManualPanFollowCancellation();
        Position += scaled * (_options.EdgePanSpeed * _panSpeedScale * ramp / MathF.Max(_minZoom, Zoom.X)) * dt;
        ClampToBounds();
        return true;
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Window focus and DisplayServer pointer bounds.")]
    private bool IsLiveWindowFocusedWithCursorInside()
    {
        var window = GetWindow();
        if (window is null || !GodotObject.IsInstanceValid(window) || !window.HasFocus())
        {
            return false;
        }

        if (!window.IsEmbedded() &&
            GodotImeKeyHelper.ShouldDeactivateWindowIme(DisplayServer.GetName()) &&
            global::Godot.Input.MouseMode is not (global::Godot.Input.MouseModeEnum.Confined or global::Godot.Input.MouseModeEnum.ConfinedHidden) &&
            !IsScreenPointInsideWindowRect(DisplayServer.MouseGetPosition(), window.Position, window.Size))
        {
            _mouseInWindow = false;
            return false;
        }

        return true;
    }

    [ExcludeFromCodeCoverage(Justification = "Handles live Godot mouse button events.")]
    private void HandleMouseButton(InputEventMouseButton mb)
    {
        var eventModifiers = ReadEventModifiers(mb);
        if (mb.ButtonIndex == MouseButton.Middle)
        {
            if (mb.Pressed && IsModifierSuppressed(eventModifiers, _options.SuppressInputModifiers, _options.SuppressDragModifiers))
            {
                return;
            }

            _middleDragging = mb.Pressed;
            _lastMouseScreen = mb.Position;
            if (mb.Pressed)
            {
                GetViewport()?.SetInputAsHandled();
            }
        }
        else if (mb.ButtonIndex == MouseButton.Right)
        {
            if (mb.Pressed && IsModifierSuppressed(eventModifiers, _options.SuppressInputModifiers, _options.SuppressDragModifiers))
            {
                return;
            }

            var wasRightDragging = _rightDragging;
            var matchesConsumedRelease = !mb.Pressed && ReferenceEquals(mb, _consumedRightDragReleaseEvent);
            if (mb.Pressed || matchesConsumedRelease)
            {
                _consumedRightDragReleaseEvent = null;
            }

            _rightPending = mb.Pressed;
            _rightDragging = false;
            _rightDownScreen = mb.Position;
            _lastMouseScreen = mb.Position;
            if (!mb.Pressed && ShouldConsumeRightDragRelease(wasRightDragging, matchesConsumedRelease))
            {
                GetViewport()?.SetInputAsHandled();
            }
        }
        else if (mb.Pressed && mb.ButtonIndex == MouseButton.WheelUp)
        {
            if (!IsModifierSuppressed(eventModifiers, _options.SuppressInputModifiers, _options.SuppressZoomModifiers) &&
                !ShouldIgnoreWheelInput())
            {
                AdjustZoom(_options.ZoomStep * _zoomSpeedScale, mb.Position);
                GetViewport()?.SetInputAsHandled();
            }
        }
        else if (mb.Pressed && mb.ButtonIndex == MouseButton.WheelDown)
        {
            if (!IsModifierSuppressed(eventModifiers, _options.SuppressInputModifiers, _options.SuppressZoomModifiers) &&
                !ShouldIgnoreWheelInput())
            {
                AdjustZoom(-_options.ZoomStep * _zoomSpeedScale, mb.Position);
                GetViewport()?.SetInputAsHandled();
            }
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Queries live Godot Input modifier key state.")]
    private static CameraInputModifiers ReadCurrentKeyboardModifiers()
    {
        return CombineModifiers(
            global::Godot.Input.IsKeyPressed(Key.Ctrl),
            global::Godot.Input.IsKeyPressed(Key.Alt),
            global::Godot.Input.IsKeyPressed(Key.Shift),
            global::Godot.Input.IsKeyPressed(Key.Meta));
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot InputEventWithModifiers flags.")]
    private static CameraInputModifiers ReadEventModifiers(InputEventWithModifiers ev)
    {
        return CombineModifiers(ev.CtrlPressed, ev.AltPressed, ev.ShiftPressed, ev.MetaPressed);
    }

    [ExcludeFromCodeCoverage(Justification = "Queries live Godot Viewport GUI hover state.")]
    private bool ShouldIgnoreWheelInput()
    {
        if (!_options.IgnoreWheelOverGui)
        {
            return false;
        }

        var hovered = GetViewport()?.GuiGetHoveredControl();
        if (hovered is null)
        {
            return false;
        }

        Span<Control.MouseFilterEnum> chain = stackalloc Control.MouseFilterEnum[32];
        var count = 0;
        for (var current = hovered; current is not null && count < chain.Length; current = current.GetParent() as Control)
        {
            chain[count++] = current.MouseFilter;
            if (current.MouseFilter == Control.MouseFilterEnum.Stop)
            {
                break;
            }
        }

        return ShouldBlockWheelForHoveredGuiChain(chain[..count]);
    }

    [ExcludeFromCodeCoverage(Justification = "Queries live Godot Viewport GUI hover state.")]
    private bool IsHoveringBlockingGui()
    {
        var hovered = GetViewport()?.GuiGetHoveredControl();
        return hovered is not null && hovered.MouseFilter != Control.MouseFilterEnum.Ignore;
    }

    [ExcludeFromCodeCoverage(Justification = "Handles live Godot mouse motion events.")]
    private void HandleMouseMotion(InputEventMouseMotion mm)
    {
        ReconcileStickyDragState();
        var dragModifierSuppressed = IsModifierSuppressed(
            ReadEventModifiers(mm),
            _options.SuppressInputModifiers,
            _options.SuppressDragModifiers);
        var (nextRightDragging, screenDelta, nextLastMouseScreen, didPan) = ResolveDragMotionStep(
            _middleDragging,
            _rightPending,
            _rightDragging,
            _rightDownScreen,
            _lastMouseScreen,
            mm.Position,
            _options.RightDragThresholdPx,
            dragModifierSuppressed);
        _rightDragging = nextRightDragging;
        _lastMouseScreen = nextLastMouseScreen;

        if (didPan)
        {
            CancelSmoothPan();
            HandleManualPanFollowCancellation();
            Position -= screenDelta / MathF.Max(_options.AbsoluteMinZoom, Zoom.X);
            ClampToBounds();
            GetViewport()?.SetInputAsHandled();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Camera2D Zoom.")]
    private void AdjustZoom(float delta, Vector2 cursorScreenPosition)
    {
        var baseZoom = _options.SmoothZoomEnabled && _hasTargetZoom ? _targetZoom : Zoom.X;
        var scaled = delta * Math.Clamp(baseZoom, 0.40f, 1.20f);
        var next = Math.Clamp(baseZoom + scaled, _minZoom, _options.MaxZoom);

        if (_options.SmoothZoomEnabled && _options.SmoothZoomSpeed > 0f)
        {
            CancelSmoothPan();
            _targetZoom = next;
            _hasTargetZoom = true;
            _zoomAnchorScreenPosition = cursorScreenPosition;
            _useCursorAnchorForSmoothZoom = _options.ZoomTowardCursor;
            return;
        }

        var oldZoom = Zoom.X;
        if (_options.ZoomTowardCursor && MathF.Abs(next - oldZoom) > 0.0001f)
        {
            CancelSmoothPan();
            Position = ComputeCursorAnchoredZoomPosition(Position, GetEffectiveViewportSize(), cursorScreenPosition, oldZoom, next);
        }

        Zoom = new Vector2(next, next);
        SyncTargetZoom(next);
        ClampToBounds();
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Camera2D Position.")]
    private void ClampToBounds() => Position = ClampPositionWithHudMargins(
        Position,
        _worldBounds,
        _options.BoundsPaddingPx,
        MathF.Max(_options.AbsoluteMinZoom, Zoom.X),
        _options.HudMarginLeftPx,
        _options.HudMarginTopPx,
        _options.HudMarginRightPx,
        _options.HudMarginBottomPx);

    [ExcludeFromCodeCoverage(Justification = "Allocates Godot NodePath in live Godot runtime.")]
    private static class CachedPaths
    {
        /// <summary>相机位置属性路径。</summary>
        public static readonly NodePath Position = new(Node2D.PropertyName.Position);

        /// <summary>相机缩放属性路径。</summary>
        public static readonly NodePath Zoom = new(Camera2D.PropertyName.Zoom);
    }
}
