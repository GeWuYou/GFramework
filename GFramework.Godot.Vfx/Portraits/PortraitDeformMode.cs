// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     分层立绘网格的形变模式，控制图层顶点如何响应周期摆动与锚点权重。
/// </summary>
public enum PortraitDeformMode
{
    /// <summary>
    ///     刚体模式：不产生柔性网格摆动，仅跟随刚性枢轴或局部呼吸位姿。
    /// </summary>
    Rigid = 0,

    /// <summary>
    ///     线性波模式：沿指定方向角传播平稳横向行波，适用于披风、飘带与轻质布料。
    /// </summary>
    Linear = 1,

    /// <summary>
    ///     发束流动模式：沿发丝方向做带弧长补偿的横向摆动，抑制非物理橡皮筋拉伸。
    /// </summary>
    StrandFlow = 2,

    /// <summary>
    ///     样条悬臂流模式：以固定根部为悬臂梁产生 C∞ 光滑弯曲形变，适用于长发、衣摆与丝带。
    /// </summary>
    SplineFlow = 3,
}
