// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using System.Text.Json.Serialization;
using GFramework.Core.Time;
using GFramework.Gameplay.Common;
using GFramework.Gameplay.Grid;

namespace GFramework.Core.Tests.Time;

/// <summary>验证独立规则组件在帧分割、积压和批次边界上的可观察语义。</summary>
[TestFixture]
[Category("Unit")]
public sealed class SimulationTests
{
    /// <summary>校验内嵌数据使用调用方提供的数值策略，并传播业务校验异常。</summary>
    [Test]
    public void EmbeddedJson_RespectsCallerOptionsAndValidation()
    {
        var assembly = typeof(SimulationTests).Assembly;
        const string resource = "Tests.Rules.json";
        var options = new JsonSerializerOptions { NumberHandling = JsonNumberHandling.AllowReadingFromString };
        Assert.Throws<JsonException>(() => EmbeddedRules.ReadJson<Dictionary<string, int>>(assembly, resource));
        var observed = 0;
        var received = EmbeddedRules.ReadJson<Dictionary<string, int>>(assembly, resource, options,
            data => observed = data["steps"]);
        Assert.That(received["steps"], Is.EqualTo(20));
        Assert.That(observed, Is.EqualTo(20));
        var error = new InvalidOperationException("rule rejected");
        Assert.That(Assert.Throws<InvalidOperationException>(() =>
            EmbeddedRules.ReadJson<Dictionary<string, int>>(assembly, resource, options, _ => throw error)), Is.SameAs(error));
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
}
