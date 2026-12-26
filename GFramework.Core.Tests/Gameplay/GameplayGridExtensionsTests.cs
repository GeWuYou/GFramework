// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Gameplay.Grid;
using NUnit.Framework;

namespace GFramework.Core.Tests.Gameplay;

/// <summary>
///     验证 <see cref="CircleSpanCache" />、<see cref="UniformSpatialHashGrid{TItem}" />、<see cref="SparseRowGrid{T}" />、
///     <see cref="GridLineOfSight" />、<see cref="GridVisibilityMask" />、连续 <see cref="GridFootprint" />、
///     多目标 <see cref="FlatAStarWorkspace" />、<see cref="CopyOnWriteColumnGrid{T}.SharesColumnWith" />
///     以及 <see cref="FlowFieldWorkspace" /> 中心差分、局部方向烘焙与加权增量开放区域。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GameplayGridExtensionsTests
{
    /// <summary>验证圆盘行跨度缓存与边界裁剪遍历精确匹配欧氏圆方程。</summary>
    [Test]
    public void CircleSpanCache_Should_MatchEuclideanDisk()
    {
        var hits = new HashSet<GridPoint>();
        CircleSpanCache.ForEachCell(new GridPoint(5, 5), radius: 2, new GridRect(0, 0, 10, 10), (x, y) => hits.Add(new GridPoint(x, y)));

        Assert.Multiple(() =>
        {
            Assert.That(hits, Has.Count.EqualTo(13));
            Assert.That(hits.Contains(new GridPoint(5, 3)), Is.True);
            Assert.That(hits.Contains(new GridPoint(7, 7)), Is.False);
        });
    }

    /// <summary>验证均匀空间哈希网格在半径查询、矩形查询与代际清空下表现正确。</summary>
    [Test]
    public void UniformSpatialHashGrid_Should_QueryRadiusRectAndClear()
    {
        var grid = new UniformSpatialHashGrid<int>(cellSize: 4f);
        grid.Insert(1, 1f, 1f);
        grid.Insert(2, 3f, 2f);
        grid.Insert(3, 20f, 20f);

        var radiusHits = new List<int>();
        var rectHits = new List<int>();
        grid.QueryRadius(2f, 1.5f, 2f, radiusHits);
        grid.QueryRect(0f, 0f, 5f, 5f, rectHits);

        grid.Clear();
        var afterClear = new List<int>();
        grid.QueryRadius(2f, 1.5f, 10f, afterClear);

        Assert.Multiple(() =>
        {
            Assert.That(radiusHits, Is.EquivalentTo((int[])[1, 2]));
            Assert.That(rectHits, Is.EquivalentTo((int[])[1, 2]));
            Assert.That(afterClear, Is.Empty);
        });
    }

    /// <summary>验证按行惰性分配网格仅在写入非默认值时分配对应行，并支持清行回收。</summary>
    [Test]
    public void SparseRowGrid_Should_AllocateRowsLazilyAndSupportClearRow()
    {
        var sparse = new SparseRowGrid<int>(width: 16, height: 16, defaultValue: -1);
        sparse[3, 4] = -1;
        Assert.That(sparse.AllocatedRowCount, Is.Zero);

        sparse[3, 4] = 99;
        var hasRow4 = sparse.TryGetRowSpan(4, out var row4);
        var row4Value = hasRow4 ? row4[3] : -1;
        var hasRow5 = sparse.TryGetRowSpan(5, out _);

        sparse.ClearRow(4);
        Assert.Multiple(() =>
        {
            Assert.That(hasRow4, Is.True);
            Assert.That(row4Value, Is.EqualTo(99));
            Assert.That(hasRow5, Is.False);
            Assert.That(sparse.AllocatedRowCount, Is.Zero);
            Assert.That(sparse[3, 4], Is.EqualTo(-1));
        });
    }

    /// <summary>验证视线检测、阴影投射视野与三态视野遮罩的帧间降级行为。</summary>
    [Test]
    public void GridLineOfSightAndVisibilityMask_Should_BlockBehindWallAndDemoteVisibleToExplored()
    {
        static bool IsWall(int x, int y) => x == 4 && y is >= 2 and <= 6;

        var clearLos = GridLineOfSight.HasLineOfSight(new GridPoint(2, 4), new GridPoint(3, 4), IsWall);
        var blockedLos = GridLineOfSight.HasLineOfSight(new GridPoint(2, 4), new GridPoint(6, 4), IsWall);

        var mask = new GridVisibilityMask(10, 10);
        mask.RevealFieldOfView(new GridPoint(2, 4), radius: 5, IsWall);
        var behindWallVisible = mask.IsVisible(6, 4);
        var frontVisible = mask.IsVisible(3, 4);

        mask.BeginFrame();
        var afterFrameState = mask.GetState(3, 4);

        Assert.Multiple(() =>
        {
            Assert.That(clearLos, Is.True);
            Assert.That(blockedLos, Is.False);
            Assert.That(frontVisible, Is.True);
            Assert.That(behindWallVisible, Is.False);
            Assert.That(afterFrameState, Is.EqualTo(VisibilityCellState.Explored));
        });
    }

    /// <summary>验证 supercover 视线模式会阻断任何被线段穿过的单侧不透明墙格。</summary>
    [Test]
    public void GridLineOfSight_Supercover_Should_BlockSingleWallCrossedBySegment()
    {
        static bool IsSingleWall(int x, int y) => x == 1 && y == 1;

        var los = GridLineOfSight.HasLineOfSight(
            new GridPoint(0, 0),
            new GridPoint(2, 1),
            IsSingleWall,
            supercover: true);

        Assert.That(los, Is.False);
    }

    /// <summary>验证连续占地包含检测、距离计算、圆推离分离向量与写时复制列共享查询。</summary>
    [Test]
    public void GridFootprintContinuousAndCowSharesColumn_Should_WorkAccurately()
    {
        var fp = new GridFootprint(2, 2);
        var origin = new GridPoint(4, 4);
        var inside = fp.ContainsContinuous(origin, 5.5f, 5.5f);
        var dist = fp.EuclideanDistanceToContinuous(origin, 7f, 5f);
        var overlapped = fp.TryResolveOverlapSeparation(origin, 6.2f, 5.0f, radius: 0.5f, out var pushX, out var pushY);

        var gridA = new CopyOnWriteColumnGrid<int>(4, 4);
        var gridB = gridA.Clone();
        gridB[1, 2] = 7;

        Assert.Multiple(() =>
        {
            Assert.That(inside, Is.True);
            Assert.That(dist, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(overlapped, Is.True);
            Assert.That(pushX, Is.EqualTo(0.3f).Within(1e-5f));
            Assert.That(pushY, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(gridA.SharesColumnWith(gridB, 0), Is.True);
            Assert.That(gridA.SharesColumnWith(gridB, 1), Is.False);
        });
    }

    /// <summary>验证多目标 A* 返回抵达最近可达目标的最短路径。</summary>
    [Test]
    public void FlatAStarWorkspace_TryFindPathToAny_Should_SelectNearestReachableGoal()
    {
        var astar = new FlatAStarWorkspace(10, 10);
        ReadOnlySpan<GridPoint> goals = [new GridPoint(8, 0), new GridPoint(3, 0)];
        var path = new List<GridPoint>();

        var found = astar.TryFindPathToAny(new GridPoint(0, 0), goals, static (_, _) => true, path);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            Assert.That(path[^1], Is.EqualTo(new GridPoint(3, 0)));
            Assert.That(path, Has.Count.EqualTo(4));
        });
    }

    /// <summary>验证多目标 A* 在空目标、越界目标、不可达目标及 Span 缓冲区不足时均返回 false 且清零输出。</summary>
    [Test]
    public void FlatAStarWorkspace_TryFindPathToAny_Should_HandleEmptyBlockedOutOfBoundsUnreachableAndShortBuffer()
    {
        var astar = new FlatAStarWorkspace(6, 6);
        var path = new List<GridPoint> { new(1, 1) };
        static bool HasWallAtX2(int x, int _) => x != 2;

        var emptyOk = astar.TryFindPathToAny(new GridPoint(0, 0), [], static (_, _) => true, path);
        var oobOk = astar.TryFindPathToAny(new GridPoint(0, 0), [new GridPoint(99, 99)], static (_, _) => true, path);
        var blockedGoalOk = astar.TryFindPathToAny(new GridPoint(0, 0), [new GridPoint(2, 0)], HasWallAtX2, path);
        var unreachableOk = astar.TryFindPathToAny(new GridPoint(0, 0), [new GridPoint(5, 0)], HasWallAtX2, path);

        Span<GridPoint> shortBuf = stackalloc GridPoint[2];
        var shortBufOk = astar.TryFindPathToAny(new GridPoint(0, 0), [new GridPoint(4, 0)], static (_, _) => true, shortBuf, out var shortLen);

        Span<GridPoint> fitBuf = stackalloc GridPoint[8];
        var fitBufOk = astar.TryFindPathToAny(new GridPoint(0, 0), [new GridPoint(4, 0)], static (_, _) => true, fitBuf, out var fitLen);

        Assert.Multiple(() =>
        {
            Assert.That(emptyOk, Is.False);
            Assert.That(path, Is.Empty);
            Assert.That(oobOk, Is.False);
            Assert.That(blockedGoalOk, Is.False);
            Assert.That(unreachableOk, Is.False);
            Assert.That(shortBufOk, Is.False);
            Assert.That(shortLen, Is.Zero);
            Assert.That(fitBufOk, Is.True);
            Assert.That(fitLen, Is.EqualTo(5));
        });
    }

    /// <summary>验证流场中心差分平滑烘焙、局部区域重烘焙以及加权流场增量开放区域与全量重算一致。</summary>
    [Test]
    public void FlowFieldWorkspace_CenteredDiffPartialBakeAndWeightedOpenRegions_Should_MatchFullCompute()
    {
        var wallOpen = false;
        bool IsPassable(int x, int y) => !(x == 3 && y >= 1 && y <= 5 && !wallOpen);
        int StepCost(int x, int y) => y == 3 ? 1 : 3;

        var incremental = new FlowFieldWorkspace(8, 8);
        var reference = new FlowFieldWorkspace(8, 8);
        ReadOnlySpan<GridPoint> goals = [new GridPoint(6, 3)];

        incremental.ComputeWeighted(goals, IsPassable, StepCost);
        incremental.BakeDirections(useCenteredDifference: true);
        Assert.That(incremental.TryGetBakedDirection(4, 2, out var cdx, out var cdy), Is.True);
        Assert.That((cdx * cdx) + (cdy * cdy), Is.EqualTo(1f).Within(1e-4f));

        wallOpen = true;
        var updated = incremental.OpenRegionWeighted(new GridRect(3, 1, 1, 5), IsPassable, StepCost);
        reference.ComputeWeighted(goals, IsPassable, StepCost);
        incremental.BakeDirections(new GridRect(2, 1, 3, 5), useCenteredDifference: true);

        Assert.Multiple(() =>
        {
            Assert.That(updated, Is.GreaterThan(0));
            Assert.That(incremental.HasBakedDirections, Is.True);
            for (var y = 0; y < 8; y++)
            {
                for (var x = 0; x < 8; x++)
                {
                    Assert.That(incremental.GetDistance(x, y), Is.EqualTo(reference.GetDistance(x, y)), $"Mismatch at ({x},{y})");
                }
            }
        });
    }

    /// <summary>验证加权流场中心差分不指向阻挡墙格，且 OpenRegionsWeighted 仅变更进入代价时仍失效旧方向缓存。</summary>
    [Test]
    public void FlowFieldWorkspace_CenteredDiffShouldNotPointIntoWallAndInvalidateOnCostChange()
    {
        var wallGrid = new FlowFieldWorkspace(3, 3);
        wallGrid.ComputeWeighted(
            [new GridPoint(2, 2)],
            static (x, y) => !(x == 2 && y == 0),
            static (_, _) => 1);
        wallGrid.BakeDirections(useCenteredDifference: true);
        Assert.That(wallGrid.TryGetBakedDirection(1, 0, out var wx, out var wy), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(wx, Is.LessThanOrEqualTo(0f));
            Assert.That(wy, Is.GreaterThan(0f));
        });

        var leftCost = 5;
        int DynamicCost(int x, int y) => (x, y) switch
        {
            (0, 1) => leftCost,
            (1, 0) => 3,
            _ => 1,
        };

        var costGrid = new FlowFieldWorkspace(3, 3);
        ReadOnlySpan<GridPoint> fourGoals = [new(0, 1), new(1, 0), new(2, 1), new(1, 2)];
        costGrid.ComputeWeighted(fourGoals, static (_, _) => true, DynamicCost);
        costGrid.BakeDirections(useCenteredDifference: true);
        Assert.That(costGrid.HasBakedDirections, Is.True);

        leftCost = 4;
        var updated = costGrid.OpenRegionWeighted(new GridRect(0, 1, 1, 1), static (_, _) => true, DynamicCost);
        Assert.Multiple(() =>
        {
            Assert.That(updated, Is.Zero);
            Assert.That(costGrid.HasBakedDirections, Is.False);
        });
    }

    /// <summary>验证 GridVisibilityMask 的状态快照捕获与恢复可确定性往返并校验非法快照输入。</summary>
    [Test]
    public void GridVisibilityMask_CaptureAndRestoreState_Should_RoundTripDeterministicallyAndValidateInputs()
    {
        var source = new GridVisibilityMask(6, 5);
        source.MarkVisible(1, 1);
        source.BeginFrame();
        source.BeginFrame();
        source.MarkVisible(4, 3);

        var snapshot = source.CaptureState();
        // 后续修改原遮罩与快照副本不得反向破坏已捕获数据或目标遮罩。
        source.Reset();

        var restored = new GridVisibilityMask(6, 5);
        restored.RestoreState(snapshot);
        snapshot.Cells[0] = (byte)VisibilityCellState.Visible;

        Assert.Multiple(() =>
        {
            Assert.That(restored.GetState(0, 0), Is.EqualTo(VisibilityCellState.Unexplored));
            Assert.That(restored.GetState(1, 1), Is.EqualTo(VisibilityCellState.Explored));
            Assert.That(restored.GetState(4, 3), Is.EqualTo(VisibilityCellState.Visible));
        });

        restored.BeginFrame();
        Assert.Multiple(() =>
        {
            Assert.That(restored.GetState(4, 3), Is.EqualTo(VisibilityCellState.Explored));
            Assert.That(restored.GetState(1, 1), Is.EqualTo(VisibilityCellState.Explored));
            Assert.That(restored.GetState(0, 0), Is.EqualTo(VisibilityCellState.Unexplored));
        });

        var invalidBytes = new byte[30];
        invalidBytes[2] = 99;
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => restored.RestoreState(new GridVisibilityMaskState(6, 5, null!)));
            Assert.Throws<ArgumentException>(() => restored.RestoreState(new GridVisibilityMaskState(5, 5, new byte[25])));
            Assert.Throws<ArgumentException>(() => restored.RestoreState(new GridVisibilityMaskState(6, 5, new byte[10])));
            Assert.Throws<ArgumentOutOfRangeException>(() => restored.RestoreState(new GridVisibilityMaskState(6, 5, invalidBytes)));
            // 校验失败不得破坏既有状态。
            Assert.That(restored.GetState(4, 3), Is.EqualTo(VisibilityCellState.Explored));
        });
    }

    /// <summary>验证 UniformSpatialHashGrid.QueryRect 正确拦截非有限边界、处理倒置矩形并在极大范围下安全避免整数溢出与死循环。</summary>
    [Test]
    public void UniformSpatialHashGrid_QueryRect_Should_GuardNonFiniteInvertedAndExtremeBounds()
    {
        var grid = new UniformSpatialHashGrid<int>(cellSize: 4f);
        grid.Insert(1, 2f, 3f);
        grid.Insert(2, -10f, 5f);
        var hits = new List<int>();

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.QueryRect(float.NaN, 0f, 10f, 10f, hits));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.QueryRect(0f, float.NegativeInfinity, 10f, 10f, hits));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.QueryRect(0f, 0f, float.PositiveInfinity, 10f, hits));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.QueryRect(0f, 0f, 10f, float.NaN, hits));
            Assert.That(grid.QueryRect(10f, 0f, 5f, 10f, hits), Is.Zero);
            Assert.That(grid.QueryRect(0f, 10f, 10f, 5f, hits), Is.Zero);
            Assert.That(grid.QueryRect(1000f, 1000f, 2000f, 2000f, hits), Is.Zero);
        });

        var extremeFound = grid.QueryRect(-float.MaxValue, -float.MaxValue, float.MaxValue, float.MaxValue, hits);
        Assert.Multiple(() =>
        {
            Assert.That(extremeFound, Is.EqualTo(2));
            Assert.That(hits, Is.EquivalentTo((int[])[1, 2]));
        });
    }
}
