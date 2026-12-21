// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Globalization;
using GFramework.Gameplay.Grid;

namespace GFramework.Core.Tests.Gameplay;

/// <summary>
///     验证 <see cref="HierarchicalGridPathfinder" />（HPA* 分层寻路器）的功能正确性、
///     增量重建一致性、并发无锁只读查询与 512×512 大规模对比基准。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class HierarchicalGridPathfinderTests
{
    /// <summary>验证构造函数参数校验拒绝非法宽高、簇边长与入口宽度。</summary>
    [Test]
    public void Constructor_InvalidParameters_Should_ThrowArgumentOutOfRangeException()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HierarchicalGridPathfinder(0, 16));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HierarchicalGridPathfinder(16, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HierarchicalGridPathfinder(16, 16, clusterSize: 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HierarchicalGridPathfinder(16, 16, clusterSize: 129));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HierarchicalGridPathfinder(16, 16, maxEntranceWidth: 0));
        });
    }

    /// <summary>验证未调用 Build 前执行查询抛出 InvalidOperationException，工作区尺寸不匹配抛出 ArgumentException。</summary>
    [Test]
    public void Query_BeforeBuildOrWithMismatchedWorkspace_Should_Throw()
    {
        var pathfinder = new HierarchicalGridPathfinder(16, 16, clusterSize: 8);
        var workspace = pathfinder.CreateQueryWorkspace();
        var otherWorkspace = new HierarchicalGridPathfinder(24, 16, clusterSize: 8).CreateQueryWorkspace();
        var path = new List<GridPoint>();

        Assert.That(pathfinder.GraphVersion, Is.Zero);
        Assert.That(pathfinder.AbstractNodeCount, Is.Zero);
        Assert.That(pathfinder.DirtyClusterCount, Is.EqualTo(4));
        Assert.Throws<InvalidOperationException>(() =>
            pathfinder.TryFindPath(new GridPoint(0, 0), new GridPoint(15, 15), workspace, path));
        Assert.Throws<InvalidOperationException>(() =>
            pathfinder.TryFindAbstractPath(new GridPoint(0, 0), new GridPoint(15, 15), workspace, path));

        pathfinder.Build();
        Assert.Throws<ArgumentException>(() =>
            pathfinder.TryFindPath(new GridPoint(0, 0), new GridPoint(15, 15), otherWorkspace, path));
    }

    /// <summary>验证基础走廊迷宫与非整除尺寸网格的路径合法性及与 FlatAStarWorkspace 最优性一致。</summary>
    [Test]
    public void TryFindPath_CorridorAndNonMultipleSize_Should_ProduceValidOptimalPath()
    {
        const int width = 37;
        const int height = 25;
        var costs = new byte[width * height];
        Array.Fill(costs, (byte)1);

        for (var y = 0; y < 20; y++)
        {
            costs[(y * width) + 12] = 0;
        }

        costs[(10 * width) + 12] = 1;
        for (var y = 5; y < height; y++)
        {
            costs[(y * width) + 25] = 0;
        }

        costs[(18 * width) + 25] = 1;

        var hpa = new HierarchicalGridPathfinder(width, height, clusterSize: 10, maxEntranceWidth: 4);
        hpa.LoadCosts(costs);
        hpa.Build();
        var ws = hpa.CreateQueryWorkspace();
        var hpaPath = new List<GridPoint>();

        var start = new GridPoint(1, 1);
        var goal = new GridPoint(35, 23);
        var found = hpa.TryFindPath(start, goal, ws, hpaPath);

        var astar = new FlatAStarWorkspace(width, height);
        var astarPath = new List<GridPoint>();
        var astarFound = astar.TryFindPath(
            start,
            goal,
            (x, y) => costs[(y * width) + x] > 0,
            astarPath,
            allowDiagonal: false,
            getStepCost: (x, y) => costs[(y * width) + x]);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            Assert.That(astarFound, Is.True);
            Assert.That(hpa.ClusterColumns, Is.EqualTo(4));
            Assert.That(hpa.ClusterRows, Is.EqualTo(3));
            Assert.That(hpa.GraphVersion, Is.EqualTo(1));
            Assert.That(hpa.DirtyClusterCount, Is.Zero);
            AssertValidPath(hpaPath, start, goal, costs, width, height);
            Assert.That(ComputePathCost(hpaPath, costs, width), Is.EqualTo(ComputePathCost(astarPath, costs, width)));
        });
    }

    /// <summary>验证起终点相同、越界、阻挡、不可达、抽象节点预算截断及 Span 容量不足契约。</summary>
    [Test]
    public void TryFindPath_EdgeCasesAndSpanCapacity_Should_MatchContract()
    {
        var hpa = new HierarchicalGridPathfinder(16, 8, clusterSize: 8, maxEntranceWidth: 4);
        for (var y = 0; y < 8; y++)
        {
            hpa.SetCellCost(7, y, 0);
        }

        hpa.SetCellCost(2, 2, 0);
        hpa.Build();
        var ws = hpa.CreateQueryWorkspace();
        var path = new List<GridPoint> { new(9, 9) };
        Span<GridPoint> emptySpan = [];
        Span<GridPoint> tooSmallSpan = stackalloc GridPoint[2];
        Span<GridPoint> exactSpan = stackalloc GridPoint[14];

        var sameOk = hpa.TryFindPath(new GridPoint(1, 1), new GridPoint(1, 1), ws, path);
        var sameList = path.ToArray();
        var sameEmptySpan = hpa.TryFindPath(new GridPoint(1, 1), new GridPoint(1, 1), ws, emptySpan, out var emptyLen);

        var outOfBounds = hpa.TryFindPath(new GridPoint(-1, 0), new GridPoint(1, 1), ws, path);
        var blockedStart = hpa.TryFindPath(new GridPoint(2, 2), new GridPoint(1, 1), ws, path);
        var blockedGoal = hpa.TryFindPath(new GridPoint(1, 1), new GridPoint(2, 2), ws, path);
        var unreachable = hpa.TryFindPath(new GridPoint(1, 1), new GridPoint(14, 1), ws, path);

        // 打开一处通道后验证 Span 与预算截断。
        hpa.SetCellCost(7, 3, 1);
        var rebuilt = hpa.RebuildDirtyClusters();
        var spanSmallOk = hpa.TryFindPath(new GridPoint(1, 3), new GridPoint(14, 3), ws, tooSmallSpan, out var smallLen);
        var spanExactOk = hpa.TryFindPath(new GridPoint(1, 3), new GridPoint(14, 3), ws, exactSpan, out var exactLen);
        var budgetFailed = hpa.TryFindPath(
            new GridPoint(1, 3),
            new GridPoint(14, 3),
            ws,
            path,
            maxAbstractNodes: 1);

        Assert.Multiple(() =>
        {
            Assert.That(sameOk, Is.True);
            Assert.That(sameList, Is.EqualTo((GridPoint[])[new(1, 1)]));
            Assert.That(sameEmptySpan, Is.False);
            Assert.That(emptyLen, Is.Zero);
            Assert.That(outOfBounds, Is.False);
            Assert.That(blockedStart, Is.False);
            Assert.That(blockedGoal, Is.False);
            Assert.That(unreachable, Is.False);
            Assert.That(rebuilt, Is.EqualTo(2));
            Assert.That(spanSmallOk, Is.False);
            Assert.That(smallLen, Is.Zero);
            Assert.That(spanExactOk, Is.True);
            Assert.That(exactLen, Is.EqualTo(14));
            Assert.That(budgetFailed, Is.False);
            Assert.That(path, Is.Empty);
            Assert.That(ws.LastEvaluatedAbstractNodeCount, Is.EqualTo(1));
        });
    }

    /// <summary>验证同簇内被隔断的 U 形墙能够正确绕出本簇至相邻簇再折返目标点。</summary>
    [Test]
    public void TryFindPath_SameClusterUShapedWall_Should_DetourThroughNeighborCluster()
    {
        const int width = 16;
        const int height = 8;
        var costs = new byte[width * height];
        Array.Fill(costs, (byte)1);

        // 水平隔墙完整截断左侧簇（x=0..7），仅允许经右侧簇（x>=8）绕行。
        for (var x = 0; x < 8; x++)
        {
            costs[(3 * width) + x] = 0;
        }

        var hpa = new HierarchicalGridPathfinder(width, height, clusterSize: 8, maxEntranceWidth: 4);
        hpa.LoadCosts(costs);
        hpa.Build();
        var ws = hpa.CreateQueryWorkspace();
        var path = new List<GridPoint>();

        var start = new GridPoint(2, 1);
        var goal = new GridPoint(2, 6);
        var found = hpa.TryFindPath(start, goal, ws, path);

        var astar = new FlatAStarWorkspace(width, height);
        var astarPath = new List<GridPoint>();
        var astarFound = astar.TryFindPath(start, goal, (x, y) => costs[(y * width) + x] > 0, astarPath);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            Assert.That(astarFound, Is.True);
            Assert.That(path.Exists(static p => p.X >= 8), Is.True, "Expected path to detour outside the starting cluster.");
            AssertValidPath(path, start, goal, costs, width, height);
            Assert.That(ComputePathCost(path, costs, width), Is.EqualTo(ComputePathCost(astarPath, costs, width)));
        });
    }

    /// <summary>验证加权地形下 HPA* 选择低代价道路绕开高代价泥地。</summary>
    [Test]
    public void TryFindPath_WeightedTerrain_Should_PreferLowCostRoadOverMud()
    {
        const int width = 24;
        const int height = 12;
        var costs = new byte[width * height];
        Array.Fill(costs, (byte)20);

        // 铺设顶部低代价绕行道路（代价 1）。
        for (var x = 0; x < width; x++)
        {
            costs[(1 * width) + x] = 1;
        }

        for (var y = 1; y <= 6; y++)
        {
            costs[(y * width) + 2] = 1;
            costs[(y * width) + 21] = 1;
        }

        var hpa = new HierarchicalGridPathfinder(width, height, clusterSize: 8, maxEntranceWidth: 4);
        hpa.LoadCosts(costs);
        hpa.Build();
        var ws = hpa.CreateQueryWorkspace();
        var path = new List<GridPoint>();

        var start = new GridPoint(2, 6);
        var goal = new GridPoint(21, 6);
        var found = hpa.TryFindPath(start, goal, ws, path);

        var astar = new FlatAStarWorkspace(width, height);
        var astarPath = new List<GridPoint>();
        astar.TryFindPath(
            start,
            goal,
            static (_, _) => true,
            astarPath,
            allowDiagonal: false,
            getStepCost: (x, y) => costs[(y * width) + x]);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            AssertValidPath(path, start, goal, costs, width, height);
            Assert.That(path.Exists(static p => p.Y == 1), Is.True);
            Assert.That(ComputePathCost(path, costs, width), Is.EqualTo(ComputePathCost(astarPath, costs, width)));
        });
    }

    /// <summary>验证动态编辑、边界双侧标脏、幂等写入跳过与增量重建同全量 Build 结果一致。</summary>
    [Test]
    public void RebuildDirtyClusters_Should_MatchFullBuildAndTrackBoundaryDirtiness()
    {
        const int width = 32;
        const int height = 32;
        var incremental = new HierarchicalGridPathfinder(width, height, clusterSize: 8, maxEntranceWidth: 4);
        incremental.LoadPassability(
            static (x, y) => !(x == 15 && y is >= 0 and <= 20),
            static (x, y) => ((x + y) & 3) == 0 ? (byte)3 : (byte)1);
        incremental.Build();

        var initialVersion = incremental.GraphVersion;
        Assert.That(incremental.RebuildDirtyClusters(), Is.Zero);
        Assert.That(incremental.GraphVersion, Is.EqualTo(initialVersion));

        // 写入相同代价不应标脏。
        var existingCost = incremental.GetCellCost(5, 5);
        incremental.SetCellCost(5, 5, existingCost);
        Assert.That(incremental.DirtyClusterCount, Is.Zero);

        // 修改簇边界格 (7, 4) 应同时标脏 (0,0) 与 (1,0) 两个簇。
        incremental.SetCellCost(7, 4, 0);
        Assert.That(incremental.DirtyClusterCount, Is.EqualTo(2));

        // 打开 (15, 6) 通道并封堵 (15, 25)，再执行增量重建。
        incremental.SetCellCost(15, 6, 1);
        incremental.SetCellCost(15, 25, 0);
        var dirtyBefore = incremental.DirtyClusterCount;
        var rebuilt = incremental.RebuildDirtyClusters();
        Assert.That(rebuilt, Is.EqualTo(dirtyBefore));
        Assert.That(incremental.DirtyClusterCount, Is.Zero);
        Assert.That(incremental.GraphVersion, Is.EqualTo(initialVersion + 1));

        // 构建全新全量参考实例并比对多组查询。
        AssertIncrementalMatchesFullBuild(incremental, width, height);
    }

    private static void AssertIncrementalMatchesFullBuild(HierarchicalGridPathfinder incremental, int width, int height)
    {
        var full = new HierarchicalGridPathfinder(width, height, clusterSize: 8, maxEntranceWidth: 4);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                full.SetCellCost(x, y, incremental.GetCellCost(x, y));
            }
        }

        full.Build();
        var incWs = incremental.CreateQueryWorkspace();
        var fullWs = full.CreateQueryWorkspace();
        var incPath = new List<GridPoint>();
        var fullPath = new List<GridPoint>();
        var liveCosts = ExtractCosts(incremental);

        (GridPoint Start, GridPoint Goal)[] queries =
        [
            (new(1, 2), new(30, 2)),
            (new(2, 10), new(28, 28)),
            (new(6, 4), new(9, 4)),
            (new(0, 31), new(31, 0)),
        ];

        Assert.Multiple(() =>
        {
            Assert.That(incremental.AbstractNodeCount, Is.EqualTo(full.AbstractNodeCount));
            foreach (var (s, g) in queries)
            {
                var okInc = incremental.TryFindPath(s, g, incWs, incPath);
                var okFull = full.TryFindPath(s, g, fullWs, fullPath);
                Assert.That(okInc, Is.EqualTo(okFull));
                if (okInc)
                {
                    AssertValidPath(incPath, s, g, liveCosts, width, height);
                    Assert.That(ComputePathCost(incPath, liveCosts, width), Is.EqualTo(ComputePathCost(fullPath, liveCosts, width)));
                }
            }
        });
    }

    /// <summary>验证 TryFindAbstractPath 输出起点、簇入口航点与终点且无相邻重复坐标。</summary>
    [Test]
    public void TryFindAbstractPath_Should_ReturnStartPortalsAndGoalWithoutAdjacentDuplicates()
    {
        var hpa = new HierarchicalGridPathfinder(48, 16, clusterSize: 16, maxEntranceWidth: 8);
        hpa.Build();
        var ws = hpa.CreateQueryWorkspace();
        var waypoints = new List<GridPoint>();

        var start = new GridPoint(2, 4);
        var goal = new GridPoint(45, 11);
        var found = hpa.TryFindAbstractPath(start, goal, ws, waypoints);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            Assert.That(waypoints.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(waypoints[0], Is.EqualTo(start));
            Assert.That(waypoints[^1], Is.EqualTo(goal));
            for (var i = 1; i < waypoints.Count; i++)
            {
                Assert.That(waypoints[i], Is.Not.EqualTo(waypoints[i - 1]));
            }
        });
    }

    /// <summary>验证多线程各自持有独立工作区并发只读查询结果一致且无竞态。</summary>
    [Test]
    public void TryFindPath_ConcurrentReadOnlyQueries_Should_MatchSingleThreadedBaseline()
    {
        const int width = 96;
        const int height = 96;
        var costs = GenerateDeterministicWeightedMap(width, height, seed: 1337);
        var hpa = new HierarchicalGridPathfinder(width, height, clusterSize: 16, maxEntranceWidth: 8);
        hpa.LoadCosts(costs);
        hpa.Build();

        (GridPoint Start, GridPoint Goal)[] queries =
        [
            (new(1, 1), new(94, 94)),
            (new(94, 1), new(1, 94)),
            (new(5, 50), new(90, 48)),
            (new(48, 5), new(50, 90)),
        ];

        var baselineWs = hpa.CreateQueryWorkspace();
        var expectedCosts = new int[queries.Length];
        var baselinePath = new List<GridPoint>();
        for (var i = 0; i < queries.Length; i++)
        {
            var ok = hpa.TryFindPath(queries[i].Start, queries[i].Goal, baselineWs, baselinePath);
            expectedCosts[i] = ok ? ComputePathCost(baselinePath, costs, width) : -1;
        }

        var mismatches = 0;
        Parallel.For(0, 8, worker =>
        {
            var localWs = hpa.CreateQueryWorkspace();
            var localPath = new List<GridPoint>(256);
            for (var iter = 0; iter < 15; iter++)
            {
                var qIdx = (worker + iter) % queries.Length;
                var (s, g) = queries[qIdx];
                var ok = hpa.TryFindPath(s, g, localWs, localPath);
                var cost = ok ? ComputePathCost(localPath, costs, width) : -1;
                if (cost != expectedCosts[qIdx])
                {
                    Interlocked.Increment(ref mismatches);
                }
            }
        });

        Assert.That(mismatches, Is.Zero);
    }

    /// <summary>验证 LoadPassability 回调中途抛异常后所有簇均已标脏，且后续 RebuildDirtyClusters 全量重建。</summary>
    [Test]
    public void LoadPassability_WhenCallbackThrowsMidway_Should_MarkAllClustersDirty()
    {
        var hpa = new HierarchicalGridPathfinder(16, 16, clusterSize: 8);
        hpa.Build();
        Assert.That(hpa.DirtyClusterCount, Is.Zero);

        var calls = 0;
        Assert.Throws<InvalidOperationException>(() =>
            hpa.LoadPassability((x, y) =>
            {
                calls++;
                if (calls == 10)
                {
                    throw new InvalidOperationException("Simulated callback failure.");
                }

                return (x + y) % 2 == 0;
            }));

        Assert.That(hpa.DirtyClusterCount, Is.EqualTo(hpa.ClusterColumns * hpa.ClusterRows));
        var rebuilt = hpa.RebuildDirtyClusters();
        Assert.That(rebuilt, Is.EqualTo(hpa.ClusterColumns * hpa.ClusterRows));
        Assert.That(hpa.DirtyClusterCount, Is.Zero);
    }

    /// <summary>验证 maxEntranceWidth 为 int.MaxValue 时不会发生整数溢出并能正常建图寻路。</summary>
    [Test]
    public void BuildAndQuery_WithIntMaxEntranceWidth_Should_SucceedWithoutOverflow()
    {
        var hpa = new HierarchicalGridPathfinder(8, 8, clusterSize: 4, maxEntranceWidth: int.MaxValue);
        hpa.Build();
        var ws = hpa.CreateQueryWorkspace();
        var path = new List<GridPoint>();

        var found = hpa.TryFindPath(new GridPoint(0, 0), new GridPoint(7, 7), ws, path);
        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            AssertValidPath(path, new GridPoint(0, 0), new GridPoint(7, 7), ExtractCosts(hpa), 8, 8);
        });
    }

    /// <summary>验证 LoadCosts、LoadPassability 及全部查询重载的非法参数拒绝契约。</summary>
    [Test]
    public void PublicApi_InvalidArguments_Should_ThrowExpectedExceptions()
    {
        var hpa = new HierarchicalGridPathfinder(8, 8, clusterSize: 4);
        hpa.Build();
        var ws = hpa.CreateQueryWorkspace();
        var wrongSizeWs = new HierarchicalGridPathfinder(12, 8, clusterSize: 4).CreateQueryWorkspace();
        var wrongClusterWs = new HierarchicalGridPathfinder(8, 8, clusterSize: 8).CreateQueryWorkspace();
        var path = new List<GridPoint>();
        var spanBuf = new GridPoint[16];
        var start = new GridPoint(0, 0);
        var goal = new GridPoint(7, 7);

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => hpa.LoadCosts([]));
            Assert.Throws<ArgumentException>(() => hpa.LoadCosts(new byte[63]));
            Assert.Throws<ArgumentException>(() => hpa.LoadCosts(new byte[65]));
            Assert.Throws<ArgumentNullException>(() => hpa.LoadPassability(null!));

            Assert.Throws<ArgumentNullException>(() => hpa.TryFindPath(start, goal, null!, path));
            Assert.Throws<ArgumentNullException>(() => hpa.TryFindPath(start, goal, ws, null!));
            Assert.Throws<ArgumentOutOfRangeException>(() => hpa.TryFindPath(start, goal, ws, path, maxAbstractNodes: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => hpa.TryFindPath(start, goal, ws, path, maxAbstractNodes: -1));
            Assert.Throws<ArgumentException>(() => hpa.TryFindPath(start, goal, wrongSizeWs, path));
            Assert.Throws<ArgumentException>(() => hpa.TryFindPath(start, goal, wrongClusterWs, path));

            Assert.Throws<ArgumentNullException>(() => hpa.TryFindPath(start, goal, null!, spanBuf, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => hpa.TryFindPath(start, goal, ws, spanBuf, out _, maxAbstractNodes: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => hpa.TryFindPath(start, goal, ws, spanBuf, out _, maxAbstractNodes: -1));
            Assert.Throws<ArgumentException>(() => hpa.TryFindPath(start, goal, wrongSizeWs, spanBuf, out _));
            Assert.Throws<ArgumentException>(() => hpa.TryFindPath(start, goal, wrongClusterWs, spanBuf, out _));

            Assert.Throws<ArgumentNullException>(() => hpa.TryFindAbstractPath(start, goal, null!, path));
            Assert.Throws<ArgumentNullException>(() => hpa.TryFindAbstractPath(start, goal, ws, null!));
            Assert.Throws<ArgumentOutOfRangeException>(() => hpa.TryFindAbstractPath(start, goal, ws, path, maxAbstractNodes: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => hpa.TryFindAbstractPath(start, goal, ws, path, maxAbstractNodes: -1));
            Assert.Throws<ArgumentException>(() => hpa.TryFindAbstractPath(start, goal, wrongSizeWs, path));
            Assert.Throws<ArgumentException>(() => hpa.TryFindAbstractPath(start, goal, wrongClusterWs, path));
        });
    }

    /// <summary>在 512×512 障碍加权图上对比 HPA* 与 FlatAStarWorkspace 的合法性、代价偏差与耗时。</summary>
    [Test]
    public void Benchmark512x512_AgainstFlatAStar_Should_ProduceValidPathsAndReportMetrics()
    {
        const int size = 512;
        var costs = GenerateDeterministicWeightedMap(size, size, seed: 202604);
        var hpa = new HierarchicalGridPathfinder(size, size, clusterSize: 32, maxEntranceWidth: 16);
        hpa.LoadCosts(costs);

        var buildSw = Stopwatch.StartNew();
        hpa.Build();
        buildSw.Stop();

        var hpaWs = hpa.CreateQueryWorkspace();
        var astar = new FlatAStarWorkspace(size, size);
        var hpaPath = new List<GridPoint>(1024);
        var astarPath = new List<GridPoint>(1024);

        var queries = CreatePassableLongDistanceQueries(costs, size, count: 16, seed: 9001);
        Assert.That(queries.Count, Is.EqualTo(16));

        // 预热 JIT 与工作区缓冲。
        hpa.TryFindPath(queries[0].Start, queries[0].Goal, hpaWs, hpaPath);
        astar.TryFindPath(
            queries[0].Start,
            queries[0].Goal,
            (x, y) => costs[(y * size) + x] > 0,
            astarPath,
            allowDiagonal: false,
            getStepCost: (x, y) => costs[(y * size) + x]);

        var (hpaTicks, astarTicks, compared, avgRatio, maxRatio) = Compare512Queries(
            hpa,
            hpaWs,
            astar,
            costs,
            size,
            queries,
            hpaPath,
            astarPath);

        var tickToMs = 1000.0 / Stopwatch.Frequency;
        var hpaAvgMs = (hpaTicks * tickToMs) / queries.Count;
        var astarAvgMs = (astarTicks * tickToMs) / queries.Count;
        var speedup = hpaAvgMs > 0 ? astarAvgMs / hpaAvgMs : double.PositiveInfinity;

        TestContext.Out.WriteLine(
            string.Create(
                CultureInfo.InvariantCulture,
                $"[512x512 HPA* vs FlatAStar] Nodes={hpa.AbstractNodeCount}, Build={buildSw.Elapsed.TotalMilliseconds:F2} ms, " +
                $"HPA*_Avg={hpaAvgMs:F3} ms, FlatAStar_Avg={astarAvgMs:F3} ms, Speedup={speedup:F2}x, " +
                $"Compared={compared}/{queries.Count}, AvgCostRatio={avgRatio:F4}, MaxCostRatio={maxRatio:F4}"));

        Assert.That(compared, Is.GreaterThan(0));
    }

    private static (long HpaTicks, long AStarTicks, int Compared, double AvgRatio, double MaxRatio) Compare512Queries(
        HierarchicalGridPathfinder hpa,
        HierarchicalPathQueryWorkspace hpaWs,
        FlatAStarWorkspace astar,
        byte[] costs,
        int size,
        List<(GridPoint Start, GridPoint Goal)> queries,
        List<GridPoint> hpaPath,
        List<GridPoint> astarPath)
    {
        long hpaTicks = 0;
        long astarTicks = 0;
        var compared = 0;
        var maxRatio = 1.0;
        var sumRatio = 0.0;

        foreach (var (start, goal) in queries)
        {
            var sw = Stopwatch.StartNew();
            var hpaOk = hpa.TryFindPath(start, goal, hpaWs, hpaPath);
            sw.Stop();
            hpaTicks += sw.ElapsedTicks;

            sw.Restart();
            var astarOk = astar.TryFindPath(
                start,
                goal,
                (x, y) => costs[(y * size) + x] > 0,
                astarPath,
                allowDiagonal: false,
                getStepCost: (x, y) => costs[(y * size) + x]);
            sw.Stop();
            astarTicks += sw.ElapsedTicks;

            Assert.That(hpaOk, Is.EqualTo(astarOk), $"Reachability mismatch for {start} -> {goal}.");
            if (!hpaOk)
            {
                continue;
            }

            AssertValidPath(hpaPath, start, goal, costs, size, size);
            var hpaCost = ComputePathCost(hpaPath, costs, size);
            var astarCost = ComputePathCost(astarPath, costs, size);
            var ratio = (double)hpaCost / astarCost;
            maxRatio = Math.Max(maxRatio, ratio);
            sumRatio += ratio;
            compared++;
        }

        var avgRatio = compared > 0 ? sumRatio / compared : 1.0;
        return (hpaTicks, astarTicks, compared, avgRatio, maxRatio);
    }

    private static byte[] ExtractCosts(HierarchicalGridPathfinder hpa)
    {
        var costs = new byte[hpa.Width * hpa.Height];
        for (var y = 0; y < hpa.Height; y++)
        {
            for (var x = 0; x < hpa.Width; x++)
            {
                costs[(y * hpa.Width) + x] = hpa.GetCellCost(x, y);
            }
        }

        return costs;
    }

    private static void AssertValidPath(
        List<GridPoint> path,
        GridPoint start,
        GridPoint goal,
        byte[] costs,
        int width,
        int height)
    {
        Assert.That(path, Is.Not.Empty);
        Assert.That(path[0], Is.EqualTo(start));
        Assert.That(path[^1], Is.EqualTo(goal));

        for (var i = 0; i < path.Count; i++)
        {
            var p = path[i];
            Assert.That((uint)p.X, Is.LessThan((uint)width));
            Assert.That((uint)p.Y, Is.LessThan((uint)height));
            Assert.That(costs[(p.Y * width) + p.X], Is.GreaterThan(0), $"Blocked cell at {p}.");
            if (i > 0)
            {
                Assert.That(path[i - 1].ManhattanTo(p), Is.EqualTo(1), $"Discontinuous step {path[i - 1]} -> {p}.");
            }
        }
    }

    private static int ComputePathCost(List<GridPoint> path, byte[] costs, int width)
    {
        var total = 0;
        for (var i = 1; i < path.Count; i++)
        {
            total += costs[(path[i].Y * width) + path[i].X];
        }

        return total;
    }

    private static byte[] GenerateDeterministicWeightedMap(int width, int height, int seed)
    {
        var rng = new Random(seed);
        var costs = new byte[width * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var roll = rng.Next(100);
                costs[(y * width) + x] = roll switch
                {
                    < 18 => 0,
                    < 28 => 6,
                    < 45 => 3,
                    _ => 1,
                };
            }
        }

        // 刻画若干主干走廊保证远距离连通且保留丰富绕行障碍结构。
        for (var y = 24; y < height; y += 64)
        {
            for (var x = 0; x < width; x++)
            {
                costs[(y * width) + x] = 1;
            }
        }

        for (var x = 24; x < width; x += 64)
        {
            for (var y = 0; y < height; y++)
            {
                costs[(y * width) + x] = 1;
            }
        }

        return costs;
    }

    private static List<(GridPoint Start, GridPoint Goal)> CreatePassableLongDistanceQueries(
        byte[] costs,
        int size,
        int count,
        int seed)
    {
        var rng = new Random(seed);
        var result = new List<(GridPoint, GridPoint)>(count);
        while (result.Count < count)
        {
            var sx = rng.Next(0, size / 3);
            var sy = rng.Next(0, size);
            var gx = rng.Next((size * 2) / 3, size);
            var gy = rng.Next(0, size);
            if (costs[(sy * size) + sx] == 0 || costs[(gy * size) + gx] == 0)
            {
                continue;
            }

            result.Add((new GridPoint(sx, sy), new GridPoint(gx, gy)));
        }

        return result;
    }
}
