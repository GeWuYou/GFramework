// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Vfx.Choreography;

/// <summary>
///     单帧镜头震动采样结果，包含水平/垂直位移（像素）、旋转角（弧度）与当前剩余创伤值。
/// </summary>
/// <param name="OffsetX">水平位移（像素）。</param>
/// <param name="OffsetY">垂直位移（像素）。</param>
/// <param name="RotationRadians">镜头倾角偏移（弧度）。</param>
/// <param name="Trauma">当前剩余创伤强度（<c>[0, 1]</c>）。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct CameraShakeSample(
    float OffsetX,
    float OffsetY,
    float RotationRadians,
    float Trauma);
