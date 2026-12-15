// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;
using GFramework.Gameplay.Common;
using GFramework.Gameplay.Common.Commands;
using GFramework.Gameplay.Common.Diagnostics;
using GFramework.Gameplay.Grid;

namespace GFramework.Core.Tests.Gameplay;

/// <summary>
///     验证 <see cref="GFramework.Gameplay.Grid" /> 与 <see cref="GFramework.Gameplay.Common" />
///     新增数据结构、流场、帧预算治理、RLE 编解码、斜杠命令注册表及模拟计时适配器的核心契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GameplayGridAndCommonTests
{
    /// <summary>验证 GridRect 与 GridFootprint 的几何相交、夹取、外圈邻格与距离计算。</summary>
    [Test]
    public void GridRectAndFootprint_Should_ComputeGeometryAndDistances()
    {
        var rect = new GridRect(2, 3, 4, 3);
        var other = new GridRect(4, 4, 4, 4);
        var inter = rect.Intersect(other);
        var fpA = new GridFootprint(2, 2);
        var fpB = new GridFootprint(2, 1);

        Assert.Multiple(() =>
        {
            Assert.That(rect.Area, Is.EqualTo(12));
            Assert.That(rect.Contains(new GridPoint(5, 5)), Is.True);
            Assert.That(rect.Contains(new GridPoint(6, 5)), Is.False);
            Assert.That(inter, Is.EqualTo(new GridRect(4, 4, 2, 2)));
            Assert.That(rect.Clamp(new GridPoint(99, -5)), Is.EqualTo(new GridPoint(5, 3)));
            Assert.That(fpA.CellCount, Is.EqualTo(4));
            Assert.That(fpA.EnumerateOrthogonalPerimeter(new GridPoint(5, 5)).Count(), Is.EqualTo(8));
            Assert.That(GridFootprint.ManhattanDistanceBetween(new GridPoint(0, 0), fpA, new GridPoint(3, 0), fpB), Is.EqualTo(2));
            Assert.That(GridFootprint.ChebyshevDistanceBetween(new GridPoint(0, 0), fpA, new GridPoint(2, 2), fpB), Is.EqualTo(1));
        });
    }

    /// <summary>验证 SparseGridIndex 的多格注册、冲突拒绝、区域去重查询与移除行为。</summary>
    [Test]
    public void SparseGridIndex_Should_ManageFootprintsAndQueryWithoutDuplicates()
    {
        var index = new SparseGridIndex<string>();
        Assert.That(index.TryAdd("tower-1", new GridPoint(1, 1), new GridFootprint(2, 2)), Is.True);
        Assert.That(index.TryAdd("tower-overlap", new GridPoint(2, 2), new GridFootprint(2, 2)), Is.False);
        Assert.That(index.TryAdd("tower-2", new GridPoint(3, 1), GridFootprint.Unit), Is.True);

        var hits = new HashSet<string>(StringComparer.Ordinal);
        index.QueryRegion(new GridRect(0, 0, 5, 5), hits);

        Assert.Multiple(() =>
        {
            Assert.That(index.EntityCount, Is.EqualTo(2));
            Assert.That(index.OccupiedCellCount, Is.EqualTo(5));
            Assert.That(index.TryGetAt(new GridPoint(2, 2), out var found), Is.True);
            Assert.That(found, Is.EqualTo("tower-1"));
            Assert.That(hits, Is.EquivalentTo((string[])["tower-1", "tower-2"]));
            Assert.That(index.Remove("tower-1"), Is.True);
            Assert.That(index.IsOccupied(new GridPoint(2, 2)), Is.False);
        });
    }

    /// <summary>验证 SparseGridIndex 在值类型实体键为 0 时不会将其误判为省略的 ignoreEntity。</summary>
    [Test]
    public void SparseGridIndex_WithIntZeroEntity_Should_RejectOverlapAndSupportExplicitIgnore()
    {
        var index = new SparseGridIndex<int>();
        var cell = new GridPoint(2, 3);
        var rect = new GridRect(2, 3, 1, 1);

        Assert.That(index.TryAdd(0, cell), Is.True);
        Assert.That(index.TryAdd(1, cell), Is.False);

        Assert.Multiple(() =>
        {
            Assert.That(index.EntityCount, Is.EqualTo(1));
            Assert.That(index.OccupiedCellCount, Is.EqualTo(1));
            Assert.That(index.IsAreaFree(rect), Is.False);
            Assert.That(index.IsAreaFree(rect, ignoreEntity: 0), Is.True);
            Assert.That(index.IsAreaFree(rect, ignoreEntity: 1), Is.False);
        });
    }

    /// <summary>验证 CopyOnWriteColumnGrid 克隆共享列且写入后互不影响。</summary>
    [Test]
    public void CopyOnWriteColumnGrid_Should_IsolateMutationsAfterClone()
    {
        var original = new CopyOnWriteColumnGrid<int>(4, 4, defaultValue: 1);
        original[1, 2] = 7;
        var clone = original.Clone();

        clone[1, 2] = 99;
        original[3, 0] = 5;

        Assert.Multiple(() =>
        {
            Assert.That(original[1, 2], Is.EqualTo(7));
            Assert.That(clone[1, 2], Is.EqualTo(99));
            Assert.That(clone[3, 0], Is.EqualTo(1));
            Assert.That(original[3, 0], Is.EqualTo(5));
        });
    }

    /// <summary>验证 FlowFieldWorkspace 多源 BFS、障碍移除后的 OpenRegion 增量传播与平滑流向采样。</summary>
    [Test]
    public void FlowFieldWorkspace_Should_ComputeOpenRegionAndSampleSmoothly()
    {
        var blocked = new bool[5, 5];
        for (var y = 0; y < 5; y++)
        {
            blocked[2, y] = true;
        }

        var workspace = new FlowFieldWorkspace(5, 5);
        workspace.Compute([new GridPoint(0, 2)], (x, y) => !blocked[x, y]);

        Assert.That(workspace.GetDistance(4, 2), Is.EqualTo(FlowFieldWorkspace.UnreachableDistance));

        blocked[2, 2] = false;
        var updated = workspace.OpenRegion(new GridRect(2, 2, 1, 1), (x, y) => !blocked[x, y]);
        var (dx, dy) = workspace.SampleSmoothDirection(3.5f, 2.5f);

        Assert.Multiple(() =>
        {
            Assert.That(updated, Is.GreaterThan(0));
            Assert.That(workspace.GetDistance(4, 2), Is.EqualTo(4));
            Assert.That(dx, Is.LessThan(-0.5f));
            Assert.That(MathF.Abs(dy), Is.LessThan(0.25f));
        });
    }

    /// <summary>验证 OpenRegion 在传入覆盖目标格的宽区域时仍从区域内已有可达格向外传播。</summary>
    [Test]
    public void FlowFieldWorkspace_OpenRegion_Should_SeedFromReachableCellsInsideOpenedRegion()
    {
        var blocked = new bool[3, 1];
        blocked[1, 0] = true;

        var workspace = new FlowFieldWorkspace(3, 1);
        workspace.Compute([new GridPoint(0, 0)], (x, y) => !blocked[x, y]);
        Assert.That(workspace.GetDistance(2, 0), Is.EqualTo(FlowFieldWorkspace.UnreachableDistance));

        blocked[1, 0] = false;
        var updated = workspace.OpenRegion(new GridRect(0, 0, 3, 1), (x, y) => !blocked[x, y]);

        Assert.Multiple(() =>
        {
            Assert.That(updated, Is.EqualTo(2));
            Assert.That(workspace.GetDistance(0, 0), Is.EqualTo(0));
            Assert.That(workspace.GetDistance(1, 0), Is.EqualTo(1));
            Assert.That(workspace.GetDistance(2, 0), Is.EqualTo(2));
        });
    }

    /// <summary>验证 FrameBudgetGovernor 的迟滞降级与持续恢复逻辑。</summary>
    [Test]
    public void FrameBudgetGovernor_Should_DegradeAndRecoverWithHysteresis()
    {
        var gov = new FrameBudgetGovernor(new FrameBudgetOptions
        {
            DegradeThresholdMs = 20.0,
            RecoverThresholdMs = 14.0,
            SmoothingAlpha = 1.0,
            DegradeConsecutiveFrames = 3,
            RecoverConsecutiveFrames = 4,
            MaxDegradationTier = 2,
        });

        Assert.That(gov.RecordFrameMs(25.0), Is.False);
        Assert.That(gov.RecordFrameMs(25.0), Is.False);
        Assert.That(gov.RecordFrameMs(25.0), Is.True);
        Assert.That(gov.CurrentTier, Is.EqualTo(1));

        for (var i = 0; i < 3; i++)
        {
            Assert.That(gov.RecordFrameMs(10.0), Is.False);
        }

        Assert.That(gov.RecordFrameMs(10.0), Is.True);
        Assert.That(gov.CurrentTier, Is.EqualTo(0));
    }

    /// <summary>验证 RunLengthCodec 字节与泛型游程编解码及超限拒绝。</summary>
    [Test]
    public void RunLengthCodec_Should_RoundTripAndRejectMalformedOrOversizedPayloads()
    {
        byte[] raw = [1, 1, 1, 2, 3, 3, 3, 3];
        var encoded = RunLengthCodec.EncodeBytes(raw);
        var ok = RunLengthCodec.TryDecodeBytes(encoded, maxOutputLength: 16, out var decoded, out var err);
        var tooSmall = RunLengthCodec.TryDecodeBytes(encoded, maxOutputLength: 4, out _, out var limitErr);
        var zeroCount = RunLengthCodec.TryDecodeBytes([0, 5], maxOutputLength: 16, out _, out var zeroErr);

        Assert.Multiple(() =>
        {
            Assert.That(ok, Is.True);
            Assert.That(err, Is.Null);
            Assert.That(decoded, Is.EqualTo(raw));
            Assert.That(tooSmall, Is.False);
            Assert.That(limitErr, Is.EqualTo("rle_output_exceeds_limit"));
            Assert.That(zeroCount, Is.False);
            Assert.That(zeroErr, Is.EqualTo("zero_rle_count"));
        });
    }

    /// <summary>验证 SlashCommandRegistry 的引号分词、参数范围校验、别名派发与前缀补全。</summary>
    [Test]
    public void SlashCommandRegistry_Should_TokenizeExecuteValidateAndComplete()
    {
        var registry = new SlashCommandRegistry();
        string? capturedArg = null;
        registry.Register(new SlashCommandDefinition(
            "spawn",
            "/spawn <name> [count]",
            "Spawn an entity",
            args =>
            {
                capturedArg = args[0];
                return SlashCommandResult.Ok($"spawned:{args[0]}");
            },
            aliases: ["sp"],
            minArguments: 1,
            maxArguments: 2));
        registry.Register(new SlashCommandDefinition("speed", "/speed <val>", "Set speed", _ => SlashCommandResult.Ok()));

        var ok = registry.Execute("/sp \"heavy tank\" 2");
        var missingArgs = registry.Execute("/spawn");
        var badQuote = registry.Execute("/spawn \"unterminated");
        var completions = registry.Complete("/sp");

        Assert.Multiple(() =>
        {
            Assert.That(ok.Succeeded, Is.True);
            Assert.That(capturedArg, Is.EqualTo("heavy tank"));
            Assert.That(missingArgs.Succeeded, Is.False);
            Assert.That(badQuote.Succeeded, Is.False);
            Assert.That(completions, Is.EqualTo((string[])["/spawn", "/speed"]));
        });
    }

    /// <summary>验证 RuntimePerformanceMonitorTimingSink 将模拟阶段计时桥接到性能监控快照。</summary>
    [Test]
    public void RuntimePerformanceMonitorTimingSink_Should_ForwardScopeDurationsToMonitor()
    {
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            DetailedScopesEnabled = true,
            AutoLogWarnings = false,
        });
        var sink = new RuntimePerformanceMonitorTimingSink(monitor);

        using (sink.BeginScope("sim.step"))
        {
            sink.RecordDuration("sim.pathfinding", 2.5);
        }

        monitor.RecordFrame(1.0 / 60.0);
        var snapshot = monitor.CaptureSnapshot();

        Assert.Multiple(() =>
        {
            Assert.That(sink.IsActive, Is.True);
            Assert.That(snapshot.Scopes.Any(static s => string.Equals(s.Name, "sim.step", StringComparison.Ordinal)), Is.True);
            Assert.That(snapshot.Scopes.Any(static s => string.Equals(s.Name, "sim.pathfinding", StringComparison.Ordinal) && s.LastMs > 0.0), Is.True);
        });
    }
}
