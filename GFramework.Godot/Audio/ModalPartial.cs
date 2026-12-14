// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Audio;

/// <summary>
///     描述模态共振合成中的单个谐波分音。
/// </summary>
/// <param name="FrequencyHz">基频（Hz）。</param>
/// <param name="Gain">分音线性权重。</param>
/// <param name="DecaySeconds">指数衰减时间常数（秒）。</param>
/// <param name="PitchDropHz">可选的起音瞬间频降偏移（Hz）。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct ModalPartial(
    float FrequencyHz,
    float Gain,
    float DecaySeconds,
    float PitchDropHz = 0f);
