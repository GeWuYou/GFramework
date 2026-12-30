// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;
using GFramework.Gameplay.Timing;

namespace GFramework.Core.Tests.Performance;

/// <summary>
///     验证 <see cref="TimedEffectTracker{TKey, TMetadata}.Tick" /> 在稳态连续步进下维持 0 字节托管堆分配契约。
/// </summary>
[TestFixture]
[Category("PerformanceContract")]
[NonParallelizable]
public sealed class TimedEffectMetadataAllocationTests
{
    /// <summary>
    ///     验证携带值类型元数据的 <see cref="TimedEffectTracker{TKey, TMetadata}" /> 连续推进 1,000 帧产生 0 字节托管堆分配。
    /// </summary>
    [Test]
    public void TimedEffectTrackerWithMetadata_SteadyStateTick_ShouldAllocateZeroBytes()
    {
        var tracker = new TimedEffectTracker<int, EffectMeta>();
        for (var i = 0; i < 8; i++)
        {
            tracker.Apply(
                key: i,
                durationSeconds: 1000.0,
                metadata: new EffectMeta(i + 1, 1.5f),
                policy: TimedEffectStackPolicy.DecayStacksOnTick,
                stacks: 5,
                maxStacks: 10,
                intervalSeconds: 0.5,
                minStacksAfterDecay: 1);
        }

        var collector = new TickCollector();
        Action<int, int, EffectMeta> onTick = collector.OnTick;
        Action<int, EffectMeta> onExpired = TickCollector.OnExpired;

        // 预热内部缓冲。
        _ = tracker.Tick(0.1, onTick, onExpired);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            _ = tracker.Tick(0.1, onTick, onExpired);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Multiple(() =>
        {
            Assert.That(collector.TicksObserved, Is.GreaterThan(0));
            Assert.That(allocated, Is.Zero, "TimedEffectTracker<TKey, TMetadata>.Tick must allocate 0 bytes in steady state.");
        });
    }

    private sealed class TickCollector
    {
        public int TicksObserved
        {
            get;
            private set;
        }

        public void OnTick(int _, int stacks, EffectMeta meta) => TicksObserved += stacks + meta.SourceId;

        public static void OnExpired(int _, EffectMeta __)
        {
        }
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct EffectMeta(int SourceId, float Scale);
}
