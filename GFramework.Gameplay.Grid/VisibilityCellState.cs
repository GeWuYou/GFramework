// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Grid;

/// <summary>
///     战争迷雾 / 视野遮罩的三态单元格可见性。
/// </summary>
public enum VisibilityCellState : byte
{
    /// <summary>从未被观测到的未探索区域。</summary>
    Unexplored = 0,

    /// <summary>曾经观测过但当前不在实时视野内的已探索区域。</summary>
    Explored = 1,

    /// <summary>当前处于实时视野内的可见区域。</summary>
    Visible = 2,
}
