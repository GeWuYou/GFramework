// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Coroutine;
using GFramework.Core.Coroutine.Instructions;
using GFramework.Core.Time;

namespace GFramework.Core.Tests.Time;

/// <summary>
///     验证 <see cref="TimeProviderTimeSource" /> 基于 <see cref="TimeProvider" /> 单调时间戳的增量计算与调度器集成。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class TimeProviderTimeSourceTests
{
    /// <summary>验证默认构造可安全使用 <see cref="TimeProvider.System" /> 并初始化基准。</summary>
    [Test]
    public void DefaultConstructor_Should_Use_System_TimeProvider()
    {
        var source = new TimeProviderTimeSource();
        source.Update();

        Assert.That(source.DeltaTime, Is.Zero);
        Assert.That(source.CurrentTime, Is.Zero);
    }

    /// <summary>验证时间推进单调累加，且底层时间戳回拨时增量被钳制为 <c>0</c>。</summary>
    [Test]
    public void Update_Should_Advance_Monotonically_And_Clamp_Rollback()
    {
        var provider = new StubTimeProvider(frequency: 1_000, initialTimestamp: 10_000);
        var source = new TimeProviderTimeSource(provider);

        source.Update();
        Assert.That(source.DeltaTime, Is.Zero);
        Assert.That(source.CurrentTime, Is.Zero);

        provider.Advance(250);
        source.Update();
        Assert.That(source.DeltaTime, Is.EqualTo(0.25).Within(1e-9));
        Assert.That(source.CurrentTime, Is.EqualTo(0.25).Within(1e-9));

        provider.Advance(-500);
        source.Update();
        Assert.That(source.DeltaTime, Is.Zero);
        Assert.That(source.CurrentTime, Is.EqualTo(0.25).Within(1e-9));

        provider.Advance(500);
        source.Update();
        Assert.That(source.DeltaTime, Is.EqualTo(0.5).Within(1e-9));
        Assert.That(source.CurrentTime, Is.EqualTo(0.75).Within(1e-9));
    }

    /// <summary>验证 <see cref="TimeProviderTimeSource" /> 可直接驱动 <see cref="CoroutineScheduler" />。</summary>
    [Test]
    public void CoroutineScheduler_Should_Advance_With_TimeProviderTimeSource()
    {
        var provider = new StubTimeProvider(frequency: 1_000, initialTimestamp: 0);
        var source = new TimeProviderTimeSource(provider);
        using var scheduler = new CoroutineScheduler(source);
        var done = false;

        scheduler.Run(WaitHalfSecond());
        scheduler.Update();
        Assert.That(done, Is.False);

        provider.Advance(250);
        scheduler.Update();
        Assert.That(done, Is.False);

        provider.Advance(250);
        scheduler.Update();
        Assert.That(done, Is.True);

        IEnumerator<GFramework.Core.Abstractions.Coroutine.IYieldInstruction> WaitHalfSecond()
        {
            yield return new Delay(0.5);
            done = true;
        }
    }

    /// <summary>可手工推进或回拨的单调时钟桩实现。</summary>
    /// <param name="frequency">时间戳每秒刻度数。</param>
    /// <param name="initialTimestamp">初始时间戳值。</param>
    private sealed class StubTimeProvider(long frequency, long initialTimestamp) : TimeProvider
    {
        private long _timestamp = initialTimestamp;

        /// <inheritdoc />
        public override long TimestampFrequency => frequency;

        /// <inheritdoc />
        public override long GetTimestamp() => _timestamp;

        /// <summary>将当前时间戳前进或回拨指定刻度数。</summary>
        /// <param name="ticks">增量刻度数（可为负以模拟时钟回拨）。</param>
        public void Advance(long ticks) => _timestamp += ticks;
    }
}
