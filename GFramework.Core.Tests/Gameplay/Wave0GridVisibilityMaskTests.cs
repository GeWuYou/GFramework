// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Gameplay.Grid;

namespace GFramework.Core.Tests.Gameplay;

/// <summary>
///     验证 <see cref="GridVisibilityMask" /> 的单格可见探测、单格探索以及矩形/整数圆/浮点圆探索揭示的行为与边界契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class Wave0GridVisibilityMaskTests
{
    /// <summary>验证 <see cref="GridVisibilityMask.TryMarkVisible" /> 仅在首次探索时输出 newlyExplored 且安全拒绝越界坐标。</summary>
    [Test]
    public void TryMarkVisible_Should_ReportNewlyExploredOnlyOnce_AndRejectOutOfBounds()
    {
        var mask = new GridVisibilityMask(6, 5);

        var firstInBounds = mask.TryMarkVisible(2, 3, out var firstNewly);
        var repeatSameFrame = mask.TryMarkVisible(2, 3, out var repeatNewly);

        mask.BeginFrame();
        var afterDemote = mask.TryMarkVisible(2, 3, out var afterDemoteNewly);

        Assert.That(mask.MarkExplored(4, 1), Is.True);
        var upgradeFromExplored = mask.TryMarkVisible(4, 1, out var upgradeNewly);

        var negX = mask.TryMarkVisible(-1, 0, out var negXNewly);
        var negY = mask.TryMarkVisible(0, -1, out var negYNewly);
        var overX = mask.TryMarkVisible(6, 0, out var overXNewly);
        var overY = mask.TryMarkVisible(0, 5, out var overYNewly);
        var minBounds = mask.TryMarkVisible(int.MinValue, int.MaxValue, out var minBoundsNewly);

        Assert.Multiple(() =>
        {
            Assert.That(firstInBounds, Is.True);
            Assert.That(firstNewly, Is.True);
            Assert.That(repeatSameFrame, Is.True);
            Assert.That(repeatNewly, Is.False);
            Assert.That(afterDemote, Is.True);
            Assert.That(afterDemoteNewly, Is.False);
            Assert.That(upgradeFromExplored, Is.True);
            Assert.That(upgradeNewly, Is.False);
            Assert.That(mask.GetState(2, 3), Is.EqualTo(VisibilityCellState.Visible));
            Assert.That(mask.GetState(4, 1), Is.EqualTo(VisibilityCellState.Visible));
            Assert.That(negX || negXNewly, Is.False);
            Assert.That(negY || negYNewly, Is.False);
            Assert.That(overX || overXNewly, Is.False);
            Assert.That(overY || overYNewly, Is.False);
            Assert.That(minBounds || minBoundsNewly, Is.False);
        });
    }

    /// <summary>验证 <see cref="GridVisibilityMask.MarkExplored" /> 仅标记已探索而不影响当前帧可见状态，且对重复与越界调用幂等返回 false。</summary>
    [Test]
    public void MarkExplored_Should_SetExploredWithoutChangingVisibleState_AndBeIdempotent()
    {
        var mask = new GridVisibilityMask(5, 5);
        mask.MarkVisible(2, 2);

        var firstExplored = mask.MarkExplored(1, 1);
        var repeatExplored = mask.MarkExplored(1, 1);
        var onVisibleCell = mask.MarkExplored(2, 2);
        var outOfBoundsNeg = mask.MarkExplored(-1, 2);
        var outOfBoundsMax = mask.MarkExplored(5, 2);

        Assert.Multiple(() =>
        {
            Assert.That(firstExplored, Is.True);
            Assert.That(repeatExplored, Is.False);
            Assert.That(onVisibleCell, Is.False);
            Assert.That(outOfBoundsNeg, Is.False);
            Assert.That(outOfBoundsMax, Is.False);
            Assert.That(mask.GetState(1, 1), Is.EqualTo(VisibilityCellState.Explored));
            Assert.That(mask.IsExplored(1, 1), Is.True);
            Assert.That(mask.IsVisible(1, 1), Is.False);
            Assert.That(mask.GetState(2, 2), Is.EqualTo(VisibilityCellState.Visible));
        });
    }

    /// <summary>验证 <see cref="GridVisibilityMask.RevealExploredRect" /> 正确裁剪越界与极端溢出矩形、跳过已探索格并保留当前帧可见状态。</summary>
    [Test]
    public void RevealExploredRect_Should_ClipToBounds_SkipAlreadyExplored_AndPreserveVisibleState()
    {
        var mask = new GridVisibilityMask(6, 5);
        mask.MarkVisible(1, 1);

        var emptyCount = mask.RevealExploredRect(GridRect.Empty);
        var negativeSizeCount = mask.RevealExploredRect(new GridRect(0, 0, -2, 3));
        var outsideCount = mask.RevealExploredRect(new GridRect(10, 10, 4, 4));
        var clippedCount = mask.RevealExploredRect(new GridRect(-2, -1, 4, 3));
        var repeatCount = mask.RevealExploredRect(new GridRect(-2, -1, 4, 3));
        var extremeOutsideCount = mask.RevealExploredRect(new GridRect(int.MinValue, int.MinValue, int.MaxValue, int.MaxValue));
        var extremeOverflowCount = mask.RevealExploredRect(new GridRect(4, 3, int.MaxValue, int.MaxValue));

        Assert.Multiple(() =>
        {
            Assert.That(emptyCount, Is.Zero);
            Assert.That(negativeSizeCount, Is.Zero);
            Assert.That(outsideCount, Is.Zero);
            // 交集 [0..1] x [0..1] 共 4 格，其中 (1, 1) 已 Visible，因此新增 3 格。
            Assert.That(clippedCount, Is.EqualTo(3));
            Assert.That(repeatCount, Is.Zero);
            Assert.That(extremeOutsideCount, Is.Zero);
            // 交集 [4..5] x [3..4] 共 4 格，均未探索。
            Assert.That(extremeOverflowCount, Is.EqualTo(4));
            Assert.That(mask.GetState(0, 0), Is.EqualTo(VisibilityCellState.Explored));
            Assert.That(mask.GetState(1, 1), Is.EqualTo(VisibilityCellState.Visible));
            Assert.That(mask.GetState(5, 4), Is.EqualTo(VisibilityCellState.Explored));
            Assert.That(mask.GetState(3, 2), Is.EqualTo(VisibilityCellState.Unexplored));
        });
    }

    /// <summary>验证整数版 <see cref="GridVisibilityMask.RevealExploredCircle(GridPoint, int)" /> 与欧氏圆盘完全一致，且安全处理负半径、重复调用与极端坐标。</summary>
    [Test]
    public void RevealExploredCircle_IntOverload_Should_MatchEuclideanDisk_ValidateRadius_AndHandleExtremeBounds()
    {
        var mask = new GridVisibilityMask(10, 10);
        var reference = new GridVisibilityMask(10, 10);

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => mask.RevealExploredCircle(new GridPoint(5, 5), -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => mask.RevealExploredCircle(new GridPoint(5, 5), int.MinValue));
        });

        mask.MarkVisible(5, 5);
        var zeroOutOfBounds = mask.RevealExploredCircle(new GridPoint(-1, 5), 0);
        var zeroSingle = mask.RevealExploredCircle(new GridPoint(0, 0), 0);
        var zeroRepeat = mask.RevealExploredCircle(new GridPoint(0, 0), 0);

        var circleCount = mask.RevealExploredCircle(new GridPoint(5, 5), radius: 2);
        var circleRepeat = mask.RevealExploredCircle(new GridPoint(5, 5), radius: 2);
        reference.RevealCircle(new GridPoint(5, 5), radius: 2);

        Assert.Multiple(() =>
        {
            Assert.That(zeroOutOfBounds, Is.Zero);
            Assert.That(zeroSingle, Is.EqualTo(1));
            Assert.That(zeroRepeat, Is.Zero);
            // 半径 2 欧氏圆盘共 13 格，中心 (5, 5) 已 Visible，因此新增 12 格。
            Assert.That(circleCount, Is.EqualTo(12));
            Assert.That(circleRepeat, Is.Zero);
            Assert.That(mask.GetState(5, 5), Is.EqualTo(VisibilityCellState.Visible));
            AssertGridMatchesDisk(mask, reference, new GridPoint(0, 0), new GridPoint(5, 5));
        });

        var farMin = mask.RevealExploredCircle(new GridPoint(int.MinValue, int.MinValue), 4);
        var farMax = mask.RevealExploredCircle(new GridPoint(int.MaxValue, int.MaxValue), 4);
        var fullMap = mask.RevealExploredCircle(new GridPoint(5, 5), int.MaxValue);

        Assert.Multiple(() =>
        {
            Assert.That(farMin, Is.Zero);
            Assert.That(farMax, Is.Zero);
            Assert.That(fullMap, Is.EqualTo(100 - 14));
            Assert.That(mask.GetState(9, 9), Is.EqualTo(VisibilityCellState.Explored));
            Assert.That(mask.GetState(5, 5), Is.EqualTo(VisibilityCellState.Visible));
        });
    }

    /// <summary>验证浮点版 <see cref="GridVisibilityMask.RevealExploredCircle(float, float, float)" /> 校验非有限与负半径、精确匹配连续圆盘并保留当前帧可见状态。</summary>
    [Test]
    public void RevealExploredCircle_FloatOverload_Should_ValidateInputs_MatchFloatDisk_AndPreserveVisible()
    {
        var mask = new GridVisibilityMask(10, 10);
        var reference = new GridVisibilityMask(10, 10);

        AssertInvalidFloatCircleArguments(mask);

        mask.MarkVisible(5, 5);
        var fractionalZero = mask.RevealExploredCircle(2.5f, 2f, 0f);
        var exactZero = mask.RevealExploredCircle(0f, 0f, 0f);
        var outsideCount = mask.RevealExploredCircle(-50f, -50f, 3.5f);

        var revealed = mask.RevealExploredCircle(4.5f, 4.5f, 2.25f);
        var repeat = mask.RevealExploredCircle(4.5f, 4.5f, 2.25f);
        reference.RevealCircle(4.5f, 4.5f, 2.25f);

        var hugeCount = mask.RevealExploredCircle(4.5f, 4.5f, float.MaxValue);

        Assert.Multiple(() =>
        {
            Assert.That(fractionalZero, Is.Zero);
            Assert.That(exactZero, Is.EqualTo(1));
            Assert.That(outsideCount, Is.Zero);
            Assert.That(revealed, Is.GreaterThan(0));
            Assert.That(repeat, Is.Zero);
            Assert.That(mask.GetState(5, 5), Is.EqualTo(VisibilityCellState.Visible));
            Assert.That(hugeCount, Is.EqualTo(100 - 1 - 1 - revealed));
            Assert.That(mask.GetState(9, 9), Is.EqualTo(VisibilityCellState.Explored));
        });

        // 核对浮点圆盘区域在未扩至全图前与 RevealCircle(float, float, float) 完全一致。
        var isolated = new GridVisibilityMask(10, 10);
        isolated.RevealExploredCircle(4.5f, 4.5f, 2.25f);
        Assert.Multiple(() =>
        {
            for (var y = 0; y < 10; y++)
            {
                for (var x = 0; x < 10; x++)
                {
                    var expected = reference.IsVisible(x, y)
                        ? VisibilityCellState.Explored
                        : VisibilityCellState.Unexplored;
                    Assert.That(isolated.GetState(x, y), Is.EqualTo(expected), $"Mismatch at ({x},{y})");
                }
            }
        });
    }

    /// <summary>验证探索揭示与快照捕获恢复往返后精确保留未探索、已探索与当前可见三态。</summary>
    [Test]
    public void ExploredRevealMethods_Should_RoundTripWithCaptureAndRestoreState()
    {
        var source = new GridVisibilityMask(8, 8);
        Assert.That(source.TryMarkVisible(1, 1, out var newly), Is.True);
        Assert.That(newly, Is.True);
        _ = source.MarkExplored(2, 2);
        _ = source.RevealExploredRect(new GridRect(5, 5, 2, 2));
        _ = source.RevealExploredCircle(new GridPoint(3, 6), 1);

        var snapshot = source.CaptureState();
        var restored = new GridVisibilityMask(8, 8);
        restored.RestoreState(snapshot);

        Assert.Multiple(() =>
        {
            Assert.That(restored.GetState(1, 1), Is.EqualTo(VisibilityCellState.Visible));
            Assert.That(restored.GetState(2, 2), Is.EqualTo(VisibilityCellState.Explored));
            Assert.That(restored.GetState(6, 6), Is.EqualTo(VisibilityCellState.Explored));
            Assert.That(restored.GetState(3, 5), Is.EqualTo(VisibilityCellState.Explored));
            Assert.That(restored.GetState(0, 0), Is.EqualTo(VisibilityCellState.Unexplored));
        });

        restored.BeginFrame();
        Assert.That(restored.GetState(1, 1), Is.EqualTo(VisibilityCellState.Explored));
    }

    private static void AssertInvalidFloatCircleArguments(GridVisibilityMask mask)
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => mask.RevealExploredCircle(float.NaN, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => mask.RevealExploredCircle(float.PositiveInfinity, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => mask.RevealExploredCircle(float.NegativeInfinity, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => mask.RevealExploredCircle(1f, float.NaN, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => mask.RevealExploredCircle(1f, float.PositiveInfinity, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => mask.RevealExploredCircle(1f, float.NegativeInfinity, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => mask.RevealExploredCircle(1f, 1f, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => mask.RevealExploredCircle(1f, 1f, float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => mask.RevealExploredCircle(1f, 1f, float.NegativeInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => mask.RevealExploredCircle(1f, 1f, -0.01f));
        });
    }

    private static void AssertGridMatchesDisk(
        GridVisibilityMask actual,
        GridVisibilityMask reference,
        GridPoint extraExplored,
        GridPoint visibleCell)
    {
        for (var y = 0; y < actual.Height; y++)
        {
            for (var x = 0; x < actual.Width; x++)
            {
                if (x == visibleCell.X && y == visibleCell.Y)
                {
                    Assert.That(actual.GetState(x, y), Is.EqualTo(VisibilityCellState.Visible));
                }
                else if ((x == extraExplored.X && y == extraExplored.Y) || reference.IsVisible(x, y))
                {
                    Assert.That(actual.GetState(x, y), Is.EqualTo(VisibilityCellState.Explored), $"Expected Explored at ({x},{y})");
                }
                else
                {
                    Assert.That(actual.GetState(x, y), Is.EqualTo(VisibilityCellState.Unexplored), $"Expected Unexplored at ({x},{y})");
                }
            }
        }
    }
}

// 将 Wave 0 视野遮罩的功能单测与零分配性能契约夹具共置在同一文件内，确保两者独立按 Category 路由且保持归属集中。
#pragma warning disable MA0048

/// <summary>
///     验证 <see cref="GridVisibilityMask" /> 探索与可见标记热路径方法的稳态零托管堆分配契约。
/// </summary>
[TestFixture]
[Category("PerformanceContract")]
[NonParallelizable]
public sealed class Wave0GridVisibilityMaskAllocationContractTests
{
    /// <summary>
    ///     验证 <see cref="GridVisibilityMask.TryMarkVisible" />、<see cref="GridVisibilityMask.MarkExplored" />、
    ///     <see cref="GridVisibilityMask.RevealExploredRect" /> 以及整数/浮点 <see cref="GridVisibilityMask.RevealExploredCircle(GridPoint, int)" />
    ///     在预热后的稳态调用中严格分配 0 字节托管内存。
    /// </summary>
    [Test]
    public void ExploredAndVisibleMutationMethods_SteadyState_Should_AllocateZeroBytes()
    {
        var mask = new GridVisibilityMask(32, 32);
        var rect = new GridRect(2, 2, 10, 8);
        var center = new GridPoint(16, 16);

        for (var i = 0; i < 4; i++)
        {
            _ = ExecuteMutationIteration(mask, rect, center);
        }

        var checksum = 0;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 50; i++)
        {
            checksum += ExecuteMutationIteration(mask, rect, center);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Multiple(() =>
        {
            Assert.That(checksum, Is.GreaterThan(0));
            Assert.That(allocated, Is.Zero, "GridVisibilityMask explored/visible mutation methods must allocate 0 bytes.");
        });
    }

    private static int ExecuteMutationIteration(GridVisibilityMask mask, GridRect rect, GridPoint center)
    {
        mask.Reset();
        mask.BeginFrame();

        var count = 0;
        if (mask.TryMarkVisible(1, 1, out var newlyVisible) && newlyVisible)
        {
            count++;
        }

        if (mask.MarkExplored(0, 0))
        {
            count++;
        }

        count += mask.RevealExploredRect(rect);
        count += mask.RevealExploredCircle(center, radius: 5);
        count += mask.RevealExploredCircle(20.5f, 20.5f, 4.25f);

        // 覆盖幂等重复探索路径同样零分配。
        count += mask.RevealExploredRect(rect);
        count += mask.RevealExploredCircle(center, radius: 5);
        count += mask.RevealExploredCircle(20.5f, 20.5f, 4.25f);
        return count;
    }
}

#pragma warning restore MA0048
