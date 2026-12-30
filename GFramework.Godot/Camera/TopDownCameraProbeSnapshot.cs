// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Camera;

/// <summary>
///     <see cref="GodotTopDownCamera2D" /> 的只读确定性探测快照，供集成测试与诊断面板原子读取相机当前状态。
/// </summary>
/// <param name="Position">当前世界坐标位置。</param>
/// <param name="Zoom">当前水平缩放倍率。</param>
/// <param name="TargetZoom">平滑滚轮缩放追踪的目标缩放倍率。</param>
/// <param name="CurrentMinZoom">当前世界边界对应的自适应最小缩放倍率。</param>
/// <param name="WorldBounds">当前生效的世界边界矩形。</param>
/// <param name="IsInputBlocked">输入是否处于阻塞状态。</param>
/// <param name="IsDragging">是否正处于中键或右键拖拽态。</param>
/// <param name="EdgePanEnabled">屏幕边缘滚动总开关状态。</param>
/// <param name="EdgePanSuppressed">屏幕边缘滚动是否被临时抑制。</param>
/// <param name="EdgePanHoldTime">当前边缘滚动连续驻留坡道计时（秒）。</param>
/// <param name="EdgePanCooldownRemaining">跳转聚焦后剩余的边缘滚动冷却时长（秒）。</param>
/// <param name="IsMouseInWindow">鼠标指针当前是否位于窗口内。</param>
/// <param name="HasSmoothPanTween">是否存在正在运行的脚本平滑运镜补间。</param>
/// <param name="PanSpeedScale">当前平移速度倍率。</param>
/// <param name="ZoomSpeedScale">当前滚轮缩放速度倍率。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct TopDownCameraProbeSnapshot(
    Vector2 Position,
    float Zoom,
    float TargetZoom,
    float CurrentMinZoom,
    Rect2 WorldBounds,
    bool IsInputBlocked,
    bool IsDragging,
    bool EdgePanEnabled,
    bool EdgePanSuppressed,
    float EdgePanHoldTime,
    float EdgePanCooldownRemaining,
    bool IsMouseInWindow,
    bool HasSmoothPanTween,
    float PanSpeedScale,
    float ZoomSpeedScale);
