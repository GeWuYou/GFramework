// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     控制 <see cref="GodotAudioService" /> 的 2D 空间与立体声声像（<see cref="AudioStreamPlayer2D" />）声道池分配策略。
/// </summary>
public enum Spatial2DPoolMode
{
    /// <summary>
    ///     禁用 2D 空间声像池（默认）：不创建任何 <see cref="AudioStreamPlayer2D" /> 节点，所有 SFX 通过标准非空间播放器播放。
    /// </summary>
    Disabled = 0,

    /// <summary>
    ///     按需懒加载：启动时不预先创建 2D 播放器节点，仅在首次收到非零声像（<c>Pan</c>）或 2D 空间播放请求时按通道按需创建并复用。
    /// </summary>
    LazyOnDemand = 1,

    /// <summary>
    ///     预热急加载：在音频服务初始化时立即预先创建完整 2D 空间声像池，消除首次播放空间音效时的节点分配开销。
    /// </summary>
    Eager = 2,
}
