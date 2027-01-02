// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Common.Display;

/// <summary>
///     二维缩放细节分级（Zoom-LOD）用户策略偏好：在自动均衡、高细节优先与性能优先之间调节分级阈值偏移。
/// </summary>
public enum ZoomLodMode
{
    /// <summary>自动均衡模式：使用标准等效缩放阈值，并可响应持续帧率压力提前收紧细节档位。</summary>
    Auto = 0,

    /// <summary>高细节优先：下移降级阈值，使更远镜头仍保留精细纹理、阴影与微装饰。</summary>
    HighDetail = 1,

    /// <summary>性能优先：上移降级阈值，更早切入轻量合批与宏观战略视角以稳住帧率。</summary>
    Performance = 2,
}
