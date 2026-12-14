// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;

namespace GFramework.Core.Tests.Diagnostics;

/// <summary>
///     验证 <see cref="RuntimePerformanceMonitor" /> 在稳态帧循环中的零托管堆分配契约。
/// </summary>
[TestFixture]
[Category("PerformanceContract")]
[NonParallelizable]
public sealed class RuntimePerformanceAllocationContractTests
{
    /// <summary>
    ///     验证预热后稳态帧循环（含阶段作用域、指标更新与帧提交）分配严格为 0 字节。
    /// </summary>
    [Test]
    public void RecordFrame_SteadyStateWithScopesAndGauges_ShouldAllocateZeroBytes()
    {
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            DetailedScopesEnabled = true,
            GcTrackingEnabled = false,
            SpikeFrameMs = 100.0,
            SevereSpikeFrameMs = 200.0,
            SustainedAvgFrameMs = 100.0,
            ScopeBudgetMs = 100.0,
        });

        for (var i = 0; i < 16; i++)
        {
            using (monitor.BeginScope("sim.step"))
            {
            }

            monitor.SetGauge("render.draw_calls", i);
            monitor.RecordFrame(0.016);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            using (monitor.BeginScope("sim.step"))
            {
            }

            monitor.SetGauge("render.draw_calls", 64);
            monitor.RecordFrame(0.016);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero, "RuntimePerformanceMonitor steady-state loop must allocate 0 bytes.");
    }
}
