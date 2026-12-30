// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;

namespace GFramework.Gameplay.Stats;

/// <summary>
///     32 槽栈内联数值追踪缓冲区：适用于包含较多词条、增益或光环叠加的复杂数值面板分解。
/// </summary>
[InlineArray(Capacity)]
public struct StatTraceBuffer32
{
    /// <summary>当前栈内联缓冲区可容纳的追踪步数上限。</summary>
    public const int Capacity = 32;

    private StatTraceEntry _element0;
}
