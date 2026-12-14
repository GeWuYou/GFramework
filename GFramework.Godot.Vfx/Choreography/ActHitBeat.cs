// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Vfx.Choreography;

/// <summary>
///     动作编排时间轴上的单个视听打击节拍，用于同步触发特效、音效、顿帧与镜头震动。
/// </summary>
/// <param name="TimeSeconds">节拍在时间轴上的触发时刻（秒，非负）。</param>
/// <param name="VfxCueId">可选视觉特效标识键。</param>
/// <param name="AudioCueId">可选音频提示标识键。</param>
/// <param name="HitstopSeconds">可选触发顿帧时长（秒，非负）。</param>
/// <param name="Trauma">可选叠加的镜头震动创伤量（<c>[0, 1]</c>）。</param>
/// <param name="EventTag">可选语义事件标签，供上层玩法或演出回调区分节点。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct ActHitBeat(
    double TimeSeconds,
    string? VfxCueId = null,
    string? AudioCueId = null,
    double HitstopSeconds = 0d,
    float Trauma = 0f,
    string? EventTag = null);
