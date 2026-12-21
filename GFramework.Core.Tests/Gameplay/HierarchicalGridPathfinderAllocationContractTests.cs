// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Gameplay.Grid;

namespace GFramework.Core.Tests.Gameplay;

/// <summary>
///     验证 <see cref="HierarchicalGridPathfinder" /> 在预热后稳态查询热路径中的零托管堆分配契约。
/// </summary>
[TestFixture]
[Category("PerformanceContract")]
[NonParallelizable]
public sealed class HierarchicalGridPathfinderAllocationContractTests
{
    /// <summary>
    ///     验证 TryFindPath（List 与 Span 重载）及 TryFindAbstractPath 在预热后连续执行不产生托管堆分配。
    /// </summary>
    [Test]
    public void HierarchicalGridPathfinder_SteadyStateQueries_Should_AllocateZeroBytes()
    {
        const int size = 64;
        var hpa = new HierarchicalGridPathfinder(size, size, clusterSize: 16, maxEntranceWidth: 8);
        hpa.LoadPassability(
            static (x, y) => !((x == 23 && y is >= 4 and <= 40) || (x == 41 && y is >= 20 and <= 58)),
            static (x, y) => ((x + y) & 7) == 0 ? (byte)4 : (byte)1);
        hpa.Build();

        var workspace = hpa.CreateQueryWorkspace();
        var path = new List<GridPoint>(256);
        var portals = new List<GridPoint>(64);
        Span<GridPoint> buffer = stackalloc GridPoint[256];
        var start = new GridPoint(1, 2);
        var goal = new GridPoint(62, 60);

        for (var i = 0; i < 4; i++)
        {
            hpa.TryFindPath(start, goal, workspace, path);
            hpa.TryFindPath(start, goal, workspace, buffer, out _);
            hpa.TryFindAbstractPath(start, goal, workspace, portals);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 50; i++)
        {
            var listOk = hpa.TryFindPath(start, goal, workspace, path);
            var spanOk = hpa.TryFindPath(start, goal, workspace, buffer, out var written);
            var absOk = hpa.TryFindAbstractPath(start, goal, workspace, portals);
            if (!listOk || !spanOk || written == 0 || !absOk)
            {
                Assert.Fail("Expected steady-state hierarchical pathfinding queries to succeed.");
            }
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero, "HierarchicalGridPathfinder steady-state queries must allocate 0 bytes.");
    }
}
