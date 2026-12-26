// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Grid;

/// <summary>
///     <see cref="GridVisibilityMask" /> 的可序列化确定性状态快照，按行主序保存每个网格单元的三态可见性。
/// </summary>
/// <param name="Width">遮罩网格宽度。</param>
/// <param name="Height">遮罩网格高度。</param>
/// <param name="Cells">按 <c>(y * Width) + x</c> 行主序存储的单元格可见性数组（字节值对应 <see cref="VisibilityCellState" />）。</param>
public readonly record struct GridVisibilityMaskState(
    int Width,
    int Height,
    byte[] Cells);
