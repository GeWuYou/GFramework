// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using NUnit.Framework;

namespace GFramework.Gameplay.Stats.Tests;

/// <summary>
///     验证 <see cref="StatTraceBuilder" /> 配合 <see cref="StatTraceBuffer16" /> 在连续千次带来源追踪求值中保持 0 字节托管堆分配。
/// </summary>
[TestFixture]
[Category("PerformanceContract")]
[NonParallelizable]
public sealed class StatTraceBuilderAllocationContractTests
{
    /// <summary>
    ///     验证使用栈内联 <see cref="StatTraceBuffer16" /> 执行 1,000 次带来源追踪的流式数值求值产生 0 字节托管堆分配。
    /// </summary>
    [Test]
    public void StatTraceBuilder_WithStackInlineBuffer_ShouldAllocateZeroBytes()
    {
        var sourceA = new StatOperationSource("Base", "src_a", "Equipment");
        var sourceB = new StatOperationSource("Buff", "src_b", "Buff");
        var sourceC = new StatOperationSource("Mult", "src_c", "Aura");

        // 预热 JIT。
        var checksum = RunSingleEvaluation(in sourceA, in sourceB, in sourceC);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            checksum += RunSingleEvaluation(in sourceA, in sourceB, in sourceC);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Multiple(() =>
        {
            Assert.That(checksum, Is.GreaterThan(0f));
            Assert.That(allocated, Is.Zero, "StatTraceBuilder with StatTraceBuffer16 must allocate 0 bytes.");
        });
    }

    private static float RunSingleEvaluation(
        in StatOperationSource sourceA,
        in StatOperationSource sourceB,
        in StatOperationSource sourceC)
    {
        StatTraceBuffer16 buffer = default;
        var builder = StatEvaluator.CreateTraceBuilder(100f, buffer);
        builder.Add(25f, in sourceA);
        builder.PercentAdd(0.2f, in sourceB);
        builder.Multiply(1.1f, in sourceC);
        builder.Maximum(1f);
        return builder.CurrentValue + builder.RecordedSteps[2].OutputValue;
    }
}
