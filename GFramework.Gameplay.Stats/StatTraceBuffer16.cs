// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;

namespace GFramework.Gameplay.Stats;

/// <summary>
///     16 槽栈内联数值追踪缓冲区：允许在栈上承载含引用字段（<see cref="string" />）的 <see cref="StatTraceEntry" />，
///     配合 <see cref="StatTraceBuilder" /> 实现真正的 0 字节托管堆分配数值分解求值。
/// </summary>
[InlineArray(Capacity)]
public struct StatTraceBuffer16
{
    /// <summary>当前栈内联缓冲区可容纳的追踪步数上限。</summary>
    public const int Capacity = 16;

    private StatTraceEntry _element0;
}
