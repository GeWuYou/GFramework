// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Gameplay.Grid;

namespace GFramework.Core.Tests.Gameplay;

/// <summary>
///     验证 <see cref="FlowFieldWorkspace" /> 与 <see cref="FlatAStarWorkspace" /> 在稳态热路径中的零托管堆分配契约。
/// </summary>
[TestFixture]
[Category("PerformanceContract")]
[NonParallelizable]
public sealed class FlatAStarAndFlowFieldAllocationContractTests
{
    private static readonly GridPoint[] Goals = [new(0, 0)];
    private static readonly GridRect[] OpenedRegions = [new(4, 2, 3, 3), new(5, 3, 3, 3)];

    /// <summary>验证 FlowFieldWorkspace 的 Compute、OpenRegion、OpenRegions 与 ComputeWeighted 在预热后零分配。</summary>
    [Test]
    public void FlowFieldWorkspace_SteadyStateOperations_Should_AllocateZeroBytes()
    {
        var workspace = new FlowFieldWorkspace(16, 16);
        var region = new GridRect(4, 4, 3, 3);

        for (var i = 0; i < 4; i++)
        {
            workspace.Compute(Goals, IsPassable);
            workspace.OpenRegion(region, IsPassable);
            workspace.OpenRegions(OpenedRegions, IsPassable);
            workspace.ComputeWeighted(Goals, IsPassable, GetStepCost, maxStepCost: 7);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 50; i++)
        {
            workspace.Compute(Goals, IsPassable);
            workspace.OpenRegion(region, IsPassable);
            workspace.OpenRegions(OpenedRegions, IsPassable);
            workspace.ComputeWeighted(Goals, IsPassable, GetStepCost, maxStepCost: 7);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero, "FlowFieldWorkspace steady-state operations must allocate 0 bytes.");
    }

    /// <summary>验证 FlatAStarWorkspace.TryFindPath（List 与 Span 重载）在预热后零分配。</summary>
    [Test]
    public void FlatAStarWorkspace_SteadyStateTryFindPath_Should_AllocateZeroBytes()
    {
        var astar = new FlatAStarWorkspace(16, 16);
        var path = new List<GridPoint>(64);
        Span<GridPoint> buffer = stackalloc GridPoint[64];
        var start = new GridPoint(0, 0);
        var goal = new GridPoint(15, 15);

        for (var i = 0; i < 4; i++)
        {
            astar.TryFindPath(start, goal, IsPassable, path, allowDiagonal: true, getStepCost: GetStepCost);
            astar.TryFindPath(start, goal, IsPassable, buffer, out _, allowDiagonal: true, getStepCost: GetStepCost);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++)
        {
            var listFound = astar.TryFindPath(start, goal, IsPassable, path, allowDiagonal: true, getStepCost: GetStepCost);
            var spanFound = astar.TryFindPath(start, goal, IsPassable, buffer, out _, allowDiagonal: true, getStepCost: GetStepCost);
            if (!listFound || !spanFound)
            {
                Assert.Fail("Expected steady-state pathfinding calls to succeed.");
            }
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero, "FlatAStarWorkspace steady-state queries must allocate 0 bytes.");
    }

    private static bool IsPassable(int x, int y) => !(x == 7 && y is >= 2 and <= 10);

    private static int GetStepCost(int x, int y) => ((x + y) & 3) == 0 ? 3 : 1;
}
