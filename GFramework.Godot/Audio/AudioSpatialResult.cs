// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Audio;

/// <summary>
///     表示一次 2D 空间音效定位计算的结果。
/// </summary>
/// <param name="GainDbOffset">因距离产生的非正分贝增益偏移（dB）。</param>
/// <param name="Pan">归一化立体声声像（<c>-1</c> 最左，<c>0</c> 居中，<c>+1</c> 最右）。</param>
/// <param name="IsCulled">当距离超限且启用剔除时为 <see langword="true" />。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct AudioSpatialResult(float GainDbOffset, float Pan, bool IsCulled);
