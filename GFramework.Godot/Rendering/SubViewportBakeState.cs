// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Rendering;

/// <summary>
///     离屏 <see cref="SubViewport" /> 烘焙门控的 4 态 GPU 同步屏障状态。
/// </summary>
public enum SubViewportBakeState
{
    /// <summary>空闲态：尚未发起烘焙或已重置，不持有有效纹理屏障。</summary>
    Idle = 0,

    /// <summary>待绘制态：已请求重绘并开启视口更新，等待宿主 <c>_Draw()</c> 提交绘制指令。</summary>
    PendingDraw = 1,

    /// <summary>已提交态：<c>_Draw()</c> 已提交绘制，正等待 GPU / <see cref="RenderingServer" /> 完成渲染并自动切回禁用更新。</summary>
    DrawSubmitted = 2,

    /// <summary>就绪态：当前序列号对应的烘焙已完成（或由无头/看门狗回退完成），离屏纹理可安全读取。</summary>
    Ready = 3,
}
