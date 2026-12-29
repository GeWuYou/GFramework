// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using System.Text.Json.Serialization;
using GFramework.Gameplay.Timing;
using GFramework.Gameplay.Common;
using GFramework.Gameplay.Grid;

namespace GFramework.Core.Tests.Time;

/// <summary>验证独立规则组件在帧分割、积压和批次边界上的可观察语义。</summary>
[TestFixture]
[Category("Unit")]
public sealed partial class SimulationTests
{
    [JsonSerializable(typeof(Dictionary<string, int>))]
    private sealed partial class StrictSimulationJsonContext : JsonSerializerContext;

    [JsonSourceGenerationOptions(NumberHandling = JsonNumberHandling.AllowReadingFromString)]
    [JsonSerializable(typeof(Dictionary<string, int>))]
    private sealed partial class LenientSimulationJsonContext : JsonSerializerContext;

    /// <summary>校验内嵌数据使用调用方提供的源生成 JsonTypeInfo 数值策略，并传播业务校验异常。</summary>
    [Test]
    public void EmbeddedJson_RespectsCallerOptionsAndValidation()
    {
        var assembly = typeof(SimulationTests).Assembly;
        const string resource = "Tests.Rules.json";
        Assert.Throws<JsonException>(() => EmbeddedRules.ReadJson(
            assembly,
            resource,
            StrictSimulationJsonContext.Default.DictionaryStringInt32));
        var observed = 0;
        var received = EmbeddedRules.ReadJson(
            assembly,
            resource,
            LenientSimulationJsonContext.Default.DictionaryStringInt32,
            data => observed = data["steps"]);
        Assert.That(received["steps"], Is.EqualTo(20));
        Assert.That(observed, Is.EqualTo(20));
        var error = new InvalidOperationException("rule rejected");
        Assert.That(Assert.Throws<InvalidOperationException>(() =>
            EmbeddedRules.ReadJson(
                assembly,
                resource,
                LenientSimulationJsonContext.Default.DictionaryStringInt32,
                _ => throw error)), Is.SameAs(error));
    }

    /// <summary>整步附近不因分帧顺序少执行一步。</summary>
    /// <param name="delta">帧长（秒）。</param>
    /// <param name="expected">应执行的模拟步数。</param>
    [TestCase(0.15, 3)]
    [TestCase(1.0, 20)]
    [TestCase(0.149999, 2)]
    public void Advance_UsesStableBoundaries(double delta, int expected)
    {
        var clock = new FixedTimestepClock(0.05, 20);
        Assert.That(clock.Advance(delta), Is.EqualTo(expected));
        var callbacks = 0;
        clock.Reset();
        clock.Advance(delta, _ => callbacks++);
        Assert.That(callbacks, Is.EqualTo(expected));
    }

    /// <summary>暂停后可以保存整步积压，恢复后可提前结束。</summary>
    [Test]
    public void Capture_RestoresBacklog()
    {
        var clock = new FixedTimestepClock();
        clock.Advance(0.25, _ => clock.IsPaused = clock.TotalSteps == 2);
        var restored = new FixedTimestepClock();
        restored.RestoreState(clock.CaptureState());
        Assert.That(restored.IsPaused, Is.True);
        restored.IsPaused = false;
        Assert.That(restored.AdvanceWhile(0.05, _ => false), Is.EqualTo(1));
        Assert.That(restored.Advance(0.05), Is.EqualTo(4));
    }

    /// <summary>回调中切换状态时新余额归下一次推进所有。</summary>
    [Test]
    public void Advance_DoesNotOverwriteRestoredTime()
    {
        var clock = new FixedTimestepClock(0.125);
        var restored = new FixedTimestepState(1, 0.5, 1, IsPaused: false, 0.125);
        Assert.That(clock.Advance(0.25, _ => clock.RestoreState(restored)), Is.EqualTo(1));
        Assert.That(clock.CaptureState(), Is.EqualTo(restored));
    }

    /// <summary>校验保留一帧、零输入和先钳制再倍速。</summary>
    [Test]
    public void Advance_RespectsPolicies()
    {
        var clock = new FixedTimestepClock(new FixedTimestepOptions
        {
            Overflow = FixedTimestepOverflow.KeepOneStep,
            DrainOnZeroDelta = true,
        });
        Assert.That(clock.Advance(1), Is.EqualTo(5));
        Assert.That(clock.Advance(0), Is.EqualTo(1));
        var fast = new FixedTimestepClock(new FixedTimestepOptions
        {
            MaxDeltaSeconds = 0.25,
            MaxStepsPerAdvance = 20,
        })
        {
            TimeScale = 3,
        };
        Assert.That(fast.Advance(2), Is.EqualTo(15));
        var bounded = new FixedTimestepClock(new FixedTimestepOptions
        {
            Overflow = FixedTimestepOverflow.ClampBeforeAdvance,
            MaxStepsPerAdvance = 8,
        });
        Assert.That(bounded.Advance(0.42), Is.EqualTo(8));
        Assert.That(bounded.Accumulator, Is.Zero);
    }

    /// <summary>规则层不依赖引擎且提取的批次不受源列表改变影响。</summary>
    [Test]
    public void Rules_DrainOrderedNeighbors()
    {
        var points = new GridPoint[4];
        var origin = new GridPoint(3, 2);
        origin.WriteNeighbors(points);
        var queue = points.ToList();
        var batch = EventBuffer.Drain(queue);
        queue.Add(origin);
        Assert.That(batch, Is.EqualTo(points));
        Assert.That(points.All(p => origin.ManhattanTo(p) == 1), Is.True);
        Assert.That(origin.ChebyshevTo(default), Is.EqualTo(3));
        Assert.That(origin.DistanceSquaredTo(default), Is.EqualTo(13));
        Assert.Throws<System.IO.InvalidDataException>(() => EmbeddedRules.ReadBytes(GetType().Assembly, "absent"));
    }

    /// <summary>验证洗牌袋无放回抽取、跨轮防连重及确定性重置语义。</summary>
    [Test]
    public void ShuffleBag_Should_DealAllItemsWithoutConsecutiveRepeatAndResetDeterministically()
    {
        Assert.Throws<ArgumentException>(() => _ = new ShuffleBag<int>([]));

        var bag = new ShuffleBag<string>(["A", "B", "C", "D"], seed: 42UL, avoidConsecutiveRepeat: true);
        var firstRun = new List<string>();
        string? previous = null;
        for (var i = 0; i < 40; i++)
        {
            var next = bag.Next();
            if (previous is not null)
            {
                Assert.That(next, Is.Not.EqualTo(previous));
            }

            firstRun.Add(next);
            previous = next;
        }

        // 每一轮 4 个元素均为完整排列。
        for (var round = 0; round < 10; round++)
        {
            var slice = firstRun.Skip(round * 4).Take(4).Order(StringComparer.Ordinal).ToArray();
            Assert.That(slice, Is.EqualTo((string[])["A", "B", "C", "D"]));
        }

        bag.Reset();
        var secondRun = Enumerable.Range(0, 40).Select(_ => bag.Next()).ToList();
        Assert.That(secondRun, Is.EqualTo(firstRun));

        // 含重复权重的抽取袋 [A, A, B] 在跨轮边界也应优先避开与上一轮末项相同的值。
        var weighted = new ShuffleBag<string>(["A", "A", "B"], seed: 7UL, avoidConsecutiveRepeat: true);
        string? roundEnd = null;
        for (var round = 0; round < 30; round++)
        {
            var first = weighted.Next();
            var mid = weighted.Next();
            var last = weighted.Next();
            if (roundEnd is not null)
            {
                Assert.That(first, Is.Not.EqualTo(roundEnd));
            }

            _ = mid;
            roundEnd = last;
        }
    }

    /// <summary>验证跨进程确定性种子派生与可序列化状态 PRNG 的无损恢复。</summary>
    [Test]
    public void DeterministicSeedAndRandom_Should_BeStableAndSupportStateSnapshotRestore()
    {
        var s1 = DeterministicSeed.FromString("sector-alpha");
        var s2 = DeterministicSeed.FromString("sector-alpha");
        var s3 = DeterministicSeed.FromString("sector-beta");
        Assert.Multiple(() =>
        {
            Assert.That(s1, Is.EqualTo(s2));
            Assert.That(s1, Is.Not.EqualTo(s3));
            Assert.That(DeterministicSeed.Combine(s1, 1, 2), Is.EqualTo(DeterministicSeed.Combine(s1, 1, 2)));
            Assert.That(DeterministicSeed.Combine(s1, "loot", 3), Is.Not.EqualTo(DeterministicSeed.Combine(s1, "enemy", 3)));
            Assert.That(DeterministicSeed.Combine64(100UL, 1UL, 2UL), Is.EqualTo(DeterministicSeed.Combine64(100UL, 1UL, 2UL)));
        });

        var rng = new DeterministicRandom(12345);
        for (var i = 0; i < 10; i++)
        {
            var n = rng.NextInt(10, 20);
            Assert.That(n, Is.InRange(10, 19));
            Assert.That(rng.NextSingle(), Is.InRange(0f, 1f).And.LessThan(1f));
            Assert.That(rng.NextDouble(), Is.InRange(0.0, 1.0).And.LessThan(1.0));
        }

        var snapshot = rng.CaptureState();
        var expected = Enumerable.Range(0, 8).Select(_ => rng.NextUInt64()).ToArray();
        var restored = new DeterministicRandom(snapshot);
        var actual = Enumerable.Range(0, 8).Select(_ => restored.NextUInt64()).ToArray();
        Assert.That(actual, Is.EqualTo(expected));
    }
}
