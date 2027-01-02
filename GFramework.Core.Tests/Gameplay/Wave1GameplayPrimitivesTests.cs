// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Gameplay.Common;
using GFramework.Gameplay.Grid;
using GFramework.Gameplay.Timing;

namespace GFramework.Core.Tests.Gameplay;

/// <summary>
///     验证 Wave 1 新增的确定性玩法原语（<see cref="DeterministicRandom" /> 回调加权投影、
///     <see cref="WeightedDraftSampler" />、<see cref="GridPoint" />、<see cref="GridFootprint" />、
///     <see cref="FlowFieldWorkspace" /> 8 向与只读距离视图、<see cref="UniformSpatialHashGrid{TItem}" /> 零闭包访问器、
///     <see cref="BoundedSpatialGrid{TItem}" />、<see cref="TimedEffectTracker{TKey}" /> /
///     <see cref="TimedEffectTracker{TKey, TMetadata}" /> 零分配遍历与版本守卫、
///     <see cref="TimedEffectStepper" /> 及 <see cref="FixedTimestepClock.StepOnce()" />）的完整功能契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class Wave1GameplayPrimitivesTests
{
    /// <summary>验证 DeterministicRandom.PickWeightedIndex 回调投影重载与切片契约完全一致并严格校验非法输入。</summary>
    [Test]
    public void DeterministicRandom_PickWeightedIndexSelectorOverloads_ShouldMatchSpanContractAndValidate()
    {
        int[] intWeights = [0, 3, 0, 7, 0];
        double[] doubleWeights = [0.0, 2.5, 0.0, 7.5, 0.0];
        var rngSpan = new DeterministicRandom(20260102UL);
        var rngIntSel = new DeterministicRandom(20260102UL);
        var rngDouble = new DeterministicRandom(20260102UL);

        var doubleHits = new int[doubleWeights.Length];
        for (var i = 0; i < 200; i++)
        {
            var expected = rngSpan.PickWeightedIndex(intWeights);
            var actual = rngIntSel.PickWeightedIndex(intWeights.Length, static (idx, w) => w[idx], intWeights);
            Assert.That(actual, Is.EqualTo(expected));

            var dIdx = rngDouble.PickWeightedIndex(doubleWeights.Length, static (idx, w) => w[idx], doubleWeights);
            doubleHits[dIdx]++;
        }

        Assert.Multiple(() =>
        {
            Assert.That(doubleHits[0], Is.Zero);
            Assert.That(doubleHits[2], Is.Zero);
            Assert.That(doubleHits[4], Is.Zero);
            Assert.That(doubleHits[1], Is.GreaterThan(0));
            Assert.That(doubleHits[3], Is.GreaterThan(doubleHits[1]));
            Assert.That(rngIntSel.PickWeightedIndex(2, static (_, _) => int.MaxValue, 0), Is.InRange(0, 1));
            Assert.Throws<ArgumentNullException>(() => rngIntSel.PickWeightedIndex(1, (Func<int, int, int>)null!, 0));
            Assert.Throws<ArgumentNullException>(() => rngIntSel.PickWeightedIndex(1, (Func<int, int, double>)null!, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => rngIntSel.PickWeightedIndex(-1, static (_, _) => 1, 0));
            Assert.Throws<ArgumentException>(() => rngIntSel.PickWeightedIndex(0, static (_, _) => 1, 0));
            Assert.Throws<ArgumentException>(() => rngIntSel.PickWeightedIndex(3, static (_, _) => 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => rngIntSel.PickWeightedIndex(2, static (i, _) => i == 1 ? -1 : 1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => rngIntSel.PickWeightedIndex(2, static (i, _) => i == 1 ? double.NaN : 1.0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => rngIntSel.PickWeightedIndex(2, static (i, _) => i == 1 ? double.PositiveInfinity : 1.0, 0));
            Assert.Throws<ArgumentException>(() => rngIntSel.PickWeightedIndex(2, static (_, _) => 0.0, 0));
        });
    }

    /// <summary>验证 WeightedDraftSampler 无放回加权抽样、末槽保底谓词与可复现确定性。</summary>
    [Test]
    public void WeightedDraftSampler_DrawDistinct_ShouldGuaranteeDistinctPityAndDeterminism()
    {
        DraftCandidate[] candidates =
        [
            new(1, Weight: 10_000, IsRare: false),
            new(2, Weight: 10_000, IsRare: false),
            new(3, Weight: 10_000, IsRare: false),
            new(4, Weight: 0, IsRare: true),
            new(5, Weight: 1, IsRare: true),
        ];

        var output = new DraftCandidate[3];
        var replay = new DraftCandidate[3];
        for (ulong seed = 1; seed <= 64; seed++)
        {
            var drawnA = WeightedDraftSampler.DrawDistinct(
                new DeterministicRandom(seed),
                candidates,
                output,
                static (c, _) => c.Weight,
                0,
                static (c, _) => c.IsRare);
            var drawnB = WeightedDraftSampler.DrawDistinct(
                new DeterministicRandom(seed),
                candidates,
                replay,
                static (c, _) => c.Weight,
                0,
                static (c, _) => c.IsRare);

            Assert.Multiple(() =>
            {
                Assert.That(drawnA, Is.EqualTo(3));
                Assert.That(drawnB, Is.EqualTo(3));
                Assert.That(output[0], Is.EqualTo(replay[0]));
                Assert.That(output[1], Is.EqualTo(replay[1]));
                Assert.That(output[2], Is.EqualTo(replay[2]));
                Assert.That(output[0].Id, Is.Not.EqualTo(output[1].Id));
                Assert.That(output[0].Id, Is.Not.EqualTo(output[2].Id));
                Assert.That(output[1].Id, Is.Not.EqualTo(output[2].Id));
                Assert.That(output[0].IsRare || output[1].IsRare || output[2].IsRare, Is.True);
                Assert.That(output[0].Id != 4 && output[1].Id != 4 && output[2].Id != 4, Is.True);
            });
        }
    }

    /// <summary>验证 WeightedDraftSampler 在候选不足、全零权重、无满足保底项与大候选池（&gt;128）下的边界行为。</summary>
    [Test]
    public void WeightedDraftSampler_EdgeCasesAndPooledPath_ShouldBehaveDeterministically()
    {
        var rng = new DeterministicRandom(777UL);
        DraftCandidate[] sparse =
        [
            new(10, Weight: 5, IsRare: false),
            new(11, Weight: 0, IsRare: true),
            new(12, Weight: 5, IsRare: false),
        ];
        var dest = new DraftCandidate[5];
        Array.Fill(dest, new DraftCandidate(999, Weight: 0, IsRare: false));

        var truncated = WeightedDraftSampler.DrawDistinct(
            rng,
            sparse,
            dest,
            static (c, _) => c.Weight,
            0,
            static (c, _) => c.IsRare);

        var largePool = new DraftCandidate[160];
        for (var i = 0; i < largePool.Length; i++)
        {
            largePool[i] = new DraftCandidate(i, Weight: i == 159 ? 1 : 500, IsRare: i == 159);
        }

        var largeDest = new DraftCandidate[4];
        var largeDrawn = WeightedDraftSampler.DrawDistinct(
            rng,
            largePool,
            largeDest,
            static (c, _) => c.Weight,
            0,
            static (c, _) => c.IsRare);

        Assert.Multiple(() =>
        {
            Assert.That(truncated, Is.EqualTo(2));
            Assert.That(dest[2].Id, Is.EqualTo(999));
            Assert.That(largeDrawn, Is.EqualTo(4));
            Assert.That(
                largeDest[0].IsRare || largeDest[1].IsRare || largeDest[2].IsRare || largeDest[3].IsRare,
                Is.True);
            Assert.That(
                WeightedDraftSampler.DrawDistinct(rng, [], dest, static (c, _) => c.Weight, 0),
                Is.Zero);
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                WeightedDraftSampler.DrawDistinct(
                    rng,
                    (ReadOnlySpan<DraftCandidate>)[new(1, Weight: -2, IsRare: false)],
                    new DraftCandidate[1],
                    static (c, _) => c.Weight,
                    0));
        });
    }

    /// <summary>验证 GridPoint 新增方向常量、几何中心、运算符、欧氏距离与四向/八向扇区量化。</summary>
    [Test]
    public void GridPoint_DirectionsOperatorsAndNormalization_ShouldMatchExpectedGeometry()
    {
        var a = new GridPoint(2, -3);
        var b = new GridPoint(5, 1);

        Assert.Multiple(() =>
        {
            Assert.That(GridPoint.Zero, Is.EqualTo(new GridPoint(0, 0)));
            Assert.That(GridPoint.CardinalDirections.Length, Is.EqualTo(4));
            Assert.That(GridPoint.AllDirections.Length, Is.EqualTo(8));
            Assert.That(GridPoint.CardinalDirections[0].IsDiagonal, Is.False);
            Assert.That(GridPoint.AllDirections[4].IsDiagonal, Is.True);
            Assert.That(a.Center, Is.EqualTo((2.5f, -2.5f)));
            Assert.That(a.Offset(new GridPoint(1, 2)), Is.EqualTo(new GridPoint(3, -1)));
            Assert.That(a + b, Is.EqualTo(new GridPoint(7, -2)));
            Assert.That(b - a, Is.EqualTo(new GridPoint(3, 4)));
            Assert.That(-a, Is.EqualTo(new GridPoint(-2, 3)));
            Assert.That(a.EuclideanTo(b), Is.EqualTo(5f).Within(1e-5f));
            Assert.That(GridPoint.NormalizeCardinal(0, 0), Is.EqualTo(GridPoint.Zero));
            Assert.That(GridPoint.NormalizeCardinal(3, 3), Is.EqualTo(new GridPoint(1, 0)));
            Assert.That(GridPoint.NormalizeCardinal(1, -4), Is.EqualTo(new GridPoint(0, -1)));
            Assert.That(GridPoint.NormalizeCardinal(int.MinValue, 0), Is.EqualTo(new GridPoint(-1, 0)));
            Assert.That(GridPoint.NormalizeOctant(0, 0), Is.EqualTo(GridPoint.Zero));
            Assert.That(GridPoint.NormalizeOctant(10, 4), Is.EqualTo(new GridPoint(1, 0)));
            Assert.That(GridPoint.NormalizeOctant(10, 5), Is.EqualTo(new GridPoint(1, 1)));
            Assert.That(GridPoint.NormalizeOctant(-1, 3), Is.EqualTo(new GridPoint(0, 1)));
            Assert.That(GridPoint.NormalizeOctant(int.MinValue, int.MinValue), Is.EqualTo(new GridPoint(-1, -1)));
            Assert.Throws<OverflowException>(() => _ = new GridPoint(int.MaxValue, 0) + new GridPoint(1, 0));
            Assert.Throws<OverflowException>(() => _ = -new GridPoint(int.MinValue, 0));
        });
    }

    /// <summary>验证 GridFootprint 新增多格判定、中心锚点原点换算、最近边界点投影与双占地欧氏间距。</summary>
    [Test]
    public void GridFootprint_OriginClosestEdgeAndDistanceBetween_ShouldMatchGeometry()
    {
        var unit = GridFootprint.Unit;
        var tall = new GridFootprint(1, 2);
        var building = new GridFootprint(3, 3);
        var square = new GridFootprint(2, 2);
        var invalid = new GridFootprint(0, 2);

        Assert.Multiple(() =>
        {
            Assert.That(unit.IsMultiTile, Is.False);
            Assert.That(tall.IsMultiTile, Is.True);
            Assert.That(building.IsMultiTile, Is.True);
            Assert.That(invalid.IsMultiTile, Is.False);
            Assert.That(building.GetOrigin(new GridPoint(5, 5), centeredAnchor: false), Is.EqualTo(new GridPoint(5, 5)));
            Assert.That(building.GetOrigin(new GridPoint(5, 5), centeredAnchor: true), Is.EqualTo(new GridPoint(4, 4)));
            Assert.That(square.GetOrigin(new GridPoint(5, 5), centeredAnchor: true), Is.EqualTo(new GridPoint(4, 4)));
            Assert.That(square.ClosestEdgePoint(new GridPoint(2, 3), 10f, 4.25f), Is.EqualTo((4f, 4.25f)));
            Assert.That(square.ClosestEdgePoint(new GridPoint(2, 3), -1f, 0f), Is.EqualTo((2f, 3f)));
            Assert.That(square.ClosestEdgePoint(new GridPoint(2, 3), 2.5f, 3.5f), Is.EqualTo((2.5f, 3.5f)));
            Assert.That(GridFootprint.DistanceBetween(new GridPoint(0, 0), square, new GridPoint(1, 1), unit), Is.Zero);
            Assert.That(GridFootprint.DistanceBetween(new GridPoint(0, 0), square, new GridPoint(2, 0), unit), Is.EqualTo(1f));
            Assert.That(
                GridFootprint.DistanceBetween(new GridPoint(0, 0), square, new GridPoint(2, 2), unit),
                Is.EqualTo(MathF.Sqrt(2f)).Within(1e-5f));
            Assert.That(
                GridFootprint.DistanceBetween(new GridPoint(0, 0), square, new GridPoint(4, 5), unit),
                Is.EqualTo(5f).Within(1e-5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => square.ClosestEdgePoint(GridPoint.Zero, float.NaN, 0f));
        });
    }

    /// <summary>验证 FlowFieldWorkspace 只读 Distances 视图、4 向默认兼容及 8 向距离/防穿角/加权与增量松弛行为。</summary>
    [Test]
    public void FlowFieldWorkspace_DistancesViewAndEightWayMode_ShouldRespectCornerCuttingAndWeightedRelaxation()
    {
        var defaultWs = new FlowFieldWorkspace(5, 5);
        ReadOnlySpan<GridPoint> goals = [new(0, 0)];
        defaultWs.Compute(goals, static (_, _) => true);

        var eightWay = new FlowFieldWorkspace(5, 5, allowDiagonal: true, preventCornerCutting: true);
        var blocked = true;
        eightWay.Compute(goals, (x, y) => !(blocked && ((x == 1 && y == 0) || (x == 0 && y == 1))));

        var blockedDist = eightWay.GetDistance(1, 1);
        blocked = false;
        var updated = eightWay.OpenRegion(new GridRect(0, 0, 2, 2), static (_, _) => true);
        var relaxedDist = eightWay.GetDistance(1, 1);
        var (dirX, dirY) = eightWay.GetCellDirection(1, 1);

        var allowCut = new FlowFieldWorkspace(5, 5, allowDiagonal: true, preventCornerCutting: false);
        allowCut.Compute(goals, static (x, y) => !((x == 1 && y == 0) || (x == 0 && y == 1)));

        var weightedHeap = new FlowFieldWorkspace(5, 5, allowDiagonal: true, preventCornerCutting: true);
        weightedHeap.ComputeWeighted(goals, static (_, _) => true, static (x, y) => x == 0 && y == 0 ? 1 : 2, maxStepCost: 400);

        Assert.Multiple(() =>
        {
            Assert.That(defaultWs.AllowDiagonal, Is.False);
            Assert.That(defaultWs.IsEightWay, Is.False);
            Assert.That(defaultWs.Distances.Length, Is.EqualTo(25));
            Assert.That(defaultWs.Distances[(2 * 5) + 3], Is.EqualTo(5));
            Assert.That(eightWay.AllowDiagonal, Is.True);
            Assert.That(eightWay.IsEightWay, Is.True);
            Assert.That(blockedDist, Is.EqualTo(FlowFieldWorkspace.UnreachableDistance));
            Assert.That(updated, Is.GreaterThan(0));
            Assert.That(relaxedDist, Is.EqualTo(FlowFieldWorkspace.DiagonalStepCost));
            Assert.That(eightWay.Distances[(2 * 5) + 3], Is.EqualTo(38));
            Assert.That(dirX, Is.EqualTo(-0.70710678f).Within(1e-5f));
            Assert.That(dirY, Is.EqualTo(-0.70710678f).Within(1e-5f));
            Assert.That(allowCut.GetDistance(1, 1), Is.EqualTo(FlowFieldWorkspace.DiagonalStepCost));
            Assert.That(weightedHeap.GetDistance(1, 1), Is.EqualTo(FlowFieldWorkspace.DiagonalStepCost));
            Assert.That(weightedHeap.GetDistance(2, 2), Is.EqualTo(FlowFieldWorkspace.DiagonalStepCost * 3));
        });
    }

    /// <summary>验证 UniformSpatialHashGrid 零闭包 QueryRadius/QueryRect 与 ICollection 重载结果和顺序一致。</summary>
    [Test]
    public void UniformSpatialHashGrid_StateVisitorOverloads_ShouldMatchCollectionQueries()
    {
        var grid = new UniformSpatialHashGrid<int>(cellSize: 4f, bucketCount: 64, initialCapacity: 32);
        grid.Insert(1, 1f, 1f);
        grid.Insert(2, 1.5f, 1.2f);
        grid.Insert(3, 3.8f, 3.8f);
        grid.Insert(4, 15f, 15f);

        var expectedRadius = new List<int>();
        var actualRadius = new List<int>();
        var radiusCountA = grid.QueryRadius(1f, 1f, 5f, expectedRadius);
        var radiusCountB = grid.QueryRadius(1f, 1f, 5f, static (item, list) => list.Add(item), actualRadius);

        var expectedRect = new List<int>();
        var actualRect = new List<int>();
        var rectCountA = grid.QueryRect(0f, 0f, 4f, 4f, expectedRect);
        var rectCountB = grid.QueryRect(0f, 0f, 4f, 4f, static (item, list) => list.Add(item), actualRect);

        Assert.Multiple(() =>
        {
            Assert.That(radiusCountB, Is.EqualTo(radiusCountA));
            Assert.That(actualRadius, Is.EqualTo(expectedRadius));
            Assert.That(rectCountB, Is.EqualTo(rectCountA));
            Assert.That(actualRect, Is.EqualTo(expectedRect));
            Assert.That(grid.QueryRect(5f, 5f, 2f, 2f, static (_, _) => { }, 0), Is.Zero);
            Assert.Throws<ArgumentNullException>(() => grid.QueryRect(0f, 0f, 1f, 1f, null!, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.QueryRect(float.NaN, 0f, 1f, 1f, static (_, _) => { }, 0));
        });
    }

    /// <summary>验证 BoundedSpatialGrid 插入、越界忽略、FIFO 单元格枚举器、矩形/圆盘查询及并发修改守卫。</summary>
    [Test]
    public void BoundedSpatialGrid_InsertQueryAndMutationGuard_ShouldBehaveCorrectly()
    {
        var grid = new BoundedSpatialGrid<int>(width: 8, height: 8, initialCapacity: 16);
        var ok1 = grid.Insert(2, 2, 101);
        var ok2 = grid.Insert(2, 2, 102);
        var ok3 = grid.Insert(4, 2, 103);
        var ok4 = grid.Insert(4, 4, 104);
        var oob = grid.Insert(-1, 0, 999);

        var cellItems = new List<int>();
        foreach (var item in grid.QueryCell(2, 2))
        {
            cellItems.Add(item);
        }

        var rectItems = new List<int>();
        var rectCount = grid.QueryRect(new GridRect(2, 2, 3, 2), static (item, list) => list.Add(item), rectItems);

        var radiusItems = new List<int>();
        var radiusCount = grid.QueryRadius(new GridPoint(2, 2), radius: 2, static (item, list) => list.Add(item), radiusItems);

        int[] expectedCell = [101, 102];
        int[] expectedRange = [101, 102, 103];
        Assert.Multiple(() =>
        {
            Assert.That(ok1 && ok2 && ok3 && ok4, Is.True);
            Assert.That(oob, Is.False);
            Assert.That(grid.Count, Is.EqualTo(4));
            Assert.That(cellItems, Is.EqualTo(expectedCell));
            Assert.That(grid.QueryCell(0, 0).IsEmpty, Is.True);
            Assert.That(grid.QueryCell(99, 99).IsEmpty, Is.True);
            Assert.That(rectCount, Is.EqualTo(3));
            Assert.That(rectItems, Is.EqualTo(expectedRange));
            Assert.That(radiusCount, Is.EqualTo(3));
            Assert.That(radiusItems, Is.EqualTo(expectedRange));
            Assert.Throws<InvalidOperationException>(() =>
            {
                foreach (var _ in grid.QueryCell(2, 2))
                {
                    grid.Clear();
                }
            });
        });
    }

    /// <summary>验证 TimedEffectTracker（无元数据与带元数据版本）的 CopyActiveTo、ForEachActive 及重入修改守卫。</summary>
    [Test]
    public void TimedEffectTrackers_CopyActiveAndForEachActive_ShouldGuardReentrantMutation()
    {
        var tracker = new TimedEffectTracker<string>(StringComparer.Ordinal);
        tracker.Apply("burn", durationSeconds: 4.0, stacks: 2, maxStacks: 5, intervalSeconds: 1.0);
        tracker.Apply("slow", durationSeconds: 2.0);

        var buffer = new TimedEffectSnapshot<string>[1];
        var copied = tracker.CopyActiveTo(buffer);
        var seen = new List<string>();
        tracker.ForEachActive(static (snap, list) => list.Add(snap.Key), seen);

        var metaTracker = new TimedEffectTracker<string, int>(StringComparer.Ordinal);
        metaTracker.Apply("poison", durationSeconds: 5.0, metadata: 42, stacks: 3, maxStacks: 5);
        int[] metaBox = [0];
        metaTracker.ForEachActive(static (snap, box) => box[0] += snap.Metadata, metaBox);
        var metaBuffer = new TimedEffectSnapshot<string, int>[2];
        var metaCopied = metaTracker.CopyActiveTo(metaBuffer);

        string[] expectedKeys = ["burn", "slow"];
        Assert.Multiple(() =>
        {
            Assert.That(copied, Is.EqualTo(1));
            Assert.That(seen, Is.EquivalentTo(expectedKeys));
            Assert.That(metaCopied, Is.EqualTo(1));
            Assert.That(metaBox[0], Is.EqualTo(42));
            Assert.That(metaBuffer[0].Metadata, Is.EqualTo(42));
            Assert.Throws<InvalidOperationException>(() =>
                tracker.ForEachActive(static (snap, t) => t.Remove(snap.Key), tracker));
            Assert.Throws<InvalidOperationException>(() =>
                metaTracker.ForEachActive(static (snap, t) => t.TrySetMetadata(snap.Key, 99), metaTracker));
        });
    }

    /// <summary>验证 TimedEffectStepper 在周期回调中对状态列表执行原地增、删、替换时均确定且安全。</summary>
    [Test]
    public void TimedEffectStepper_InPlaceCallbackMutationsAndDecay_ShouldRemainSafeAndDeterministic()
    {
        var slots = new List<TimedEffectSlot<string, int>>(8);
        long nextId = 0;
        TimedEffectStepper.Apply(slots, "self_remove", 3.0, metadata: 1, ref nextId, intervalSeconds: 1.0);
        TimedEffectStepper.Apply(slots, "replace_me", 3.0, metadata: 2, ref nextId, intervalSeconds: 1.0);
        TimedEffectStepper.Apply(slots, "victim", 3.0, metadata: 3, ref nextId, intervalSeconds: 1.0);
        TimedEffectStepper.Apply(
            slots,
            "decay",
            5.0,
            metadata: 4,
            ref nextId,
            policy: TimedEffectStackPolicy.DecayStacksOnTick,
            stacks: 2,
            maxStacks: 5,
            intervalSeconds: 1.0);

        var state = new StepperMutationState(slots, nextId);
        var expired = TimedEffectStepper.Tick(
            slots,
            deltaSeconds: 1.0,
            state,
            static (key, stacks, meta, s) => HandleStepperMutationTick(key, stacks, meta, s),
            static (key, _, s) => s.ExpiredLog.Add(key),
            StringComparer.Ordinal);

        var replacedIdx = TimedEffectStepper.FindIndex(slots, "replace_me", StringComparer.Ordinal);
        var spawnedIdx = TimedEffectStepper.FindIndex(slots, "spawned", StringComparer.Ordinal);
        var decayIdx = TimedEffectStepper.FindIndex(slots, "decay", StringComparer.Ordinal);

        Assert.Multiple(() =>
        {
            Assert.That(expired, Is.Zero);
            Assert.That(TimedEffectStepper.FindIndex(slots, "self_remove", StringComparer.Ordinal), Is.EqualTo(-1));
            Assert.That(TimedEffectStepper.FindIndex(slots, "victim", StringComparer.Ordinal), Is.EqualTo(-1));
            Assert.That(replacedIdx, Is.GreaterThanOrEqualTo(0));
            Assert.That(slots[replacedIdx].RemainingSeconds, Is.EqualTo(10.0));
            Assert.That(slots[replacedIdx].Metadata, Is.EqualTo(200));
            Assert.That(spawnedIdx, Is.GreaterThanOrEqualTo(0));
            Assert.That(slots[spawnedIdx].RemainingSeconds, Is.EqualTo(4.0));
            Assert.That(decayIdx, Is.GreaterThanOrEqualTo(0));
            Assert.That(slots[decayIdx].Stacks, Is.EqualTo(1));
        });
    }

    /// <summary>验证 TimedEffectStepper 在大规模列表（&gt;16）池化路径及回调内清空列表时安全运行。</summary>
    [Test]
    public void TimedEffectStepper_LargePooledListAndClearDuringCallback_ShouldNotThrow()
    {
        var slots = new List<TimedEffectSlot<int, int>>(24);
        long nextId = 0;
        for (var i = 0; i < 20; i++)
        {
            TimedEffectStepper.Apply(slots, i, 2.0, metadata: i, ref nextId, intervalSeconds: 1.0);
        }

        var tickCount = 0;
        var expired = TimedEffectStepper.Tick(
            slots,
            deltaSeconds: 1.0,
            onPeriodicTick: (key, _, _) =>
            {
                tickCount++;
                if (key == 3)
                {
                    slots.Clear();
                }
            });

        Assert.Multiple(() =>
        {
            Assert.That(expired, Is.Zero);
            Assert.That(slots, Is.Empty);
            Assert.That(tickCount, Is.EqualTo(4));
        });
    }

    /// <summary>验证 FixedTimestepClock.StepOnce 在暂停与零倍率下仍确定性推进单步并保留余量。</summary>
    [Test]
    public void FixedTimestepClock_StepOnce_ShouldAdvanceSingleStepDeterministically()
    {
        var clock = new FixedTimestepClock(stepSeconds: 0.05, maxStepsPerAdvance: 4);
        clock.Advance(0.02);
        clock.IsPaused = true;
        clock.TimeScale = 0.0;

        var step = clock.StepOnce();
        var callbackStep = 0.0;
        clock.StepOnce(dt => callbackStep = dt);

        Assert.Multiple(() =>
        {
            Assert.That(step, Is.EqualTo(0.05));
            Assert.That(callbackStep, Is.EqualTo(0.05));
            Assert.That(clock.TotalSteps, Is.EqualTo(2));
            Assert.That(clock.ElapsedSimulationSeconds, Is.EqualTo(0.10).Within(1e-9));
            Assert.That(clock.Accumulator, Is.EqualTo(0.02).Within(1e-9));
            Assert.Throws<ArgumentNullException>(() => clock.StepOnce(null!));
        });
    }

    private static void HandleStepperMutationTick(string key, int stacks, int meta, StepperMutationState state)
    {
        state.PeriodicLog.Add((key, stacks, meta));
        if (string.Equals(key, "self_remove", StringComparison.Ordinal))
        {
            TimedEffectStepper.Remove(state.Slots, "self_remove", StringComparer.Ordinal);
            TimedEffectStepper.Remove(state.Slots, "victim", StringComparer.Ordinal);
            TimedEffectStepper.Apply(state.Slots, "spawned", 4.0, metadata: 99, ref state.NextId, comparer: StringComparer.Ordinal);
        }
        else if (string.Equals(key, "replace_me", StringComparison.Ordinal))
        {
            TimedEffectStepper.Apply(
                state.Slots,
                "replace_me",
                10.0,
                metadata: 200,
                ref state.NextId,
                policy: TimedEffectStackPolicy.Replace,
                comparer: StringComparer.Ordinal);
        }
    }

    private readonly record struct DraftCandidate(int Id, int Weight, bool IsRare);

    private sealed class StepperMutationState(List<TimedEffectSlot<string, int>> slots, long nextId)
    {
        public List<TimedEffectSlot<string, int>> Slots
        {
            get;
        } = slots;

        public long NextId = nextId;

        public List<(string Key, int Stacks, int Meta)> PeriodicLog
        {
            get;
        } = [];

        public List<string> ExpiredLog
        {
            get;
        } = [];
    }
}

#pragma warning disable MA0048 // Keep Wave 1 allocation contract fixture colocated with Wave 1 gameplay primitive tests.

/// <summary>
///     验证 Wave 1 新增玩法原语（<see cref="BoundedSpatialGrid{TItem}" />、<see cref="WeightedDraftSampler" />、
///     <see cref="TimedEffectStepper" />、<see cref="UniformSpatialHashGrid{TItem}" /> 零闭包重载、
///     <see cref="TimedEffectTracker{TKey}" /> 遍历与 8 向 <see cref="FlowFieldWorkspace" />）在稳态热路径中的 0 字节堆分配契约。
/// </summary>
[TestFixture]
[Category("PerformanceContract")]
[NonParallelizable]
public sealed class Wave1GameplayPrimitivesAllocationContractTests
{
    private static readonly GridPoint[] SingleGoal = [new(0, 0)];

    /// <summary>验证 BoundedSpatialGrid 在预热后每帧清空、插入、单元格枚举与矩形/圆盘查询严格分配 0 字节。</summary>
    [Test]
    public void BoundedSpatialGrid_SteadyState_ShouldAllocateZeroBytes()
    {
        var grid = new BoundedSpatialGrid<int>(width: 32, height: 32, initialCapacity: 128);
        var counter = new CounterBox();

        for (var i = 0; i < 4; i++)
        {
            RunBoundedGridIteration(grid, counter);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 50; i++)
        {
            RunBoundedGridIteration(grid, counter);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Multiple(() =>
        {
            Assert.That(counter.Sum, Is.GreaterThan(0));
            Assert.That(allocated, Is.Zero, "BoundedSpatialGrid steady-state operations must allocate 0 bytes.");
        });
    }

    /// <summary>验证 WeightedDraftSampler 与 DeterministicRandom.PickWeightedIndex 回调投影在稳态下严格分配 0 字节。</summary>
    [Test]
    public void WeightedDraftSampler_And_PickWeightedIndex_SteadyState_ShouldAllocateZeroBytes()
    {
        var rng = new DeterministicRandom(123456UL);
        WeightedItem[] candidates =
        [
            new(1, Weight: 50, IsGuaranteed: false),
            new(2, Weight: 40, IsGuaranteed: false),
            new(3, Weight: 30, IsGuaranteed: false),
            new(4, Weight: 10, IsGuaranteed: true),
            new(5, Weight: 5, IsGuaranteed: true),
        ];
        Span<WeightedItem> dest = stackalloc WeightedItem[3];

        var checksum = 0;
        for (var i = 0; i < 8; i++)
        {
            checksum += RunWeightedSamplingIteration(rng, candidates, dest);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 200; i++)
        {
            checksum += RunWeightedSamplingIteration(rng, candidates, dest);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Multiple(() =>
        {
            Assert.That(checksum, Is.GreaterThan(0));
            Assert.That(allocated, Is.Zero, "WeightedDraftSampler and PickWeightedIndex<TState> must allocate 0 bytes.");
        });
    }

    /// <summary>验证 TimedEffectStepper（N&lt;=8 状态列表）与 TimedEffectTracker 零分配遍历稳态分配 0 字节。</summary>
    [Test]
    public void TimedEffectStepper_And_TrackerIteration_SteadyState_ShouldAllocateZeroBytes()
    {
        var slots = new List<TimedEffectSlot<int, int>>(8);
        var tracker = new TimedEffectTracker<int>();
        var counter = new CounterBox();
        var copyBuffer = new TimedEffectSnapshot<int>[8];

        long nextId = 0;
        for (var k = 1; k <= 6; k++)
        {
            TimedEffectStepper.Apply(slots, k, 1000.0, metadata: k, ref nextId, intervalSeconds: 1.0);
            tracker.Apply(k, 1000.0, stacks: k, maxStacks: 10);
        }

        for (var i = 0; i < 4; i++)
        {
            RunTimingIteration(slots, tracker, copyBuffer, counter);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++)
        {
            RunTimingIteration(slots, tracker, copyBuffer, counter);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Multiple(() =>
        {
            Assert.That(counter.Sum, Is.GreaterThan(0));
            Assert.That(allocated, Is.Zero, "TimedEffectStepper.Tick and TimedEffectTracker iteration must allocate 0 bytes.");
        });
    }

    /// <summary>验证 UniformSpatialHashGrid 零闭包访问器与 8 向 FlowFieldWorkspace 在稳态下严格分配 0 字节。</summary>
    [Test]
    public void UniformSpatialHashGrid_StateVisitors_And_EightWayFlowField_SteadyState_ShouldAllocateZeroBytes()
    {
        var hashGrid = new UniformSpatialHashGrid<int>(cellSize: 4f, bucketCount: 128, initialCapacity: 64);
        var flowField = new FlowFieldWorkspace(16, 16, allowDiagonal: true, preventCornerCutting: true);
        var counter = new CounterBox();

        for (var i = 0; i < 4; i++)
        {
            RunSpatialAndFlowIteration(hashGrid, flowField, counter);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 50; i++)
        {
            RunSpatialAndFlowIteration(hashGrid, flowField, counter);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Multiple(() =>
        {
            Assert.That(counter.Sum, Is.GreaterThan(0));
            Assert.That(allocated, Is.Zero, "UniformSpatialHashGrid<TState> and 8-way FlowFieldWorkspace must allocate 0 bytes.");
        });
    }

    private static void RunBoundedGridIteration(BoundedSpatialGrid<int> grid, CounterBox counter)
    {
        grid.Clear();
        for (var i = 0; i < 32; i++)
        {
            grid.Insert(i & 7, (i >> 3) & 7, i + 1);
        }

        foreach (var item in grid.QueryCell(2, 1))
        {
            counter.Sum += item;
        }

        grid.QueryRect(0, 0, 5, 5, static (item, box) => box.Sum += item, counter);
        grid.QueryRadius(3, 3, radius: 3, static (item, box) => box.Sum += item, counter);
    }

    private static int RunWeightedSamplingIteration(
        DeterministicRandom rng,
        WeightedItem[] candidates,
        Span<WeightedItem> dest)
    {
        var count = WeightedDraftSampler.DrawDistinct(
            rng,
            candidates,
            dest,
            static (c, _) => c.Weight,
            0,
            static (c, _) => c.IsGuaranteed);
        var idxInt = rng.PickWeightedIndex(candidates.Length, static (i, arr) => arr[i].Weight, candidates);
        var idxDouble = rng.PickWeightedIndex(candidates.Length, static (i, arr) => (double)arr[i].Weight, candidates);
        return count + idxInt + idxDouble + dest[0].Id;
    }

    private static void RunTimingIteration(
        List<TimedEffectSlot<int, int>> slots,
        TimedEffectTracker<int> tracker,
        Span<TimedEffectSnapshot<int>> copyBuffer,
        CounterBox counter)
    {
        _ = TimedEffectStepper.Tick(
            slots,
            deltaSeconds: 1.0,
            counter,
            static (_, stacks, meta, box) => box.Sum += stacks + meta);
        tracker.ForEachActive(static (snap, box) => box.Sum += snap.Stacks, counter);
        counter.Sum += tracker.CopyActiveTo(copyBuffer);
    }

    private static void RunSpatialAndFlowIteration(
        UniformSpatialHashGrid<int> hashGrid,
        FlowFieldWorkspace flowField,
        CounterBox counter)
    {
        hashGrid.Clear();
        for (var i = 0; i < 24; i++)
        {
            hashGrid.Insert(i + 1, (i % 6) * 2f, (i / 6) * 2f);
        }

        hashGrid.QueryRadius(4f, 4f, 6f, static (item, box) => box.Sum += item, counter);
        hashGrid.QueryRect(0f, 0f, 8f, 6f, static (item, box) => box.Sum += item, counter);
        flowField.Compute(SingleGoal, static (x, y, _) => !(x == 5 && y < 10), 0);
        counter.Sum += flowField.Distances[^1];
    }

    private readonly record struct WeightedItem(int Id, int Weight, bool IsGuaranteed);

    private sealed class CounterBox
    {
        public int Sum;
    }
}

#pragma warning restore MA0048
