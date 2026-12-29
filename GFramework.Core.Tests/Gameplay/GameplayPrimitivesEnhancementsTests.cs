// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Gameplay.Timing;
using GFramework.Gameplay.Common;
using GFramework.Gameplay.Grid;
using NUnit.Framework;

namespace GFramework.Core.Tests.Gameplay;

/// <summary>
///     验证 <see cref="DeterministicStateHasher" />、<see cref="DeterministicRandom.Fork" /> /
///     <see cref="DeterministicRandom.Derive" />、<see cref="BoundedExpressionEvaluator" /> 自定义函数与语法校验、
///     <see cref="GridVisibilityMask" /> 浮点半径视野与圆形揭示、<see cref="UniformSpatialHashGrid{TItem}" /> 零分配查询与 FIFO 序、
///     以及 <see cref="TimedEffectTracker{TKey}" /> 层数调整与周期衰减策略。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GameplayPrimitivesEnhancementsTests
{
    /// <summary>验证 DeterministicStateHasher 的跨类型确定性、-0.0/NaN 规范化与字符串边界防碰撞。</summary>
    [Test]
    public void DeterministicStateHasher_Should_ProduceStableCanonicalHashes()
    {
        DeterministicStateHasher fromDefault = default;
        var fromCtor = new DeterministicStateHasher();
        var h1 = HashSampleState(-0.0f, -0.0d, "ab", "c");
        var h2 = HashSampleState(+0.0f, +0.0d, "ab", "c");
        var hBoundary = HashSampleState(0.0f, 0.0d, "a", "bc");

        var hNull = new DeterministicStateHasher();
        hNull.Add((string?)null);
        var hEmpty = new DeterministicStateHasher();
        hEmpty.Add(string.Empty);

        var hNanA = new DeterministicStateHasher();
        hNanA.Add(float.NaN);
        var hNanB = new DeterministicStateHasher();
        hNanB.Add(BitConverter.UInt32BitsToSingle(0x7FC01234u));

        Assert.Multiple(() =>
        {
            Assert.That(fromDefault.Value, Is.EqualTo(fromCtor.Value));
            Assert.That(h1.Value, Is.EqualTo(h2.Value));
            Assert.That(h1.Value, Is.Not.EqualTo(hBoundary.Value));
            Assert.That(hNull.Value, Is.Not.EqualTo(hEmpty.Value));
            Assert.That(hNanA.Value, Is.EqualTo(hNanB.Value));
        });

        h1.Reset();
        Assert.That(h1.Value, Is.EqualTo(DeterministicStateHasher.OffsetBasis));
    }

    private static DeterministicStateHasher HashSampleState(float f, double d, string first, string second)
    {
        var hasher = new DeterministicStateHasher();
        hasher.Add(42);
        hasher.Add(-99L);
        hasher.Add(0xDEADBEEFUL);
        hasher.Add(f);
        hasher.Add(d);
        hasher.Add(true);
        hasher.Add(first.AsSpan());
        hasher.Add(second.AsSpan());
        return hasher;
    }

    /// <summary>验证 DeterministicRandom.Fork 与 Derive 派生顺序无关、不改变父状态且彼此统计独立。</summary>
    [Test]
    public void DeterministicRandom_ForkAndDerive_Should_BePureOrderIndependentAndDistinct()
    {
        var parentA = new DeterministicRandom(123456789UL);
        var parentB = new DeterministicRandom(123456789UL);

        var lootA = parentA.Derive("loot");
        var mapA = parentA.Derive("map");
        var chunkA = parentA.Fork(42UL);

        // 以相反顺序派生应产生完全一致的子流，且父流状态不受影响。
        var chunkB = parentB.Fork(42UL);
        var mapB = parentB.Derive("map");
        var lootB = parentB.Derive("loot");

        Assert.Multiple(() =>
        {
            Assert.That(parentA.NextUInt64(), Is.EqualTo(parentB.NextUInt64()));
            Assert.That(lootA.NextUInt64(), Is.EqualTo(lootB.NextUInt64()));
            Assert.That(mapA.NextUInt64(), Is.EqualTo(mapB.NextUInt64()));
            Assert.That(chunkA.NextUInt64(), Is.EqualTo(chunkB.NextUInt64()));
            Assert.That(lootA.NextUInt64(), Is.Not.EqualTo(mapA.NextUInt64()));
            Assert.That(chunkA.NextUInt64(), Is.Not.EqualTo(parentA.Fork(43UL).NextUInt64()));
            Assert.That(() => parentA.Derive(null!), Throws.TypeOf<ArgumentNullException>());
        });
    }

    /// <summary>验证 BoundedExpressionEvaluator 支持自定义数值函数、字符串参数函数与短路求值。</summary>
    [Test]
    public void BoundedExpressionEvaluator_CustomFunctions_Should_EvaluateAndShortCircuit()
    {
        var tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "fire", "elite" };
        var stringCalls = 0;

        double? StringFunc(string name, ReadOnlySpan<string> args)
        {
            stringCalls++;
            if (string.Equals(name, "hasTag", StringComparison.OrdinalIgnoreCase) && args.Length == 1)
            {
                return tags.Contains(args[0]) ? 1.0 : 0.0;
            }

            if (string.Equals(name, "hasAllTags", StringComparison.OrdinalIgnoreCase) && args.Length == 2)
            {
                return tags.Contains(args[0]) && tags.Contains(args[1]) ? 1.0 : 0.0;
            }

            return null;
        }

        var resolvers = new BoundedExpressionResolvers
        {
            VariableResolver = static name => string.Equals(name, "atk", StringComparison.Ordinal) ? 5.0 : null,
            FunctionResolver = ResolveCustomNumericFunction,
            StringFunctionResolver = StringFunc,
        };

        var evalOk = BoundedExpressionEvaluator.TryEvaluateWithResolvers(
            "hasAllTags('fire', \"elite\") ? pow2(atk) + sum3(1, 2, 3) : 0",
            out var result,
            out var evalErr,
            resolvers);
        var defaultOk = BoundedExpressionEvaluator.TryEvaluate("1 + 2", out var defaultResult, out _, default);

        var callsBeforeShortCircuit = stringCalls;
        var shortCircuit = BoundedExpressionEvaluator.Evaluate(
            "false && hasTag(\"fire\")",
            variableResolver: null,
            ResolveCustomNumericFunction,
            StringFunc);

        Assert.Multiple(() =>
        {
            Assert.That(evalOk, Is.True);
            Assert.That(evalErr, Is.Null);
            Assert.That(result, Is.EqualTo(31.0).Within(1e-9));
            Assert.That(defaultOk, Is.True);
            Assert.That(defaultResult, Is.EqualTo(3.0).Within(1e-9));
            Assert.That(shortCircuit, Is.EqualTo(0.0));
            Assert.That(stringCalls, Is.EqualTo(callsBeforeShortCircuit));
        });
    }

    /// <summary>验证 BoundedExpressionEvaluator.TryValidate 校验语法、自定义函数开关与括号匹配。</summary>
    [Test]
    public void BoundedExpressionEvaluator_TryValidate_Should_CheckSyntaxAndFunctionPolicy()
    {
        var validCustom = BoundedExpressionEvaluator.TryValidate("hasTag(\"fire\") ? pow2(x) : 1 / y", out var err1);
        var invalidBuiltInOnly = BoundedExpressionEvaluator.TryValidate("pow2(x)", out var err2, allowCustomFunctions: false);
        var invalidSyntax = BoundedExpressionEvaluator.TryValidate("hasTag(\"unterminated)", out var err3);
        var invalidParens = BoundedExpressionEvaluator.TryValidate("(1 + 2", out var err4);

        Assert.Multiple(() =>
        {
            Assert.That(validCustom, Is.True);
            Assert.That(err1, Is.Null);
            Assert.That(invalidBuiltInOnly, Is.False);
            Assert.That(err2, Is.Not.Null);
            Assert.That(invalidSyntax, Is.False);
            Assert.That(err3, Is.Not.Null);
            Assert.That(invalidParens, Is.False);
            Assert.That(err4, Is.Not.Null);
        });
    }

    private static double? ResolveCustomNumericFunction(string name, ReadOnlySpan<double> args)
    {
        if (string.Equals(name, "pow2", StringComparison.OrdinalIgnoreCase) && args.Length == 1)
        {
            return args[0] * args[0];
        }

        if (string.Equals(name, "sum3", StringComparison.OrdinalIgnoreCase) && args.Length == 3)
        {
            return args[0] + args[1] + args[2];
        }

        return null;
    }

    /// <summary>验证 GridVisibilityMask 的浮点半径 FOV 边界精确性、遮挡生效与浮点圆心圆形揭示。</summary>
    [Test]
    public void GridVisibilityMask_FloatRadiusFovAndCircle_Should_RespectExactEuclideanBoundary()
    {
        var mask = new GridVisibilityMask(15, 15);
        var origin = new GridPoint(7, 7);

        // 半径 3.5 => r^2 = 12.25：(3, 1) 距离平方 10 <= 12.25 应可见；(3, 2) 距离平方 13 > 12.25 不可见；(4, 0) 距离平方 16 不可见。
        // 在 (7, 5) 放置不透明墙体阻挡正上方 (7, 4)。
        mask.RevealFieldOfView(origin, 3.5f, static (x, y) => x == 7 && y == 5);

        Assert.Multiple(() =>
        {
            Assert.That(mask.IsVisible(7, 7), Is.True);
            Assert.That(mask.IsVisible(10, 8), Is.True);   // dx=3, dy=1 => 10 <= 12.25
            Assert.That(mask.IsVisible(10, 9), Is.False);  // dx=3, dy=2 => 13 > 12.25
            Assert.That(mask.IsVisible(11, 7), Is.False);  // dx=4, dy=0 => 16 > 12.25
            Assert.That(mask.IsVisible(7, 5), Is.True);    // 可见墙体表面
            Assert.That(mask.IsVisible(7, 4), Is.False);   // 被墙体遮挡
        });

        mask.BeginFrame();
        // 以 (5.5, 5.5) 为圆心、半径 1.0 仅覆盖周围 4 个格角：(5,5)、(6,5)、(5,6)、(6,6)。
        mask.RevealCircle(5.5f, 5.5f, 1.0f);
        Assert.Multiple(() =>
        {
            Assert.That(mask.IsVisible(5, 5), Is.True);
            Assert.That(mask.IsVisible(6, 5), Is.True);
            Assert.That(mask.IsVisible(5, 6), Is.True);
            Assert.That(mask.IsVisible(6, 6), Is.True);
            Assert.That(mask.IsVisible(4, 5), Is.False);
            Assert.That(mask.IsVisible(7, 5), Is.False);
        });
    }

    /// <summary>验证 UniformSpatialHashGrid 的零分配 Visitor/Span 半径查询与单格确定性 FIFO 顺序。</summary>
    [Test]
    public void UniformSpatialHashGrid_VisitorAndSpanQueryRadius_Should_PreserveDeterministicFifoOrder()
    {
        var grid = new UniformSpatialHashGrid<int>(cellSize: 32f, bucketCount: 64, initialCapacity: 32);
        // 同一单元格内依次插入 1, 2, 3, 4，另在远端放入超出半径的干扰项触发桶查询路径。
        grid.Insert(1, 10f, 10f);
        grid.Insert(2, 12f, 11f);
        grid.Insert(3, 14f, 12f);
        grid.Insert(4, 15f, 13f);
        grid.Insert(99, 500f, 500f);

        var visited = new List<int>();
        var visitorCount = grid.QueryRadius(12f, 11f, 16f, item => visited.Add(item));

        Span<int> smallBuffer = stackalloc int[2];
        var spanCount = grid.QueryRadius(12f, 11f, 16f, smallBuffer);
        var smallCaptured = smallBuffer.ToArray();

        Span<int> fullBuffer = stackalloc int[8];
        var fullCount = grid.QueryRadius(12f, 11f, 16f, fullBuffer);
        var fullCaptured = fullBuffer[..fullCount].ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(visitorCount, Is.EqualTo(4));
            Assert.That(visited, Is.EqualTo([1, 2, 3, 4]));
            Assert.That(spanCount, Is.EqualTo(2));
            Assert.That(smallCaptured, Is.EqualTo([1, 2]));
            Assert.That(fullCount, Is.EqualTo(4));
            Assert.That(fullCaptured, Is.EqualTo([1, 2, 3, 4]));
        });
    }

    /// <summary>验证 TimedEffectTracker 的 TryAdjustStacks 动态层数调整、DecayStacksOnTick 周期逐层衰减与快照往返。</summary>
    [Test]
    public void TimedEffectTracker_TryAdjustStacksAndDecayStacksOnTick_Should_WorkAndRoundTrip()
    {
        var tracker = new TimedEffectTracker<string>(StringComparer.Ordinal);
        tracker.Apply("shield", durationSeconds: 10.0, TimedEffectStackPolicy.AddStackAndRefresh, stacks: 2, maxStacks: 4);

        Assert.Multiple(() =>
        {
            Assert.That(tracker.TryAdjustStacks("missing", 1, out var missingStacks), Is.False);
            Assert.That(missingStacks, Is.Zero);

            Assert.That(tracker.TryAdjustStacks("shield", 5, out var clampedStacks), Is.True);
            Assert.That(clampedStacks, Is.EqualTo(4));

            Assert.That(tracker.TryAdjustStacks("shield", -2, out var reducedStacks), Is.True);
            Assert.That(reducedStacks, Is.EqualTo(2));

            Assert.That(tracker.TryAdjustStacks("shield", -2, out var depletedStacks), Is.True);
            Assert.That(depletedStacks, Is.Zero);
            Assert.That(tracker.HasEffect("shield"), Is.False);
        });

        tracker.Apply("bleed", durationSeconds: 10.0, TimedEffectStackPolicy.DecayStacksOnTick, stacks: 3, maxStacks: 5, intervalSeconds: 1.0);
        var ticks = new List<int>();
        var expired = new List<string>();

        // 推进 1.5 秒：触发第 1 次 tick（报告 3 层），随后自动衰减为 2 层。
        var expiredStep1 = tracker.Tick(1.5, (_, s) => ticks.Add(s), key => expired.Add(key));
        Assert.Multiple(() =>
        {
            Assert.That(expiredStep1, Is.Zero);
            Assert.That(ticks, Is.EqualTo([3]));
            Assert.That(tracker.GetStacks("bleed"), Is.EqualTo(2));
        });

        // 捕获并恢复快照，确认 DecayStacksOnTick 策略标志无损保留。
        var snapshot = tracker.CaptureState();
        var restored = new TimedEffectTracker<string>(StringComparer.Ordinal);
        restored.RestoreState(snapshot);

        // 再推进 5.0 秒：应依次在 2 层、1 层触发 2 次 tick 后衰减至 0 并提前过期，不再产生多余 tick。
        var expiredStep2 = restored.Tick(5.0, (_, s) => ticks.Add(s), key => expired.Add(key));
        Assert.Multiple(() =>
        {
            Assert.That(expiredStep2, Is.EqualTo(1));
            Assert.That(ticks, Is.EqualTo([3, 2, 1]));
            Assert.That(expired, Is.EqualTo(["bleed"]));
            Assert.That(restored.HasEffect("bleed"), Is.False);
        });
    }

    /// <summary>验证超大有限浮点半径在 FOV 与圆形揭示中不会触发整数转换溢出。</summary>
    [Test]
    public void GridVisibilityMask_LargeFiniteRadius_Should_RevealEntireSmallGridWithoutOverflow()
    {
        var normalFov = new GridVisibilityMask(3, 3);
        var hugeFov = new GridVisibilityMask(3, 3);
        normalFov.RevealFieldOfView(new GridPoint(1, 1), 1024f, static (_, _) => false);
        hugeFov.RevealFieldOfView(new GridPoint(1, 1), 2147483648f, static (_, _) => false);

        var normalCircle = new GridVisibilityMask(3, 3);
        var hugeCircle = new GridVisibilityMask(3, 3);
        normalCircle.RevealCircle(1f, 1f, 1024f);
        hugeCircle.RevealCircle(1f, 1f, 2147483648f);

        Assert.Multiple(() =>
        {
            for (var y = 0; y < 3; y++)
            {
                for (var x = 0; x < 3; x++)
                {
                    Assert.That(hugeFov.IsVisible(x, y), Is.EqualTo(normalFov.IsVisible(x, y)));
                    Assert.That(hugeFov.IsVisible(x, y), Is.True);
                    Assert.That(hugeCircle.IsVisible(x, y), Is.EqualTo(normalCircle.IsVisible(x, y)));
                    Assert.That(hugeCircle.IsVisible(x, y), Is.True);
                }
            }
        });
    }

    /// <summary>验证超大层数叠加不发生整数溢出，且周期回调中重建同键效果不会被旧周期衰减误移除。</summary>
    [Test]
    public void TimedEffectTracker_LargeStackAdditionAndCallbackReapply_Should_StayConsistent()
    {
        var tracker = new TimedEffectTracker<string>(StringComparer.Ordinal);
        tracker.Apply("burn", durationSeconds: 5.0, TimedEffectStackPolicy.DecayStacksOnTick, stacks: 1, maxStacks: 3, intervalSeconds: 1.0);
        tracker.Apply("burn", durationSeconds: 5.0, TimedEffectStackPolicy.DecayStacksOnTick, stacks: int.MaxValue, maxStacks: 3, intervalSeconds: 1.0);
        Assert.That(tracker.GetStacks("burn"), Is.EqualTo(3));

        var expiredKeys = new List<string>();
        var expiredCount = tracker.Tick(
            1.1,
            onPeriodicTick: (key, _) =>
            {
                tracker.Remove(key);
                tracker.Apply(key, durationSeconds: 5.0, TimedEffectStackPolicy.DecayStacksOnTick, stacks: 1, maxStacks: 3, intervalSeconds: 1.0);
            },
            onExpired: expiredKeys.Add);

        Assert.Multiple(() =>
        {
            Assert.That(expiredCount, Is.Zero);
            Assert.That(expiredKeys, Is.Empty);
            Assert.That(tracker.HasEffect("burn"), Is.True);
            Assert.That(tracker.GetStacks("burn"), Is.EqualTo(1));
        });
    }
}
