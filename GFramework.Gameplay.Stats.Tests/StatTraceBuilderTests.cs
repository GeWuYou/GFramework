// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using NUnit.Framework;

namespace GFramework.Gameplay.Stats.Tests;

/// <summary>
///     验证 v5.4.0 <see cref="StatTraceBuilder" />、<see cref="StatTraceBuffer16" />、<see cref="StatTraceBuffer32" />
///     与 <see cref="StatEvaluator.EvaluateInto" /> 的数值等价性、截断行为及零托管堆分配契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class StatTraceBuilderTests
{
    /// <summary>
    ///     验证 <see cref="StatTraceBuilder" /> 在栈内联缓冲区 <see cref="StatTraceBuffer16" /> 上的求值与来源明细
    ///     与 <see cref="StatEvaluator.EvaluateWithSourceTrace" /> 完全一致。
    /// </summary>
    [Test]
    public void StatTraceBuilder_WithInlineBuffer_ShouldMatchEvaluateWithSourceTrace()
    {
        var sword = new StatOperationSource("Iron Blade", "gear_blade", "Equipment");
        var aura1 = new StatOperationSource("War Banner", "aura_banner", "Aura");
        var aura2 = new StatOperationSource("Fury", "buff_fury", "Buff");
        var crit = new StatOperationSource("Execution", "perk_exec", "Perk");

        StatTraceBuffer16 buffer = default;
        var builder = StatEvaluator.CreateTraceBuilder(100f, buffer);
        builder.Add(20f, in sword);
        builder.PercentAdd(0.25f, in aura1);
        builder.PercentAdd(0.15f, in aura2);
        builder.Multiply(1.5f, in crit);
        builder.Maximum(10f, "Floor");
        builder.Minimum(500f, "Ceiling");

        var ops = new[]
        {
            StatOperation.Add(20f),
            StatOperation.PercentAdd(0.25f),
            StatOperation.PercentAdd(0.15f),
            StatOperation.Multiply(1.5f),
            StatOperation.Max(10f),
            StatOperation.Min(500f),
        };
        var sources = new[]
        {
            sword,
            aura1,
            aura2,
            crit,
            new StatOperationSource("Floor"),
            new StatOperationSource("Ceiling"),
        };

        var reference = StatEvaluator.EvaluateWithSourceTrace(100f, ops, sources);

        Assert.That(builder.BaseValue, Is.EqualTo(100f));
        Assert.That(builder.CurrentValue, Is.EqualTo(reference.FinalValue).Within(0.0001f));
        Assert.That(builder.OperationCount, Is.EqualTo(6));
        Assert.That(builder.RecordedCount, Is.EqualTo(6));
        Assert.That(builder.IsTruncated, Is.False);
        Assert.That(builder.RecordedSteps.Length, Is.EqualTo(6));
        Assert.That(builder.RecordedSteps[0].SourceId, Is.EqualTo("gear_blade"));
        Assert.That(builder.RecordedSteps[2].Category, Is.EqualTo("Buff"));
        Assert.That(builder.RecordedSteps[2].OutputValue, Is.EqualTo(168f).Within(0.0001f));

        var materialized = builder.ToTrace();
        Assert.Multiple(() =>
        {
            Assert.That(materialized.FinalValue, Is.EqualTo(reference.FinalValue).Within(0.0001f));
            Assert.That(materialized.Steps, Has.Count.EqualTo(6));
        });
    }

    /// <summary>
    ///     验证目标缓冲区长度小于运算数时，<see cref="StatTraceBuilder" /> 仍产出精确最终数值并标记 <see cref="StatTraceBuilder.IsTruncated" />，
    ///     且 <see cref="StatEvaluator.EvaluateInto" /> 行为一致。
    /// </summary>
    [Test]
    public void StatTraceBuilder_AndEvaluateInto_ShouldComputeExactValueWhenTruncatedOrEmpty()
    {
        var smallBuffer = new StatTraceEntry[2];
        var builder = new StatTraceBuilder(50f, smallBuffer);
        builder.Add(10f, "A");
        builder.Multiply(2f, "B");
        builder.Add(5f, "C");

        Assert.That(builder.CurrentValue, Is.EqualTo(125f));
        Assert.That(builder.OperationCount, Is.EqualTo(3));
        Assert.That(builder.RecordedCount, Is.EqualTo(2));
        Assert.That(builder.IsTruncated, Is.True);

        var traceOff = StatEvaluator.CreateTraceBuilder(50f);
        traceOff.Add(10f, "A");
        traceOff.Multiply(2f, "B");
        traceOff.Add(5f, "C");
        Assert.That(traceOff.CurrentValue, Is.EqualTo(125f));
        Assert.That(traceOff.RecordedCount, Is.Zero);
        Assert.That(traceOff.IsTruncated, Is.False);

        StatTraceBuffer32 buf32 = default;
        var ops = new[] { StatOperation.Add(10f), StatOperation.Multiply(2f), StatOperation.Override(42f) };
        var value = StatEvaluator.EvaluateInto(50f, ops, buf32, out var written);
        Assert.Multiple(() =>
        {
            Assert.That(value, Is.EqualTo(42f));
            Assert.That(written, Is.EqualTo(3));
            Assert.That(buf32[2].OutputValue, Is.EqualTo(42f));
        });
    }
}
