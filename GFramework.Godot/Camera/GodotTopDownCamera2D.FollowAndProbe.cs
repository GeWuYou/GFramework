// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Camera;

/// <summary>
///     承载 <see cref="GodotTopDownCamera2D" /> 的显式拖拽取消、可选目标跟随、HUD 边距补偿与无头坐标注入能力。
/// </summary>
public partial class GodotTopDownCamera2D
{
    private Node2D? _followTargetNode;
    private Vector2? _followWorldPosition;
    private Vector2 _followOffset;
    private Vector2? _injectedViewportSize;
    private Vector2? _injectedMousePosition;

    /// <summary>获取一个值，指示相机当前是否处于有效目标跟随模式（节点跟随或世界坐标跟随）。</summary>
    public bool IsFollowingTarget =>
        _followWorldPosition.HasValue || (_followTargetNode is not null && GodotObject.IsInstanceValid(_followTargetNode));

    /// <summary>获取当前绑定的有效跟随节点；未绑定或节点已释放时为 <see langword="null" />。</summary>
    public Node2D? FollowTargetNode =>
        _followTargetNode is not null && GodotObject.IsInstanceValid(_followTargetNode)
            ? _followTargetNode
            : null;

    /// <summary>获取当前目标跟随期望的世界坐标（含偏移）；无有效跟随目标时为 <see langword="null" />。</summary>
    public Vector2? FollowTargetWorldPosition
    {
        get
        {
            if (_followTargetNode is not null && GodotObject.IsInstanceValid(_followTargetNode))
            {
                return _followTargetNode.GlobalPosition + _followOffset;
            }

            if (_followWorldPosition.HasValue)
            {
                return _followWorldPosition.Value + _followOffset;
            }

            return null;
        }
    }

    /// <summary>获取一个值，指示当前是否启用了无头视口或鼠标坐标覆盖注入。</summary>
    public bool HasHeadlessCoordinateOverride => _injectedViewportSize.HasValue || _injectedMousePosition.HasValue;

    /// <summary>获取当前注入的无头视口像素尺寸；未注入时为 <see langword="null" />。</summary>
    public Vector2? InjectedViewportSize => _injectedViewportSize;

    /// <summary>获取当前注入的无头鼠标屏幕坐标；未注入时为 <see langword="null" />。</summary>
    public Vector2? InjectedMousePosition => _injectedMousePosition;

    /// <summary>
    ///     显式取消当前进行中的中键或右键拖拽状态并归零边缘滚动驻留坡道计时，
    ///     适用于快捷键切换工具模式、弹出模态界面或脚本接管运镜时防止粘滞拖拽。
    /// </summary>
    public void CancelDrag() => ClearDragState();

    /// <summary>
    ///     绑定一个 <see cref="Node2D" /> 作为平滑跟随目标；传入 <see langword="null" /> 将解除跟随。
    /// </summary>
    /// <param name="target">待跟随的 2D 节点。</param>
    /// <param name="offset">附加在目标世界坐标上的偏移量。</param>
    public void SetFollowTarget(Node2D? target, Vector2 offset = default)
    {
        _followWorldPosition = null;
        if (target is null || !GodotObject.IsInstanceValid(target))
        {
            _followTargetNode = null;
            _followOffset = Vector2.Zero;
            return;
        }

        _followTargetNode = target;
        _followOffset = offset;
    }

    /// <summary>
    ///     绑定一个由模拟层每帧更新的世界坐标作为平滑跟随目标（适用于非节点或 ECS 实体）；传入 <see langword="null" /> 解除跟随。
    /// </summary>
    /// <param name="worldPosition">目标世界坐标。</param>
    /// <param name="offset">附加偏移量。</param>
    public void SetFollowWorldPosition(Vector2? worldPosition, Vector2 offset = default)
    {
        _followTargetNode = null;
        if (!worldPosition.HasValue ||
            !float.IsFinite(worldPosition.Value.X) ||
            !float.IsFinite(worldPosition.Value.Y))
        {
            _followWorldPosition = null;
            _followOffset = Vector2.Zero;
            return;
        }

        _followWorldPosition = worldPosition;
        _followOffset = offset;
    }

    /// <summary>解除当前所有节点或世界坐标跟随目标。</summary>
    public void ClearFollowTarget()
    {
        _followTargetNode = null;
        _followWorldPosition = null;
        _followOffset = Vector2.Zero;
    }

    /// <summary>
    ///     设置四侧 HUD 遮挡安全边距（屏幕像素，非负有限值生效），并在节点位于场景树内时重新夹取边界。
    /// </summary>
    /// <param name="leftPx">左侧 HUD 遮挡宽度（像素）。</param>
    /// <param name="topPx">顶部 HUD 遮挡高度（像素）。</param>
    /// <param name="rightPx">右侧 HUD 遮挡宽度（像素）。</param>
    /// <param name="bottomPx">底部 HUD 遮挡高度（像素）。</param>
    public void SetHudMargins(float leftPx, float topPx, float rightPx, float bottomPx)
    {
        _options.HudMarginLeftPx = SanitizeMarginPx(leftPx);
        _options.HudMarginTopPx = SanitizeMarginPx(topPx);
        _options.HudMarginRightPx = SanitizeMarginPx(rightPx);
        _options.HudMarginBottomPx = SanitizeMarginPx(bottomPx);
        if (GodotObject.IsInstanceValid(this) && IsInsideTree())
        {
            ClampToBounds();
        }
    }

    /// <summary>
    ///     将指定世界坐标瞬间居中到扣除四侧 HUD 边距后的可见视口中心，并夹取到含 HUD 边距扩展的边界内。
    /// </summary>
    /// <param name="focusWorld">期望呈现在无遮挡区域正中的世界坐标。</param>
    /// <param name="edgePanCooldownSeconds">跳转后抑制边缘滚动的冷却时长（秒）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Camera2D Position.")]
    public void CenterAtWorldWithHudCompensation(Vector2 focusWorld, float edgePanCooldownSeconds = 0f)
    {
        var compensated = ComputeHudCompensatedCameraPosition(
            focusWorld,
            MathF.Max(_options.AbsoluteMinZoom, Zoom.X),
            _options.HudMarginLeftPx,
            _options.HudMarginTopPx,
            _options.HudMarginRightPx,
            _options.HudMarginBottomPx);
        CenterAtWorld(compensated, edgePanCooldownSeconds);
    }

    /// <summary>
    ///     平滑缓动运镜，使指定世界坐标落入扣除四侧 HUD 边距后的可见视口中心。
    /// </summary>
    /// <param name="focusWorld">期望呈现在无遮挡区域正中的世界坐标。</param>
    /// <param name="durationSeconds">过渡时长（秒，默认 <c>0.42f</c>）。</param>
    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Tween APIs.")]
    public void SmoothPanToWorldWithHudCompensation(Vector2 focusWorld, float durationSeconds = 0.42f)
    {
        var compensated = ComputeHudCompensatedCameraPosition(
            focusWorld,
            MathF.Max(_options.AbsoluteMinZoom, Zoom.X),
            _options.HudMarginLeftPx,
            _options.HudMarginTopPx,
            _options.HudMarginRightPx,
            _options.HudMarginBottomPx);
        SmoothPanToWorld(compensated, durationSeconds);
    }

    /// <summary>
    ///     注入确定性无头视口尺寸与可选鼠标屏幕坐标，使 <c>--headless</c> 或自动化测试无需依赖 OS 窗口光标即可驱动边缘滚动、
    ///     光标锚点缩放与可见世界矩形查询。
    /// </summary>
    /// <param name="viewportSize">可选注入视口像素尺寸（宽高均为正有限值时生效）。</param>
    /// <param name="mousePosition">可选注入鼠标屏幕坐标（有限值时生效，同时自动标记视口已收到光标移动）。</param>
    public void SetHeadlessCoordinateOverride(Vector2? viewportSize, Vector2? mousePosition = null)
    {
        _injectedViewportSize = viewportSize.HasValue &&
                                float.IsFinite(viewportSize.Value.X) &&
                                float.IsFinite(viewportSize.Value.Y) &&
                                viewportSize.Value.X > 0f &&
                                viewportSize.Value.Y > 0f
            ? viewportSize
            : null;

        if (mousePosition.HasValue &&
            float.IsFinite(mousePosition.Value.X) &&
            float.IsFinite(mousePosition.Value.Y))
        {
            _injectedMousePosition = mousePosition;
            _mouseInWindow = true;
            _hasMouseMovedInViewport = true;
        }
        else
        {
            _injectedMousePosition = null;
        }
    }

    /// <summary>清除所有无头视口与鼠标坐标注入覆盖，恢复读取实时 Godot 视口与指针状态。</summary>
    public void ClearHeadlessCoordinateOverride()
    {
        _injectedViewportSize = null;
        _injectedMousePosition = null;
    }

    /// <summary>
    ///     使用帧率无关指数阻尼与径向死区推进目标跟随相机位置（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="currentPosition">当前相机世界坐标。</param>
    /// <param name="targetPosition">跟随目标世界坐标。</param>
    /// <param name="smoothSpeed">指数追踪速率（非正数时立即吸附至死区边界）。</param>
    /// <param name="deadzonePx">世界空间径向死区半径（像素）。</param>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <returns>推进后的相机世界坐标。</returns>
    public static Vector2 StepFollowPosition(
        Vector2 currentPosition,
        Vector2 targetPosition,
        float smoothSpeed,
        float deadzonePx,
        float deltaSeconds)
    {
        if (!float.IsFinite(targetPosition.X) || !float.IsFinite(targetPosition.Y))
        {
            return currentPosition;
        }

        var delta = targetPosition - currentPosition;
        var dist = delta.Length();
        var safeDeadzone = float.IsFinite(deadzonePx) && deadzonePx > 0f ? deadzonePx : 0f;
        if (dist <= safeDeadzone)
        {
            return currentPosition;
        }

        var effectiveTarget = safeDeadzone > 0f
            ? targetPosition - ((delta / dist) * safeDeadzone)
            : targetPosition;
        if (!float.IsFinite(smoothSpeed) || smoothSpeed <= 0f)
        {
            return effectiveTarget;
        }

        if (!float.IsFinite(deltaSeconds) || deltaSeconds <= 0f)
        {
            return currentPosition;
        }

        var alpha = 1f - MathF.Exp(-smoothSpeed * deltaSeconds);
        var next = currentPosition + ((effectiveTarget - currentPosition) * alpha);
        return next.DistanceTo(effectiveTarget) <= 0.05f ? effectiveTarget : next;
    }

    /// <summary>
    ///     计算经四侧 HUD 遮挡边距补偿后的相机中心世界坐标，使 <paramref name="focusWorld" /> 精确落于无遮挡视口区域的几何中心（纯托管静态方法）。
    /// </summary>
    /// <param name="focusWorld">期望居中的世界坐标。</param>
    /// <param name="zoom">当前相机缩放倍率（正有限值；无效时回退 <c>1f</c>）。</param>
    /// <param name="marginLeftPx">左侧 HUD 边距（屏幕像素）。</param>
    /// <param name="marginTopPx">顶部 HUD 边距（屏幕像素）。</param>
    /// <param name="marginRightPx">右侧 HUD 边距（屏幕像素）。</param>
    /// <param name="marginBottomPx">底部 HUD 边距（屏幕像素）。</param>
    /// <returns>补偿 HUD 遮挡后的相机世界坐标。</returns>
    public static Vector2 ComputeHudCompensatedCameraPosition(
        Vector2 focusWorld,
        float zoom,
        float marginLeftPx,
        float marginTopPx,
        float marginRightPx,
        float marginBottomPx)
    {
        var safeZoom = float.IsFinite(zoom) && zoom > 0.0001f ? zoom : 1f;
        var left = SanitizeMarginPx(marginLeftPx);
        var top = SanitizeMarginPx(marginTopPx);
        var right = SanitizeMarginPx(marginRightPx);
        var bottom = SanitizeMarginPx(marginBottomPx);
        return new Vector2(
            focusWorld.X + (((right - left) * 0.5f) / safeZoom),
            focusWorld.Y + (((bottom - top) * 0.5f) / safeZoom));
    }

    /// <summary>
    ///     将相机世界坐标夹取到同时包含基础留白与四侧 HUD 遮挡扩展的世界边界内，确保玩家总能将地图边缘拖出 HUD 遮挡区（纯托管静态方法）。
    /// </summary>
    /// <param name="position">目标相机世界坐标。</param>
    /// <param name="worldBounds">世界边界矩形。</param>
    /// <param name="paddingPx">四边基础留白像素宽度。</param>
    /// <param name="zoom">当前相机缩放倍率。</param>
    /// <param name="marginLeftPx">左侧 HUD 边距（屏幕像素）。</param>
    /// <param name="marginTopPx">顶部 HUD 边距（屏幕像素）。</param>
    /// <param name="marginRightPx">右侧 HUD 边距（屏幕像素）。</param>
    /// <param name="marginBottomPx">底部 HUD 边距（屏幕像素）。</param>
    /// <returns>夹取后的相机世界坐标。</returns>
    public static Vector2 ClampPositionWithHudMargins(
        Vector2 position,
        Rect2 worldBounds,
        float paddingPx,
        float zoom,
        float marginLeftPx,
        float marginTopPx,
        float marginRightPx,
        float marginBottomPx)
    {
        var pad = float.IsFinite(paddingPx) && paddingPx > 0f ? paddingPx : 0f;
        var safeZoom = float.IsFinite(zoom) && zoom > 0.0001f ? zoom : 1f;
        var leftWorld = SanitizeMarginPx(marginLeftPx) / safeZoom;
        var topWorld = SanitizeMarginPx(marginTopPx) / safeZoom;
        var rightWorld = SanitizeMarginPx(marginRightPx) / safeZoom;
        var bottomWorld = SanitizeMarginPx(marginBottomPx) / safeZoom;

        return new Vector2(
            Math.Clamp(position.X, worldBounds.Position.X - pad - leftWorld, worldBounds.End.X + pad + rightWorld),
            Math.Clamp(position.Y, worldBounds.Position.Y - pad - topWorld, worldBounds.End.Y + pad + bottomWorld));
    }

    /// <summary>
    ///     解析当前生效的视口尺寸：若配置了有效无头注入尺寸则优先返回，否则回退至实时视口尺寸（纯托管静态方法）。
    /// </summary>
    /// <param name="liveViewportSize">实时视口像素尺寸。</param>
    /// <param name="injectedViewportSize">可选无头注入视口像素尺寸。</param>
    /// <returns>生效的视口像素尺寸。</returns>
    public static Vector2 ResolveEffectiveViewportSize(Vector2 liveViewportSize, Vector2? injectedViewportSize)
    {
        if (injectedViewportSize.HasValue &&
            float.IsFinite(injectedViewportSize.Value.X) &&
            float.IsFinite(injectedViewportSize.Value.Y) &&
            injectedViewportSize.Value.X > 0f &&
            injectedViewportSize.Value.Y > 0f)
        {
            return injectedViewportSize.Value;
        }

        return liveViewportSize;
    }

    /// <summary>
    ///     解析当前生效的鼠标屏幕坐标：若配置了有效无头注入坐标则优先返回，否则在持有有效实时视口时返回实时坐标（纯托管静态方法）。
    /// </summary>
    /// <param name="hasLiveViewport">是否存在有效实时视口。</param>
    /// <param name="liveMousePosition">实时视口鼠标屏幕坐标。</param>
    /// <param name="injectedMousePosition">可选无头注入鼠标屏幕坐标。</param>
    /// <param name="resolvedMousePosition">解析得到的有效鼠标屏幕坐标。</param>
    /// <returns>解析到有效坐标时返回 <see langword="true" />。</returns>
    public static bool TryResolveEffectiveMousePosition(
        bool hasLiveViewport,
        Vector2 liveMousePosition,
        Vector2? injectedMousePosition,
        out Vector2 resolvedMousePosition)
    {
        if (injectedMousePosition.HasValue &&
            float.IsFinite(injectedMousePosition.Value.X) &&
            float.IsFinite(injectedMousePosition.Value.Y))
        {
            resolvedMousePosition = injectedMousePosition.Value;
            return true;
        }

        if (hasLiveViewport)
        {
            resolvedMousePosition = liveMousePosition;
            return true;
        }

        resolvedMousePosition = Vector2.Zero;
        return false;
    }

    /// <summary>
    ///     无引擎确定性单帧推进探针扩展版（纯托管静态方法）：支持目标跟随、HUD 边距补偿夹取与无头注入光标边缘滚动。
    /// </summary>
    /// <param name="position">当前相机世界坐标。</param>
    /// <param name="zoom">当前缩放倍率。</param>
    /// <param name="targetZoom">当前目标缩放倍率。</param>
    /// <param name="worldBounds">世界边界矩形。</param>
    /// <param name="options">相机选项配置。</param>
    /// <param name="deltaSeconds">原始帧时间增量（秒）。</param>
    /// <param name="keyboardDirection">键盘平移输入方向。</param>
    /// <param name="followTargetWorld">可选跟随目标世界坐标。</param>
    /// <param name="injectedViewportSize">可选无头注入视口尺寸（用于边缘滚动与可见性计算）。</param>
    /// <param name="injectedMousePosition">可选无头注入光标屏幕坐标（用于边缘滚动）。</param>
    /// <param name="isInputBlocked">是否阻塞输入。</param>
    /// <param name="edgePanEnabled">是否启用边缘滚动。</param>
    /// <returns>推进后的位置、缩放、目标缩放与本帧是否维持目标跟随。</returns>
    public static (Vector2 NextPosition, float NextZoom, float NextTargetZoom, bool StillFollowing) StepDeterministicFrameWithFollowAndHud(
        Vector2 position,
        float zoom,
        float targetZoom,
        Rect2 worldBounds,
        GodotTopDownCameraOptions? options,
        double deltaSeconds,
        Vector2 keyboardDirection = default,
        Vector2? followTargetWorld = null,
        Vector2? injectedViewportSize = null,
        Vector2? injectedMousePosition = null,
        bool isInputBlocked = false,
        bool edgePanEnabled = true)
    {
        var opt = options ?? new GodotTopDownCameraOptions();
        var dt = ClampDeltaSeconds(deltaSeconds, opt.MaxDeltaSeconds);
        var minZoom = ComputeMinZoomForExtent(MathF.Max(worldBounds.Size.X, worldBounds.Size.Y), opt);
        var externalSuppressed = opt.PanSuppressPredicate?.Invoke() ?? false;
        var nextZoom = Math.Clamp(zoom, minZoom, opt.MaxZoom);
        var nextTarget = Math.Clamp(targetZoom, minZoom, opt.MaxZoom);

        if (opt.SmoothZoomEnabled)
        {
            (nextZoom, nextTarget, _) = ResolveSmoothZoomFrame(
                nextZoom, nextTarget, useCursorAnchor: false, isInputBlocked, externalSuppressed, minZoom, opt.MaxZoom, opt.SmoothZoomSpeed, dt);
        }

        var nextPos = position;
        var stillFollowing = followTargetWorld.HasValue;
        var manualPanned = TryApplyDeterministicManualPan(
            ref nextPos, ref stillFollowing, opt, minZoom, nextZoom, dt, keyboardDirection, injectedViewportSize, injectedMousePosition, isInputBlocked, externalSuppressed, edgePanEnabled);

        var activeZoom = MathF.Max(minZoom, nextZoom);
        if (!isInputBlocked && !externalSuppressed && !manualPanned && stillFollowing && followTargetWorld.HasValue)
        {
            var desiredCenter = ComputeHudCompensatedCameraPosition(
                followTargetWorld.Value, activeZoom, opt.HudMarginLeftPx, opt.HudMarginTopPx, opt.HudMarginRightPx, opt.HudMarginBottomPx);
            nextPos = StepFollowPosition(nextPos, desiredCenter, opt.FollowSmoothSpeed, opt.FollowDeadzonePx, dt);
        }

        nextPos = ClampPositionWithHudMargins(
            nextPos, worldBounds, opt.BoundsPaddingPx, activeZoom, opt.HudMarginLeftPx, opt.HudMarginTopPx, opt.HudMarginRightPx, opt.HudMarginBottomPx);
        return (nextPos, nextZoom, nextTarget, stillFollowing);
    }

    private static bool TryApplyDeterministicManualPan(
        ref Vector2 position,
        ref bool stillFollowing,
        GodotTopDownCameraOptions opt,
        float minZoom,
        float nextZoom,
        float dt,
        Vector2 keyboardDirection,
        Vector2? injectedViewportSize,
        Vector2? injectedMousePosition,
        bool isInputBlocked,
        bool externalSuppressed,
        bool edgePanEnabled)
    {
        if (isInputBlocked || externalSuppressed)
        {
            return false;
        }

        if (keyboardDirection != Vector2.Zero)
        {
            position += keyboardDirection.Normalized() * (opt.KeyboardPanSpeed / MathF.Max(minZoom, nextZoom)) * dt;
            if (opt.CancelFollowOnManualPan)
            {
                stillFollowing = false;
            }

            return true;
        }

        if (!edgePanEnabled || !injectedViewportSize.HasValue || !injectedMousePosition.HasValue)
        {
            return false;
        }

        var edgeVec = ComputeEdgePanVector(injectedMousePosition.Value, injectedViewportSize.Value, opt.EdgePanMarginPx);
        if (edgeVec == Vector2.Zero)
        {
            return false;
        }

        var len = edgeVec.Length();
        var scaled = len > 1f ? edgeVec / len : edgeVec;
        position += scaled * (opt.EdgePanSpeed / MathF.Max(minZoom, nextZoom)) * dt;
        if (opt.CancelFollowOnManualPan)
        {
            stillFollowing = false;
        }

        return true;
    }

    private static float SanitizeMarginPx(float marginPx) =>
        float.IsFinite(marginPx) && marginPx > 0f ? marginPx : 0f;

    private void HandleManualPanFollowCancellation()
    {
        if (_options.CancelFollowOnManualPan)
        {
            ClearFollowTarget();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Camera2D Position.")]
    private void UpdateTargetFollow(float dt)
    {
        if (IsDragging || HasSmoothPanTween)
        {
            return;
        }

        var targetWorld = FollowTargetWorldPosition;
        if (!targetWorld.HasValue)
        {
            return;
        }

        var desired = ComputeHudCompensatedCameraPosition(
            targetWorld.Value,
            MathF.Max(_options.AbsoluteMinZoom, Zoom.X),
            _options.HudMarginLeftPx,
            _options.HudMarginTopPx,
            _options.HudMarginRightPx,
            _options.HudMarginBottomPx);
        Position = StepFollowPosition(Position, desired, _options.FollowSmoothSpeed, _options.FollowDeadzonePx, dt);
        ClampToBounds();
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Viewport size when no headless override is active.")]
    private Vector2 GetEffectiveViewportSize()
    {
        var liveSize = GodotObject.IsInstanceValid(this) && IsInsideTree()
            ? GetViewportRect().Size
            : Vector2.Zero;
        return ResolveEffectiveViewportSize(liveSize, _injectedViewportSize);
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Viewport mouse position when no headless override is active.")]
    private bool TryGetEffectiveMousePosition(out Vector2 mousePosition)
    {
        if (_injectedMousePosition.HasValue)
        {
            return TryResolveEffectiveMousePosition(
                hasLiveViewport: false,
                Vector2.Zero,
                _injectedMousePosition,
                out mousePosition);
        }

        var viewport = GetViewport();
        var hasLive = viewport is not null && GodotObject.IsInstanceValid(viewport);
        return TryResolveEffectiveMousePosition(
            hasLive,
            hasLive ? viewport!.GetMousePosition() : Vector2.Zero,
            injectedMousePosition: null,
            out mousePosition);
    }
}
