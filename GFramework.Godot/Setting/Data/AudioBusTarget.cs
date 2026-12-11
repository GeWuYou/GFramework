// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Setting.Data;

/// <summary>
///     描述一个 Godot 音频总线目标及其在线性满音量下的基准分贝偏移（dB）。
/// </summary>
/// <param name="Name">Godot <c>AudioServer</c> 中的总线名称。</param>
/// <param name="BaseDb">线性音量为 <c>1.0</c> 时的基准增益偏移（单位 dB），默认为 <c>0f</c>。</param>
public readonly record struct AudioBusTarget(string Name, float BaseDb = 0f);
