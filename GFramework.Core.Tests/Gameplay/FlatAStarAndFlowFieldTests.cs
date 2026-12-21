// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Gameplay.Grid;

namespace GFramework.Core.Tests.Gameplay;

/// <summary>
///     验证 <see cref="FlowFieldWorkspace" /> 增强能力与 <see cref="FlatAStarWorkspace" /> 的正确性与边界契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class FlatAStarAndFlowFieldTests
{
    /// <summary>验证 FlowFieldWorkspace 在指定活动边界时不会向边界外传播距离。</summary>
    [Test]
    public void FlowFieldWorkspace_ComputeWithActiveBounds_Should_ScopePropagation()
    {
        var workspace = new FlowFieldWorkspace(8, 8);
        var bounds = new GridRect(2, 2, 4, 4);

        workspace.Compute([new GridPoint(3, 3)], static (_, _) => true, bounds);

        Assert.Multiple(() =>
        {
            Assert.That(workspace.GetDistance(3, 3), Is.Zero);
            Assert.That(workspace.GetDistance(2, 2), Is.EqualTo(2));
            Assert.That(workspace.GetDistance(5, 5), Is.EqualTo(4));
            Assert.That(workspace.GetDistance(1, 3), Is.EqualTo(FlowFieldWorkspace.UnreachableDistance));
            Assert.That(workspace.GetDistance(6, 3), Is.EqualTo(FlowFieldWorkspace.UnreachableDistance));
        });
    }

    /// <summary>验证 ComputeWeighted 的 Dial 算法与暴力 Dijkstra 在多代价地形上的最优距离完全一致。</summary>
    [Test]
    public void FlowFieldWorkspace_ComputeWeighted_Should_MatchReferenceDijkstra()
    {
        const int width = 9;
        const int height = 7;
        var costs = new int[width, height];
        var blocked = new bool[width, height];
        var rng = new Random(42);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                costs[x, y] = rng.Next(1, 12);
                blocked[x, y] = (x == 4 && y is >= 1 and <= 4) || (x == 2 && y == 5);
            }
        }

        GridPoint[] goals = [new(0, 0), new(8, 6)];
        var workspace = new FlowFieldWorkspace(width, height);
        workspace.ComputeWeighted(
            goals,
            (x, y) => !blocked[x, y],
            (x, y) => costs[x, y],
            maxStepCost: 11);

        var expected = ComputeReferenceDijkstra(width, height, goals, blocked, costs);

        Assert.Multiple(() =>
        {
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    Assert.That(workspace.GetDistance(x, y), Is.EqualTo(expected[x, y]), $"Mismatch at ({x}, {y}).");
                }
            }
        });
    }

    /// <summary>验证 ComputeWeighted 在非法最大步进代价或非法回调返回值时抛出 ArgumentOutOfRangeException。</summary>
    [Test]
    public void FlowFieldWorkspace_ComputeWeighted_Should_ValidateCosts()
    {
        var workspace = new FlowFieldWorkspace(4, 4);
        GridPoint[] goals = [new(0, 0)];

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                workspace.ComputeWeighted(goals, static (_, _) => true, static (_, _) => 1, maxStepCost: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                workspace.ComputeWeighted(goals, static (_, _) => true, static (_, _) => 1, maxStepCost: int.MaxValue));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                workspace.ComputeWeighted(goals, static (_, _) => true, static (_, _) => 0, maxStepCost: 10));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                workspace.ComputeWeighted(goals, static (_, _) => true, static (_, _) => 11, maxStepCost: 10));
        });

        // 确认前次异常未污染 Dial 桶状态。
        workspace.ComputeWeighted(goals, static (_, _) => true, static (_, _) => 2, maxStepCost: 10);
        Assert.That(workspace.GetDistance(2, 1), Is.EqualTo(6));
    }

    /// <summary>验证 ComputeWeighted 在末格距离接近 Int32 上限时不会因候选松弛值溢出而误抛异常。</summary>
    [Test]
    public void FlowFieldWorkspace_ComputeWeighted_Should_NotOverflowAtMaxBoundaryDistance()
    {
        const int maxCost = 1_048_576;
        const int width = 2_048;
        var workspace = new FlowFieldWorkspace(width, 1);

        Assert.DoesNotThrow(() =>
            workspace.ComputeWeighted(
                [new GridPoint(0, 0)],
                static (_, _) => true,
                static (_, _) => maxCost,
                maxStepCost: maxCost));

        Assert.That(workspace.GetDistance(width - 1, 0), Is.EqualTo((width - 1) * maxCost));
    }

    /// <summary>验证双目标加权流场在反向松弛下选择进入代价更低的目标方向。</summary>
    [Test]
    public void FlowFieldWorkspace_ComputeWeighted_Should_SteerTowardLowerEntryCostGoal()
    {
        int[] entryCosts = [1, 1, 100];
        var workspace = new FlowFieldWorkspace(3, 1);
        workspace.ComputeWeighted(
            [new GridPoint(0, 0), new GridPoint(2, 0)],
            static (_, _) => true,
            (x, _) => entryCosts[x],
            maxStepCost: 100);

        var (dx, dy) = workspace.GetCellDirection(1, 0);
        workspace.BakeDirections();
        var hasBaked = workspace.TryGetBakedDirection(1, 0, out var bakedDx, out var bakedDy);

        Assert.Multiple(() =>
        {
            Assert.That(workspace.GetDistance(0, 0), Is.Zero);
            Assert.That(workspace.GetDistance(2, 0), Is.Zero);
            Assert.That(workspace.GetDistance(1, 0), Is.EqualTo(1));
            Assert.That((dx, dy), Is.EqualTo((-1f, 0f)));
            Assert.That(hasBaked, Is.True);
            Assert.That((bakedDx, bakedDy), Is.EqualTo((-1f, 0f)));
        });
    }

    /// <summary>验证 OpenRegions 在回调中途抛异常时不会保留过期的烘焙方向缓存。</summary>
    [Test]
    public void FlowFieldWorkspace_OpenRegions_WhenPredicateThrowsAfterUpdate_Should_InvalidateBakedDirections()
    {
        var blocked = new bool[4, 1];
        blocked[2, 0] = true;
        var workspace = new FlowFieldWorkspace(4, 1);
        workspace.Compute([new GridPoint(0, 0)], (x, y) => !blocked[x, y]);
        workspace.BakeDirections();

        blocked[2, 0] = false;
        var calls = 0;
        Assert.Throws<InvalidOperationException>(() =>
            workspace.OpenRegions(
                [new GridRect(2, 0, 1, 1)],
                (x, y) =>
                {
                    calls++;
                    if (calls > 1)
                    {
                        throw new InvalidOperationException("Simulated predicate failure.");
                    }

                    return !blocked[x, y];
                }));

        Assert.Multiple(() =>
        {
            Assert.That(workspace.HasBakedDirections, Is.False);
            Assert.That(workspace.TryGetBakedDirection(2, 0, out _, out _), Is.False);
        });
    }

    /// <summary>验证 OpenRegions 对多个重叠开放区域的批量增量松弛与全量重算完全一致。</summary>
    [Test]
    public void FlowFieldWorkspace_OpenRegions_Should_MatchFullRecomputeWithOverlap()
    {
        const int width = 8;
        const int height = 6;
        var blocked = new bool[width, height];
        for (var y = 0; y < height; y++)
        {
            blocked[3, y] = true;
            blocked[4, y] = true;
        }

        GridPoint[] goals = [new(0, 2)];
        var incremental = new FlowFieldWorkspace(width, height);
        incremental.Compute(goals, (x, y) => !blocked[x, y]);

        blocked[3, 1] = false;
        blocked[4, 1] = false;
        blocked[3, 2] = false;
        blocked[4, 2] = false;
        blocked[3, 4] = false;
        blocked[4, 4] = false;

        GridRect[] opened = [new(3, 1, 2, 2), new(3, 2, 2, 3)];
        var updated = incremental.OpenRegions(opened, (x, y) => !blocked[x, y]);

        var reference = new FlowFieldWorkspace(width, height);
        reference.Compute(goals, (x, y) => !blocked[x, y]);

        Assert.Multiple(() =>
        {
            Assert.That(updated, Is.GreaterThan(0));
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    Assert.That(incremental.GetDistance(x, y), Is.EqualTo(reference.GetDistance(x, y)));
                }
            }
        });
    }

    /// <summary>验证 BakeDirections 的缓存读写及在重算/有效增量更新时的自动失效行为。</summary>
    [Test]
    public void FlowFieldWorkspace_BakeDirections_Should_CacheAndInvalidate()
    {
        var blocked = new bool[5, 3];
        blocked[2, 1] = true;
        var workspace = new FlowFieldWorkspace(5, 3);
        workspace.Compute([new GridPoint(0, 1)], (x, y) => !blocked[x, y]);

        Assert.That(workspace.TryGetBakedDirection(1, 1, out _, out _), Is.False);

        workspace.BakeDirections();
        var hasBaked = workspace.TryGetBakedDirection(1, 1, out var dx, out var dy);

        Assert.Multiple(() =>
        {
            Assert.That(workspace.HasBakedDirections, Is.True);
            Assert.That(hasBaked, Is.True);
            Assert.That(dx, Is.EqualTo(-1f));
            Assert.That(dy, Is.EqualTo(0f));
        });

        blocked[2, 1] = false;
        var updated = workspace.OpenRegion(new GridRect(2, 1, 1, 1), (x, y) => !blocked[x, y]);
        Assert.Multiple(() =>
        {
            Assert.That(updated, Is.GreaterThan(0));
            Assert.That(workspace.HasBakedDirections, Is.False);
            Assert.That(workspace.TryGetBakedDirection(2, 1, out _, out _), Is.False);
        });

        workspace.BakeDirections();
        workspace.Compute([new GridPoint(4, 1)], static (_, _) => true);
        Assert.That(workspace.HasBakedDirections, Is.False);
    }

    /// <summary>验证 FlatAStarWorkspace 四方向最短路径长度与 BFS 完全一致。</summary>
    [Test]
    public void FlatAStarWorkspace_FourWay_Should_FindOptimalPathMatchingBfs()
    {
        const int width = 10;
        const int height = 8;
        var blocked = new bool[width, height];
        for (var y = 0; y < 6; y++)
        {
            blocked[4, y] = true;
        }

        blocked[4, 2] = false;
        for (var y = 2; y < height; y++)
        {
            blocked[7, y] = true;
        }

        var astar = new FlatAStarWorkspace(width, height);
        var path = new List<GridPoint>();
        var found = astar.TryFindPath(new GridPoint(1, 1), new GridPoint(9, 6), (x, y) => !blocked[x, y], path);

        var flow = new FlowFieldWorkspace(width, height);
        flow.Compute([new GridPoint(9, 6)], (x, y) => !blocked[x, y]);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            Assert.That(path[0], Is.EqualTo(new GridPoint(1, 1)));
            Assert.That(path[^1], Is.EqualTo(new GridPoint(9, 6)));
            Assert.That(path.Count - 1, Is.EqualTo(flow.GetDistance(1, 1)));
            Assert.That(astar.LastEvaluatedNodeCount, Is.GreaterThan(0));
        });
    }

    /// <summary>验证 FlatAStarWorkspace 八方向移动与防穿角开关行为。</summary>
    [Test]
    public void FlatAStarWorkspace_DiagonalAndCornerCutting_Should_RespectFlag()
    {
        var blocked = new bool[3, 3];
        blocked[1, 0] = true;
        blocked[0, 1] = true;
        var astar = new FlatAStarWorkspace(3, 3);
        var path = new List<GridPoint>();

        var blockedCorner = astar.TryFindPath(
            new GridPoint(0, 0),
            new GridPoint(1, 1),
            (x, y) => !blocked[x, y],
            path,
            allowDiagonal: true,
            preventCornerCutting: true);
        var blockedPath = path.ToArray();

        var allowedCorner = astar.TryFindPath(
            new GridPoint(0, 0),
            new GridPoint(1, 1),
            (x, y) => !blocked[x, y],
            path,
            allowDiagonal: true,
            preventCornerCutting: false);

        Assert.Multiple(() =>
        {
            Assert.That(blockedCorner, Is.False);
            Assert.That(blockedPath, Is.Empty);
            Assert.That(allowedCorner, Is.True);
            Assert.That(path, Is.EqualTo((GridPoint[])[new(0, 0), new(1, 1)]));
        });
    }

    /// <summary>验证 FlatAStarWorkspace 在加权地形上绕开高代价泥泞区。</summary>
    [Test]
    public void FlatAStarWorkspace_Weighted_Should_AvoidHighCostCells()
    {
        var astar = new FlatAStarWorkspace(5, 3);
        var path = new List<GridPoint>();
        var found = astar.TryFindPath(
            new GridPoint(0, 1),
            new GridPoint(4, 1),
            static (_, _) => true,
            path,
            getStepCost: static (x, y) => y == 1 && x is >= 1 and <= 3 ? 20 : 1);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            Assert.That(path.Exists(static p => p.Y == 1 && p.X is >= 1 and <= 3), Is.False);
            Assert.That(path[0], Is.EqualTo(new GridPoint(0, 1)));
            Assert.That(path[^1], Is.EqualTo(new GridPoint(4, 1)));
        });
    }

    /// <summary>验证起终点相同、不可达、越界、节点预算截断与活动边界裁剪。</summary>
    [Test]
    public void FlatAStarWorkspace_EdgeCases_Should_BehaveAccordingToContract()
    {
        var astar = new FlatAStarWorkspace(6, 6);
        var path = new List<GridPoint>();

        var samePoint = astar.TryFindPath(new GridPoint(2, 2), new GridPoint(2, 2), static (_, _) => true, path);
        var sameList = path.ToArray();

        var outOfBounds = astar.TryFindPath(new GridPoint(-1, 0), new GridPoint(2, 2), static (_, _) => true, path);
        var blockedStart = astar.TryFindPath(new GridPoint(0, 0), new GridPoint(2, 2), static (x, y) => !(x == 0 && y == 0), path);
        var blockedGoal = astar.TryFindPath(new GridPoint(0, 0), new GridPoint(2, 2), static (x, y) => !(x == 2 && y == 2), path);
        var budgetExceeded = astar.TryFindPath(new GridPoint(0, 0), new GridPoint(5, 5), static (_, _) => true, path, maxEvaluatedNodes: 2);
        var budgetEvaluated = astar.LastEvaluatedNodeCount;
        var clippedOut = astar.TryFindPath(
            new GridPoint(0, 0),
            new GridPoint(5, 5),
            static (_, _) => true,
            path,
            activeBounds: new GridRect(0, 0, 4, 4));

        Assert.Multiple(() =>
        {
            Assert.That(samePoint, Is.True);
            Assert.That(sameList, Is.EqualTo((GridPoint[])[new(2, 2)]));
            Assert.That(outOfBounds, Is.False);
            Assert.That(blockedStart, Is.False);
            Assert.That(blockedGoal, Is.False);
            Assert.That(budgetExceeded, Is.False);
            Assert.That(budgetEvaluated, Is.EqualTo(2));
            Assert.That(clippedOut, Is.False);
        });
    }

    /// <summary>验证 Span 重载在缓冲区过小、恰好容纳与重复搜索代际隔离下的行为。</summary>
    [Test]
    public void FlatAStarWorkspace_SpanOverloadAndGenerationIsolation_Should_WorkCleanly()
    {
        var astar = new FlatAStarWorkspace(6, 1);
        Span<GridPoint> tooSmall = stackalloc GridPoint[3];
        Span<GridPoint> exact = stackalloc GridPoint[6];

        var smallOk = astar.TryFindPath(new GridPoint(0, 0), new GridPoint(5, 0), static (_, _) => true, tooSmall, out var smallLen);
        var exactOk = astar.TryFindPath(new GridPoint(0, 0), new GridPoint(5, 0), static (_, _) => true, exact, out var exactLen);
        var exactFirst = exact[0];
        var exactLast = exact[5];
        var blockedAfter = astar.TryFindPath(new GridPoint(0, 0), new GridPoint(5, 0), static (x, _) => x != 3, exact, out var blockedLen);

        Assert.Multiple(() =>
        {
            Assert.That(smallOk, Is.False);
            Assert.That(smallLen, Is.Zero);
            Assert.That(exactOk, Is.True);
            Assert.That(exactLen, Is.EqualTo(6));
            Assert.That(exactFirst, Is.EqualTo(new GridPoint(0, 0)));
            Assert.That(exactLast, Is.EqualTo(new GridPoint(5, 0)));
            Assert.That(blockedAfter, Is.False);
            Assert.That(blockedLen, Is.Zero);
        });
    }

    /// <summary>验证 FlatAStarWorkspace 在 List 与 Span 重载下均拒绝小于 1 的步进代价倍率，且异常后可正常复用。</summary>
    [Test]
    public void FlatAStarWorkspace_InvalidStepCost_Should_ThrowAndAllowSubsequentSearch()
    {
        var astar = new FlatAStarWorkspace(4, 4);
        var path = new List<GridPoint>();
        var spanStorage = new GridPoint[16];

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                astar.TryFindPath(
                    new GridPoint(0, 0),
                    new GridPoint(2, 0),
                    static (_, _) => true,
                    path,
                    getStepCost: static (_, _) => 0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                astar.TryFindPath(
                    new GridPoint(0, 0),
                    new GridPoint(2, 0),
                    static (_, _) => true,
                    spanStorage.AsSpan(),
                    out _,
                    getStepCost: static (_, _) => -1));
        });

        var listOk = astar.TryFindPath(new GridPoint(0, 0), new GridPoint(2, 0), static (_, _) => true, path);
        var spanOk = astar.TryFindPath(new GridPoint(0, 0), new GridPoint(2, 0), static (_, _) => true, spanStorage, out var spanLen);

        Assert.Multiple(() =>
        {
            Assert.That(listOk, Is.True);
            Assert.That(path.Count, Is.EqualTo(3));
            Assert.That(spanOk, Is.True);
            Assert.That(spanLen, Is.EqualTo(3));
        });
    }

    private static int[,] ComputeReferenceDijkstra(
        int width,
        int height,
        GridPoint[] goals,
        bool[,] blocked,
        int[,] costs)
    {
        var dist = new int[width, height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                dist[x, y] = FlowFieldWorkspace.UnreachableDistance;
            }
        }

        var pq = new PriorityQueue<GridPoint, int>();
        foreach (var goal in goals)
        {
            if (blocked[goal.X, goal.Y])
            {
                continue;
            }

            dist[goal.X, goal.Y] = 0;
            pq.Enqueue(goal, 0);
        }

        ReadOnlySpan<int> dx = [1, -1, 0, 0];
        ReadOnlySpan<int> dy = [0, 0, 1, -1];
        while (pq.TryDequeue(out var current, out var currentDist))
        {
            if (currentDist > dist[current.X, current.Y])
            {
                continue;
            }

            for (var i = 0; i < 4; i++)
            {
                var nx = current.X + dx[i];
                var ny = current.Y + dy[i];
                if ((uint)nx >= width || (uint)ny >= height || blocked[nx, ny])
                {
                    continue;
                }

                // 反向松弛边 (neighbor -> current)，累计从邻格前往目标需支付的 current 格进入代价。
                var nextDist = currentDist + costs[current.X, current.Y];
                if (nextDist < dist[nx, ny])
                {
                    dist[nx, ny] = nextDist;
                    pq.Enqueue(new GridPoint(nx, ny), nextDist);
                }
            }
        }

        return dist;
    }
}
