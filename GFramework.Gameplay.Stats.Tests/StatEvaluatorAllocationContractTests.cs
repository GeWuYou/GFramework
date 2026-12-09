// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using NUnit.Framework;

namespace GFramework.Gameplay.Stats.Tests;

/// <summary>
///     验证 <see cref="StatEvaluator.Evaluate" /> 在预分配只读跨度上的零托管堆分配契约。
/// </summary>
[TestFixture]
[Category("PerformanceContract")]
[NonParallelizable]
public sealed class StatEvaluatorAllocationContractTests
{
    /// <summary>
    ///     验证 <see cref="StatEvaluator.Evaluate" /> 在连续 1,000 次求值中保持 0 字节托管堆分配。
    /// </summary>
    [Test]
    public void StatEvaluator_EvaluateSpan_ShouldAllocateZeroBytes()
    {
        var operations = new StatOperation[16];
        for (var i = 0; i < operations.Length; i++)
        {
            operations[i] = (i % 4) switch
            {
                0 => new StatOperation(StatOperationKind.Add, 2.5f),
                1 => new StatOperation(StatOperationKind.Multiply, 1.05f),
                2 => new StatOperation(StatOperationKind.Maximum, 10f),
                _ => new StatOperation(StatOperationKind.Minimum, 50_000f),
            };
        }

        var warmup = StatEvaluator.Evaluate(100f, operations);
        var checksum = warmup;

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            checksum += StatEvaluator.Evaluate(100f, operations);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Multiple(() =>
        {
            Assert.That(checksum, Is.GreaterThan(0f));
            Assert.That(allocated, Is.Zero, "StatEvaluator.Evaluate over ReadOnlySpan must allocate 0 bytes.");
        });
    }
}
