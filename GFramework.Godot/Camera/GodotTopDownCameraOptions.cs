// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Camera;

/// <summary>
///     配置 <see cref="GodotTopDownCamera2D" /> 的缩放上下限、平移速率、边缘滚动与边界留白参数。
/// </summary>
public sealed class GodotTopDownCameraOptions
{
    /// <summary>获取或设置基准地图尺寸下的默认最小缩放倍率（默认 <c>0.50f</c>）。</summary>
    public float DefaultMinZoom { get; set; } = 0.50f;

    /// <summary>获取或设置超大世界尺寸时的绝对最小缩放下限（默认 <c>0.25f</c>）。</summary>
    public float AbsoluteMinZoom { get; set; } = 0.25f;

    /// <summary>获取或设置最大放大倍率（默认 <c>2.0f</c>）。</summary>
    public float MaxZoom { get; set; } = 2.0f;

    /// <summary>获取或设置单次滚轮步进缩放系数（默认 <c>0.12f</c>）。</summary>
    public float ZoomStep { get; set; } = 0.12f;

    /// <summary>获取或设置自适应最小缩放的参考世界跨度（像素，默认 <c>2048f</c>）。</summary>
    public float ZoomScaleReferenceExtentPx { get; set; } = 2048f;

    /// <summary>获取或设置调用 <see cref="GodotTopDownCamera2D.FrameMap" /> 时的默认初始缩放倍率（默认 <c>1.55f</c>）。</summary>
    public float DefaultFrameZoom { get; set; } = 1.55f;

    /// <summary>获取或设置方向键平移基准速度（像素/秒，默认 <c>620f</c>）。</summary>
    public float KeyboardPanSpeed { get; set; } = 620f;

    /// <summary>获取或设置屏幕边缘滚动基准速度（像素/秒，默认 <c>680f</c>）。</summary>
    public float EdgePanSpeed { get; set; } = 680f;

    /// <summary>获取或设置触发边缘滚动的视口边距厚度（像素，默认 <c>22f</c>）。</summary>
    public float EdgePanMarginPx { get; set; } = 22f;

    /// <summary>获取或设置边缘滚动从起步加速到全速的坡道时长（秒，默认 <c>0.10f</c>）。</summary>
    public float EdgePanRampSeconds { get; set; } = 0.10f;

    /// <summary>获取或设置右键按下后判定为拖拽（而非短按取消）的屏幕像素位移阈值（默认 <c>6f</c>）。</summary>
    public float RightDragThresholdPx { get; set; } = 6f;

    /// <summary>获取或设置世界边界外允许相机中心继续越界留白的像素宽度（默认 <c>140f</c>）。</summary>
    public float BoundsPaddingPx { get; set; } = 140f;

    /// <summary>获取或设置滚轮缩放时是否以鼠标光标所在世界坐标为锚点进行缩放（默认 <see langword="false" /> 以保持既有中心缩放行为）。</summary>
    public bool ZoomTowardCursor
    {
        get;
        set;
    }

    /// <summary>获取或设置当鼠标悬停在任意可交互 GUI 控件上时是否忽略滚轮缩放（默认 <see langword="true" />）。</summary>
    public bool IgnoreWheelOverGui { get; set; } = true;

    /// <summary>获取或设置可选的可重绑向上平移输入动作名；为空时回退至方向键上。</summary>
    public string? PanUpAction
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的可重绑向下平移输入动作名；为空时回退至方向键下。</summary>
    public string? PanDownAction
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的可重绑向左平移输入动作名；为空时回退至方向键左。</summary>
    public string? PanLeftAction
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的可重绑向右平移输入动作名；为空时回退至方向键右。</summary>
    public string? PanRightAction
    {
        get;
        set;
    }

    /// <summary>获取或设置是否启用滚轮平滑指数缩放过渡（默认 <see langword="true" />；设为 <see langword="false" /> 时立即跳变缩放）。</summary>
    public bool SmoothZoomEnabled { get; set; } = true;

    /// <summary>获取或设置滚轮平滑指数缩放速率系数（默认 <c>14f</c>；遵循 <c>1 - exp(-speed * dt)</c>）。</summary>
    public float SmoothZoomSpeed { get; set; } = 14f;

    /// <summary>获取或设置 <c>_Process</c> 帧增量上限（秒，默认 <c>0.05f</c>），防止卡顿或断点恢复时产生相机瞬移。</summary>
    public float MaxDeltaSeconds { get; set; } = 0.05f;

    /// <summary>获取或设置当焦点位于 <see cref="LineEdit" />、<see cref="TextEdit" /> 或 <see cref="CodeEdit" /> 时是否抑制键盘平移（默认 <see langword="true" />）。</summary>
    public bool SuppressPanWhenTextInputFocused { get; set; } = true;

    /// <summary>获取或设置当鼠标悬停在可拦截鼠标的 GUI 控件上时是否抑制边缘滚动（默认 <see langword="true" />）。</summary>
    public bool SuppressEdgePanOverGui { get; set; } = true;

    /// <summary>
    ///     获取或设置全局抑制所有相机交互（键盘平移、拖拽与滚轮缩放）的修饰键组合（例如设为 <see cref="CameraInputModifiers.Ctrl" />
    ///     以防止 <c>Ctrl+方向键</c> 或 <c>Ctrl+滚轮</c> 快捷键误移动相机；默认 <see cref="CameraInputModifiers.None" />）。
    /// </summary>
    public CameraInputModifiers SuppressInputModifiers { get; set; } = CameraInputModifiers.None;

    /// <summary>获取或设置专门抑制键盘平移的修饰键组合（默认 <see cref="CameraInputModifiers.None" />）。</summary>
    public CameraInputModifiers SuppressKeyboardPanModifiers { get; set; } = CameraInputModifiers.None;

    /// <summary>获取或设置专门抑制鼠标拖拽平移的修饰键组合（默认 <see cref="CameraInputModifiers.None" />）。</summary>
    public CameraInputModifiers SuppressDragModifiers { get; set; } = CameraInputModifiers.None;

    /// <summary>获取或设置专门抑制滚轮缩放的修饰键组合（默认 <see cref="CameraInputModifiers.None" />）。</summary>
    public CameraInputModifiers SuppressZoomModifiers { get; set; } = CameraInputModifiers.None;

    /// <summary>
    ///     获取或设置可选的外部平移抑制闸门谓词；返回 <see langword="true" /> 时暂停键盘平移、边缘滚动、滚轮缩放与拖拽，
    ///     适合接入模态面板、控制台或剧情演出状态。
    /// </summary>
    public Func<bool>? PanSuppressPredicate
    {
        get;
        set;
    }

    /// <summary>获取或设置目标跟随模式下的平滑指数追踪速率（默认 <c>10f</c>；非正数时立即吸附至目标位置）。</summary>
    public float FollowSmoothSpeed { get; set; } = 10f;

    /// <summary>获取或设置目标跟随模式下的世界空间径向死区半径（像素，默认 <c>4f</c>），用于滤除微小抖动。</summary>
    public float FollowDeadzonePx { get; set; } = 4f;

    /// <summary>获取或设置玩家手动拖拽或键盘平移时是否自动解除目标跟随（默认 <see langword="true" />）。</summary>
    public bool CancelFollowOnManualPan { get; set; } = true;

    /// <summary>获取或设置左侧常驻 HUD 遮挡边距（屏幕像素，默认 <c>0f</c>），用于聚焦偏移补偿与边界夹取扩展。</summary>
    public float HudMarginLeftPx
    {
        get;
        set;
    }

    /// <summary>获取或设置顶部常驻 HUD 遮挡边距（屏幕像素，默认 <c>0f</c>），用于聚焦偏移补偿与边界夹取扩展。</summary>
    public float HudMarginTopPx
    {
        get;
        set;
    }

    /// <summary>获取或设置右侧常驻 HUD 遮挡边距（屏幕像素，默认 <c>0f</c>），用于聚焦偏移补偿与边界夹取扩展。</summary>
    public float HudMarginRightPx
    {
        get;
        set;
    }

    /// <summary>获取或设置底部常驻 HUD 遮挡边距（屏幕像素，默认 <c>0f</c>），用于聚焦偏移补偿与边界夹取扩展。</summary>
    public float HudMarginBottomPx
    {
        get;
        set;
    }
}
