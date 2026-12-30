// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Godot;

namespace GFramework.Godot.Vfx.Pooling;

/// <summary>
///     指定 2D 视觉特效池化服务与爆发覆盖层放置生成坐标时使用的坐标系。
/// </summary>
public enum VfxCoordinateSpace
{
    /// <summary>
    ///     局部坐标系（默认）：写入 <see cref="Node2D.Position" />，相对宿主容器节点定位。
    /// </summary>
    Local = 0,

    /// <summary>
    ///     世界坐标系：写入 <see cref="Node2D.GlobalPosition" />，即使宿主容器经过平移/缩放也能精确定位到世界坐标。
    /// </summary>
    Global = 1,
}
