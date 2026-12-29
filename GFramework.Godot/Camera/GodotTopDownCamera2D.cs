// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Camera;

/// <summary>
///     通用 2D 俯视策略相机控制器：支持滚轮缩放、中键/右键拖拽（区分短按与拖拽阈值）、方向键平移、
///     窗口焦点感知的边缘滚动、自适应世界边界夹取、屏幕震动偏移与电影式平滑运镜。
/// </summary>
public partial class GodotTopDownCamera2D : Camera2D
{
    private const int MaxCachedActionNames = 32;
    private readonly Dictionary<string, StringName> _actionNameCache = new(StringComparer.Ordinal);
    private GodotTopDownCameraOptions _options = new();
    private Rect2 _worldBounds = new(0f, 0f, 1600f, 1200f);
    private float _minZoom = 0.50f;
    private bool _middleDragging;
    private bool _rightPending;
    private bool _rightDragging;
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
        UnbindWindow();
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

    /// <summary>设置是否阻塞所有相机输入（阻塞时立即清除拖拽状态）。</summary>
    /// <param name="blocked">是否阻塞。</param>
    public void SetInputBlocked(bool blocked)
    {
        _inputBlocked = blocked;
        if (blocked)
        {
            _middleDragging = false;
            _rightPending = false;
            _rightDragging = false;
            _edgePanHoldTime = 0f;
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

        _panTween = CreateTween();
        _panTween.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _panTween.TweenProperty(this, CachedPaths.Position, clamped, durationSeconds);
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
        var zoomVec = new Vector2(clampedZoom, clampedZoom);
        if (!IsInsideTree() || durationSeconds <= 0.02f)
        {
            Zoom = zoomVec;
            Position = clampedPos;
            return;
        }

        _panTween = CreateTween();
        _panTween.SetParallel(parallel: true);
        _panTween.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        _panTween.TweenProperty(this, CachedPaths.Position, clampedPos, durationSeconds);
        _panTween.TweenProperty(this, CachedPaths.Zoom, zoomVec, durationSeconds);
    }

    /// <summary>获取当前相机在世界坐标系中的可见矩形。</summary>
    /// <returns>世界坐标系可见矩形。</returns>
    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Viewport and Camera2D state.")]
    public Rect2 GetVisibleWorldRect()
    {
        var vpSize = GetViewportRect().Size;
        var safeZoomX = MathF.Max(_options.AbsoluteMinZoom, Zoom.X);
        var safeZoomY = MathF.Max(_options.AbsoluteMinZoom, Zoom.Y);
        var worldSize = new Vector2(vpSize.X / safeZoomX, vpSize.Y / safeZoomY);
        return new Rect2(Position - (worldSize * 0.5f), worldSize);
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot InputEvent stream.")]
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouseMotion)
        {
            _hasMouseMovedInViewport = true;
        }
        else if (@event is InputEventMouseButton { Pressed: false } mb)
        {
            // 在 _Input 中统一接收鼠标抬起事件，防止拖拽过程中指针移到 HUD 控件上方松开时导致拖拽状态卡死。
            if (mb.ButtonIndex == MouseButton.Middle)
            {
                _middleDragging = false;
            }
            else if (mb.ButtonIndex == MouseButton.Right)
            {
                _rightPending = false;
                _rightDragging = false;
            }
        }
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree frame loop.")]
    public override void _Process(double delta)
    {
        var dt = (float)delta;
        if (_edgePanCooldownRemaining > 0f)
        {
            _edgePanCooldownRemaining = ComputePostJumpCooldownRemaining(_edgePanCooldownRemaining, dt);
        }

        if (_inputBlocked)
        {
            _edgePanHoldTime = 0f;
            return;
        }

        var arrowDir = ReadArrowPanDirection();
        if (arrowDir != Vector2.Zero)
        {
            CancelSmoothPan();
            _edgePanHoldTime = 0f;
            Position += arrowDir.Normalized() * (_options.KeyboardPanSpeed * _panSpeedScale / MathF.Max(_minZoom, Zoom.X)) * dt;
            ClampToBounds();
            return;
        }

        UpdateEdgePan(dt);
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot InputEvent stream.")]
    public override void _UnhandledInput(InputEvent @event)
    {
        if (_inputBlocked)
        {
            return;
        }

        if (@event is InputEventMouseButton mb)
        {
            HandleMouseButton(mb);
            return;
        }

        if (@event is InputEventMouseMotion mm)
        {
            HandleMouseMotion(mm);
        }
    }

    private void OnWindowMouseEntered() => _mouseInWindow = true;

    private void OnWindowMouseExited()
    {
        _mouseInWindow = false;
        _edgePanHoldTime = 0f;
    }

    /// <summary>立即取消正在进行的平滑运镜或缩放补间。</summary>
    public void CancelSmoothPan()
    {
        if (_panTween is not null && GodotObject.IsInstanceValid(_panTween))
        {
            _panTween.Kill();
        }

        _panTween = null;
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Input state.")]
    private Vector2 ReadArrowPanDirection()
    {
        var dir = Vector2.Zero;
        if (IsPanInputPressed(_options.PanUpAction, Key.Up))
        {
            dir.Y -= 1f;
        }

        if (IsPanInputPressed(_options.PanDownAction, Key.Down))
        {
            dir.Y += 1f;
        }

        if (IsPanInputPressed(_options.PanLeftAction, Key.Left))
        {
            dir.X -= 1f;
        }

        if (IsPanInputPressed(_options.PanRightAction, Key.Right))
        {
            dir.X += 1f;
        }

        return dir;
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Input state.")]
    private bool IsPanInputPressed(string? actionName, Key fallbackKey)
    {
        if (!string.IsNullOrWhiteSpace(actionName))
        {
            var cachedAction = GetCachedActionName(actionName);
            if (InputMap.HasAction(cachedAction))
            {
                return global::Godot.Input.IsActionPressed(cachedAction);
            }
        }

        return global::Godot.Input.IsKeyPressed(fallbackKey);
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
    private void UpdateEdgePan(float dt)
    {
        if (_edgePanCooldownRemaining > 0f)
        {
            _edgePanHoldTime = 0f;
            return;
        }

        if (!_edgePanEnabled || _edgePanSuppressed || !_mouseInWindow || !_hasMouseMovedInViewport || _middleDragging || _rightDragging)
        {
            _edgePanHoldTime = 0f;
            return;
        }

        var window = GetWindow();
        if (window is null || !GodotObject.IsInstanceValid(window) || !window.HasFocus())
        {
            _edgePanHoldTime = 0f;
            return;
        }

        var viewport = GetViewport();
        if (viewport is null || !GodotObject.IsInstanceValid(viewport))
        {
            _edgePanHoldTime = 0f;
            return;
        }

        var edgeVec = ComputeEdgePanVector(viewport.GetMousePosition(), GetViewportRect().Size, _options.EdgePanMarginPx);
        if (edgeVec == Vector2.Zero)
        {
            _edgePanHoldTime = 0f;
            return;
        }

        var rampDuration = MathF.Max(0.01f, _options.EdgePanRampSeconds);
        _edgePanHoldTime = MathF.Min(rampDuration, _edgePanHoldTime + dt);
        var ramp = Math.Clamp(_edgePanHoldTime / rampDuration, 0.25f, 1f);
        var len = edgeVec.Length();
        var scaled = len > 1f ? edgeVec / len : edgeVec;
        Position += scaled * (_options.EdgePanSpeed * _panSpeedScale * ramp / MathF.Max(_minZoom, Zoom.X)) * dt;
        ClampToBounds();
    }

    [ExcludeFromCodeCoverage(Justification = "Handles live Godot mouse button events.")]
    private void HandleMouseButton(InputEventMouseButton mb)
    {
        if (mb.ButtonIndex == MouseButton.Middle)
        {
            _middleDragging = mb.Pressed;
            _lastMouseScreen = mb.Position;
        }
        else if (mb.ButtonIndex == MouseButton.Right)
        {
            _rightPending = mb.Pressed;
            _rightDragging = false;
            _rightDownScreen = mb.Position;
            _lastMouseScreen = mb.Position;
        }
        else if (mb.Pressed && mb.ButtonIndex == MouseButton.WheelUp)
        {
            if (!ShouldIgnoreWheelInput())
            {
                AdjustZoom(_options.ZoomStep * _zoomSpeedScale, mb.Position);
            }
        }
        else if (mb.Pressed && mb.ButtonIndex == MouseButton.WheelDown)
        {
            if (!ShouldIgnoreWheelInput())
            {
                AdjustZoom(-_options.ZoomStep * _zoomSpeedScale, mb.Position);
            }
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Queries live Godot Viewport GUI hover state.")]
    private bool ShouldIgnoreWheelInput()
    {
        if (!_options.IgnoreWheelOverGui)
        {
            return false;
        }

        var hovered = GetViewport()?.GuiGetHoveredControl();
        return hovered is not null && hovered.MouseFilter != Control.MouseFilterEnum.Ignore;
    }

    [ExcludeFromCodeCoverage(Justification = "Handles live Godot mouse motion events.")]
    private void HandleMouseMotion(InputEventMouseMotion mm)
    {
        if (_rightPending && !_rightDragging && mm.Position.DistanceTo(_rightDownScreen) > _options.RightDragThresholdPx)
        {
            _rightDragging = true;
            _lastMouseScreen = mm.Position;
        }

        if (_middleDragging || _rightDragging)
        {
            CancelSmoothPan();
            var delta = mm.Position - _lastMouseScreen;
            _lastMouseScreen = mm.Position;
            Position -= delta / MathF.Max(_options.AbsoluteMinZoom, Zoom.X);
            ClampToBounds();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Camera2D Zoom.")]
    private void AdjustZoom(float delta, Vector2 cursorScreenPosition)
    {
        var oldZoom = Zoom.X;
        var scaled = delta * Math.Clamp(oldZoom, 0.40f, 1.20f);
        var next = Math.Clamp(oldZoom + scaled, _minZoom, _options.MaxZoom);
        if (_options.ZoomTowardCursor && MathF.Abs(next - oldZoom) > 0.0001f)
        {
            CancelSmoothPan();
            Position = ComputeCursorAnchoredZoomPosition(Position, GetViewportRect().Size, cursorScreenPosition, oldZoom, next);
        }

        Zoom = new Vector2(next, next);
        ClampToBounds();
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Camera2D Position.")]
    private void ClampToBounds() => Position = ClampPosition(Position, _worldBounds, _options.BoundsPaddingPx);

    [ExcludeFromCodeCoverage(Justification = "Allocates Godot NodePath in live Godot runtime.")]
    private static class CachedPaths
    {
        /// <summary>相机位置属性路径。</summary>
        public static readonly NodePath Position = new(Node2D.PropertyName.Position);

        /// <summary>相机缩放属性路径。</summary>
        public static readonly NodePath Zoom = new(Camera2D.PropertyName.Zoom);
    }
}
