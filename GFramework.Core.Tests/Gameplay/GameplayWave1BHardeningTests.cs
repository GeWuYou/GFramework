// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Gameplay.Timing;
using GFramework.Gameplay.Common;
using GFramework.Gameplay.Common.Commands;
using GFramework.Gameplay.Grid;
using NUnit.Framework;

namespace GFramework.Core.Tests.Gameplay;

/// <summary>
///     验证流场边界与加权守卫、零分配泛型状态重载、斜杠命令别名查重、确定性种子跨度接口、事件排空与固定步长参数校验顺序。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GameplayWave1BHardeningTests
{
    /// <summary>
    ///     验证加权流场上调用 <see cref="FlowFieldWorkspace.OpenRegion" /> 或 <see cref="FlowFieldWorkspace.OpenRegions" /> 抛出异常。
    /// </summary>
    [Test]
    public void FlowFieldWorkspace_OpenRegion_OnWeightedField_ShouldThrow()
    {
        var workspace = new FlowFieldWorkspace(4, 4);
        workspace.ComputeWeighted([new GridPoint(0, 0)], static (_, _) => true, static (_, _) => 2, maxStepCost: 5);

        Assert.Throws<InvalidOperationException>(() =>
            workspace.OpenRegion(new GridRect(1, 1, 1, 1), static (_, _) => true));
    }

    /// <summary>
    ///     验证 <see cref="FlowFieldWorkspace.OpenRegion" /> 遵守上次 <see cref="FlowFieldWorkspace.Compute" /> 的活动矩形边界，不越界扩散。
    /// </summary>
    [Test]
    public void FlowFieldWorkspace_OpenRegion_ShouldRespectActiveBounds()
    {
        var blocked = new bool[8, 8];
        blocked[3, 3] = true;
        var workspace = new FlowFieldWorkspace(8, 8);
        var bounds = new GridRect(2, 2, 3, 3);

        workspace.Compute([new GridPoint(2, 2)], static (x, y, map) => !map[x, y], blocked, bounds);
        blocked[3, 3] = false;
        var updated = workspace.OpenRegion(new GridRect(3, 3, 2, 2), static (x, y, map) => !map[x, y], blocked);

        Assert.Multiple(() =>
        {
            Assert.That(updated, Is.GreaterThan(0));
            Assert.That(workspace.GetDistance(3, 3), Is.EqualTo(2));
            Assert.That(workspace.GetDistance(5, 3), Is.EqualTo(FlowFieldWorkspace.UnreachableDistance));
            Assert.That(workspace.GetDistance(1, 2), Is.EqualTo(FlowFieldWorkspace.UnreachableDistance));
        });
    }

    /// <summary>
    ///     验证 <see cref="FlowFieldWorkspace.ComputeWeighted{TState}" /> 在超大步进代价下走二叉堆 Dijkstra 回退且与常规结果一致。
    /// </summary>
    [Test]
    public void FlowFieldWorkspace_ComputeWeighted_LargeMaxStepCost_ShouldUseHeapFallbackAccurately()
    {
        var costs = new int[5, 3];
        for (var y = 0; y < 3; y++)
        {
            for (var x = 0; x < 5; x++)
            {
                costs[x, y] = (x == 2 && y == 1) ? 10_000 : 5_000;
            }
        }

        var workspace = new FlowFieldWorkspace(5, 3);
        workspace.ComputeWeighted(
            [new GridPoint(0, 1)],
            static (_, _, _) => true,
            static (x, y, map) => map[x, y],
            costs,
            maxStepCost: 10_000);

        Assert.Multiple(() =>
        {
            Assert.That(workspace.GetDistance(0, 1), Is.Zero);
            Assert.That(workspace.GetDistance(1, 1), Is.EqualTo(5_000));
            Assert.That(workspace.GetDistance(2, 1), Is.EqualTo(10_000));
            Assert.That(workspace.GetDistance(3, 1), Is.EqualTo(20_000));
        });
    }

    /// <summary>
    ///     验证 <see cref="FlatAStarWorkspace.TryFindPath{TState}" /> 的列表与跨度重载结果与非泛型一致。
    /// </summary>
    [Test]
    public void FlatAStarWorkspace_GenericStateOverloads_ShouldMatchNonGenericPath()
    {
        var blocked = new bool[6, 6];
        blocked[2, 0] = true;
        blocked[2, 1] = true;
        blocked[2, 2] = true;

        var workspace = new FlatAStarWorkspace(6, 6);
        var listPath = new List<GridPoint>();
        Span<GridPoint> spanBuffer = stackalloc GridPoint[32];

        var listFound = workspace.TryFindPath(
            new GridPoint(0, 0),
            new GridPoint(5, 0),
            static (x, y, map) => !map[x, y],
            blocked,
            listPath);
        var spanFound = workspace.TryFindPath(
            new GridPoint(0, 0),
            new GridPoint(5, 0),
            static (x, y, map) => !map[x, y],
            blocked,
            spanBuffer,
            out var spanLength);

        var firstSpanPoint = spanLength > 0 ? spanBuffer[0] : default;
        var lastSpanPoint = spanLength > 0 ? spanBuffer[spanLength - 1] : default;

        Assert.Multiple(() =>
        {
            Assert.That(listFound, Is.True);
            Assert.That(spanFound, Is.True);
            Assert.That(spanLength, Is.EqualTo(listPath.Count));
            Assert.That(firstSpanPoint, Is.EqualTo(new GridPoint(0, 0)));
            Assert.That(lastSpanPoint, Is.EqualTo(new GridPoint(5, 0)));
        });
    }

    /// <summary>
    ///     验证新增泛型状态重载不会与既有传入 <see langword="default" /> 的非泛型调用产生 CS0121 重载歧义。
    /// </summary>
    [Test]
    public void GridWorkspaces_NonGenericDefaultCalls_ShouldRemainSourceCompatible()
    {
        var flow = new FlowFieldWorkspace(4, 4);
        var astar = new FlatAStarWorkspace(4, 4);
        static bool IsPassable(int x, int y) => x >= 0 && y >= 0;
        static int GetStepCost(int x, int y) => x >= 0 && y >= 0 ? 1 : 2;
        Func<int, int, bool> passable = IsPassable;
        Func<int, int, int> stepCost = GetStepCost;
        ReadOnlySpan<GridPoint> goals = [new GridPoint(0, 0)];
        var path = new List<GridPoint>();

        flow.Compute(goals, passable, default);
        flow.ComputeWeighted(goals, passable, stepCost, 5, default);
        var found = astar.TryFindPath(new GridPoint(0, 0), new GridPoint(3, 0), passable, path, default);

        Assert.Multiple(() =>
        {
            Assert.That(flow.GetDistance(0, 0), Is.EqualTo(0));
            Assert.That(found, Is.True);
            Assert.That(path, Has.Count.EqualTo(4));
        });
    }

    /// <summary>
    ///     验证同一命令定义内包含重复别名（忽略大小写）时 <see cref="SlashCommandRegistry.Register" /> 抛出异常。
    /// </summary>
    [Test]
    public void SlashCommandRegistry_Register_WithDuplicateIntraDefinitionAliases_ShouldThrow()
    {
        var registry = new SlashCommandRegistry();
        var def = new SlashCommandDefinition(
            "spawn",
            "/spawn",
            "spawn entity",
            static _ => SlashCommandResult.Ok("ok"),
            aliases: ["sp", "/SP"]);

        Assert.Throws<InvalidOperationException>(() => registry.Register(def));
    }

    /// <summary>
    ///     验证 <see cref="DeterministicSeed" /> 跨度重载在短文本与超长文本上均与字符串/数组重载完全一致。
    /// </summary>
    [Test]
    public void DeterministicSeed_SpanOverloads_ShouldMatchArrayAndStringOverloads()
    {
        var longText = new string('a', 400);
        ReadOnlySpan<int> intParts = [1, 2, 3];
        ReadOnlySpan<ulong> ulongParts = [10UL, 20UL, 30UL];
        var combinedSpan = DeterministicSeed.Combine(42, intParts);
        var combinedSaltSpan = DeterministicSeed.Combine(42, "salt".AsSpan(), intParts);
        var combined64Span = DeterministicSeed.Combine64(99UL, ulongParts);

        Assert.Multiple(() =>
        {
            Assert.That(DeterministicSeed.FromString("hello".AsSpan()), Is.EqualTo(DeterministicSeed.FromString("hello")));
            Assert.That(DeterministicSeed.FromString(longText.AsSpan()), Is.EqualTo(DeterministicSeed.FromString(longText)));
            Assert.That(DeterministicSeed.FromString64(longText.AsSpan()), Is.EqualTo(DeterministicSeed.FromString64(longText)));
            Assert.That(combinedSpan, Is.EqualTo(DeterministicSeed.Combine(42, 1, 2, 3)));
            Assert.That(combinedSaltSpan, Is.EqualTo(DeterministicSeed.Combine(42, "salt", 1, 2, 3)));
            Assert.That(combined64Span, Is.EqualTo(DeterministicSeed.Combine64(99UL, 10UL, 20UL, 30UL)));
        });
    }

    /// <summary>
    ///     验证 <see cref="EventBuffer.DrainTo{T}" /> 追加转移并清空源列表，且拒绝同引用调用。
    /// </summary>
    [Test]
    public void EventBuffer_DrainTo_ShouldMoveItemsAndRejectAliasedLists()
    {
        var source = new List<int> { 1, 2, 3 };
        var dest = new List<int> { 0 };

        var moved = EventBuffer.DrainTo(source, dest);
        int[] expected = [0, 1, 2, 3];

        Assert.Multiple(() =>
        {
            Assert.That(moved, Is.EqualTo(3));
            Assert.That(source, Is.Empty);
            Assert.That(dest, Is.EqualTo(expected));
            Assert.Throws<ArgumentException>(() => EventBuffer.DrainTo(dest, dest));
        });
    }

    /// <summary>
    ///     验证 <see cref="FixedTimestepClock" /> 对非法步长优先报告步长错误而非容差比较错误。
    /// </summary>
    [Test]
    public void FixedTimestepClock_NonPositiveStepSeconds_ShouldReportStepSecondsError()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new FixedTimestepClock(new FixedTimestepOptions { StepSeconds = 0.0, ToleranceSeconds = 0.0 }));

        Assert.That(ex!.Message, Does.Contain("Step seconds"));
    }
}
