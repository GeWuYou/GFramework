// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Gameplay.Common.Persistence;

namespace GFramework.Core.Tests.Gameplay;

/// <summary>
///     验证 <see cref="DirtyFlushDebounceOptions" /> 与 <see cref="DirtyFlushDebouncePolicy" /> 的参数校验、
///     防抖静默期、最小间隔节流、最大脏龄饥饿逃生、高优先级直通、修订号短路、在途成败回收与重置语义。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class DirtyFlushDebouncePolicyTests
{
    /// <summary>
    ///     验证配置中任一时间窗参数为 NaN、正负无穷或负数时，Validate、构造函数与 Options 设置器均会抛出异常。
    /// </summary>
    /// <param name="invalidValue">非法浮点参数值。</param>
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    [TestCase(-0.001)]
    public void OptionsValidation_Should_RejectNonFiniteOrNegativeValues(double invalidValue)
    {
        var badIdle = new DirtyFlushDebounceOptions(IdleSeconds: invalidValue);
        var badInterval = new DirtyFlushDebounceOptions(MinIntervalSeconds: invalidValue);
        var badMaxAge = new DirtyFlushDebounceOptions(MaxDirtyAgeSeconds: invalidValue);

        Assert.Multiple(() =>
        {
            var exIdle = Assert.Throws<ArgumentOutOfRangeException>(() => badIdle.Validate("customParam"));
            Assert.That(exIdle?.ParamName, Is.EqualTo("customParam"));

            var exInterval = Assert.Throws<ArgumentOutOfRangeException>(
                () => _ = new DirtyFlushDebouncePolicy(badInterval));
            Assert.That(exInterval?.ParamName, Is.EqualTo("options"));

            var policy = new DirtyFlushDebouncePolicy();
            var exSetter = Assert.Throws<ArgumentOutOfRangeException>(() => policy.Options = badMaxAge);
            Assert.That(exSetter?.ParamName, Is.EqualTo("value"));
            Assert.That(policy.Options, Is.Null);
        });
    }

    /// <summary>
    ///     验证全零时间窗配置合法并允许立即可刷盘。
    /// </summary>
    [Test]
    public void OptionsValidation_Should_AllowZeroThresholds()
    {
        var zeroOptions = new DirtyFlushDebounceOptions(
            IdleSeconds: 0.0,
            MinIntervalSeconds: 0.0,
            MaxDirtyAgeSeconds: 0.0);

        Assert.DoesNotThrow(() => zeroOptions.Validate());

        var policy = new DirtyFlushDebouncePolicy(zeroOptions);
        policy.MarkDirty(1);

        Assert.That(policy.ShouldFlush(), Is.True);
    }

    /// <summary>
    ///     验证防抖静默窗：重复脏标记会重置静默计时但保留脏龄，静默达标后首次刷盘不受最小间隔阻塞。
    /// </summary>
    [Test]
    public void ShouldFlush_Should_WaitForIdleSecondsAndResetIdleOnSubsequentMarks()
    {
        var policy = new DirtyFlushDebouncePolicy(new DirtyFlushDebounceOptions(
            IdleSeconds: 2.0,
            MinIntervalSeconds: 5.0,
            MaxDirtyAgeSeconds: 30.0));

        Assert.Multiple(() =>
        {
            Assert.That(policy.ShouldFlush(10.0), Is.False);
            Assert.That(double.IsPositiveInfinity(policy.SinceLastFlushSeconds), Is.True);
        });

        policy.MarkDirty(1);
        Assert.That(policy.ShouldFlush(1.5), Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(policy.IdleElapsedSeconds, Is.EqualTo(1.5).Within(1e-9));
            Assert.That(policy.DirtyAgeSeconds, Is.EqualTo(1.5).Within(1e-9));
        });

        // 新的脏标记应重置静默期，但不重置脏龄。
        policy.MarkDirty(2);
        Assert.Multiple(() =>
        {
            Assert.That(policy.DirtyRevision, Is.EqualTo(2));
            Assert.That(policy.IdleElapsedSeconds, Is.EqualTo(0.0));
            Assert.That(policy.DirtyAgeSeconds, Is.EqualTo(1.5).Within(1e-9));
            Assert.That(policy.ShouldFlush(1.9), Is.False);
            Assert.That(policy.ShouldFlush(0.1), Is.True);
        });
    }

    /// <summary>
    ///     验证预约刷盘后受 MinIntervalSeconds 节流，静默期已满但间隔未满时不触发常规刷盘。
    /// </summary>
    [Test]
    public void ShouldFlush_Should_EnforceMinIntervalAfterFlushReservation()
    {
        var policy = new DirtyFlushDebouncePolicy(new DirtyFlushDebounceOptions(
            IdleSeconds: 1.0,
            MinIntervalSeconds: 5.0,
            MaxDirtyAgeSeconds: 30.0));

        policy.MarkDirty(1);
        Assert.That(policy.ShouldFlush(1.0), Is.True);
        Assert.That(policy.TryReserveFlush(out var reserved1), Is.True);
        Assert.That(reserved1, Is.EqualTo(1));
        policy.NotifyFlushSucceeded(reserved1);

        Assert.Multiple(() =>
        {
            Assert.That(policy.SinceLastFlushSeconds, Is.EqualTo(0.0));
            Assert.That(policy.IsDirty, Is.False);
            Assert.That(policy.HasInFlightRevision, Is.False);
        });

        policy.MarkDirty(2);
        Assert.Multiple(() =>
        {
            Assert.That(policy.ShouldFlush(2.0), Is.False);
            Assert.That(policy.IdleElapsedSeconds, Is.EqualTo(2.0).Within(1e-9));
            Assert.That(policy.SinceLastFlushSeconds, Is.EqualTo(2.0).Within(1e-9));
            Assert.That(policy.ShouldFlush(2.9), Is.False);
            Assert.That(policy.ShouldFlush(0.1), Is.True);
        });
    }

    /// <summary>
    ///     验证持续高频变脏时 MaxDirtyAgeSeconds 触发饥饿逃生；当 MaxDirtyAgeSeconds 为 0 时禁用该逃生机制。
    /// </summary>
    [Test]
    public void ShouldFlush_Should_EscapeStarvationAtMaxDirtyAge_AndRespectZeroDisabled()
    {
        var policy = new DirtyFlushDebouncePolicy(new DirtyFlushDebounceOptions(
            IdleSeconds: 2.0,
            MinIntervalSeconds: 20.0,
            MaxDirtyAgeSeconds: 5.0));

        // 模拟一次刚完成的刷盘，使 SinceLastFlushSeconds = 0。
        policy.MarkDirty(1);
        Assert.That(policy.TryReserveFlush(out var rev1), Is.True);
        policy.NotifyFlushSucceeded(rev1);

        // 每 1 秒持续产生新变更，静默期永远达不到 2 秒且间隔达不到 20 秒。
        policy.MarkDirty(2);
        for (var i = 0; i < 4; i++)
        {
            Assert.That(policy.ShouldFlush(1.0), Is.False);
            policy.MarkDirty(3 + i);
        }

        // 第 5 秒累计脏龄达到 MaxDirtyAgeSeconds = 5.0，应触发逃生刷盘。
        Assert.That(policy.ShouldFlush(1.0), Is.True);
        Assert.That(policy.DirtyAgeSeconds, Is.EqualTo(5.0).Within(1e-9));

        // 禁用 MaxDirtyAgeSeconds 后不应在未满足 IdleSeconds/MinIntervalSeconds 时提前刷盘。
        policy.Options = new DirtyFlushDebounceOptions(
            IdleSeconds: 2.0,
            MinIntervalSeconds: 20.0,
            MaxDirtyAgeSeconds: 0.0);
        Assert.That(policy.ShouldFlush(), Is.False);
    }

    /// <summary>
    ///     验证高优先级脏标记与 Options 为 null 的立即模式均可绕过静默期与最小间隔。
    /// </summary>
    [Test]
    public void ShouldFlush_Should_BypassDebounce_ForHighPriorityOrNullOptions()
    {
        var policy = new DirtyFlushDebouncePolicy(new DirtyFlushDebounceOptions(
            IdleSeconds: 5.0,
            MinIntervalSeconds: 30.0,
            MaxDirtyAgeSeconds: 60.0));

        policy.MarkDirty(1);
        Assert.That(policy.TryReserveFlush(out var rev1), Is.True);
        policy.NotifyFlushSucceeded(rev1);

        policy.MarkDirty(2, highPriority: true);
        // 后续普通脏标记不得清除已挂起的高优先级标志。
        policy.MarkDirty(3, highPriority: false);

        Assert.Multiple(() =>
        {
            Assert.That(policy.PendingHighPriorityFlush, Is.True);
            Assert.That(policy.DirtyRevision, Is.EqualTo(3));
            Assert.That(policy.ShouldFlush(), Is.True);
        });

        var immediatePolicy = new DirtyFlushDebouncePolicy(options: null);
        immediatePolicy.MarkDirty(1);
        Assert.That(immediatePolicy.ShouldFlush(), Is.True);
    }

    /// <summary>
    ///     验证已落盘修订号短路、自动递增修订号生成与外部成功落盘自动清理过期脏标记。
    /// </summary>
    [Test]
    public void Revisions_Should_ShortCircuitStaleMarksAndAdvanceMonotonically()
    {
        var policy = new DirtyFlushDebouncePolicy(options: null);

        var auto1 = policy.MarkDirty();
        var auto2 = policy.MarkDirty();
        Assert.Multiple(() =>
        {
            Assert.That(auto1, Is.EqualTo(1));
            Assert.That(auto2, Is.EqualTo(2));
        });

        policy.MarkDirty(10);
        Assert.That(policy.TryReserveFlush(out var reserved), Is.True);
        Assert.That(reserved, Is.EqualTo(10));
        policy.NotifyFlushSucceeded(10);

        // 低于或等于 LastFlushedRevision 的脏标记会被直接短路。
        policy.MarkDirty(10, highPriority: true);
        policy.MarkDirty(9, highPriority: true);
        Assert.Multiple(() =>
        {
            Assert.That(policy.IsDirty, Is.False);
            Assert.That(policy.PendingHighPriorityFlush, Is.False);
            Assert.That(policy.ShouldFlush(), Is.False);
        });

        // 自动修订号必须在显式与已落盘修订号之上严格递增。
        var autoAfterExplicit = policy.MarkDirty();
        Assert.That(autoAfterExplicit, Is.EqualTo(11));

        // 若外部更高版本提交成功，当前较低脏标记应被清理且不回退 LastFlushedRevision。
        policy.NotifyFlushSucceeded(15);
        policy.NotifyFlushSucceeded(12);
        Assert.Multiple(() =>
        {
            Assert.That(policy.IsDirty, Is.False);
            Assert.That(policy.LastFlushedRevision, Is.EqualTo(15));
            Assert.That(policy.HasFlushedRevision, Is.True);
            Assert.That(policy.MarkDirty(), Is.EqualTo(16));
        });
    }

    /// <summary>
    ///     验证 TryReserveFlush 与在途去重语义：干净态不可预约，同版本在途期间不重复判定就绪或预约。
    /// </summary>
    [Test]
    public void TryReserveFlush_Should_DeduplicateInFlightRevisionAndRejectCleanState()
    {
        var policy = new DirtyFlushDebouncePolicy(new DirtyFlushDebounceOptions(
            IdleSeconds: 1.0,
            MinIntervalSeconds: 2.0,
            MaxDirtyAgeSeconds: 10.0));

        Assert.That(policy.TryReserveFlush(out var none), Is.False);
        Assert.That(none, Is.EqualTo(0));

        policy.MarkDirty(1);
        Assert.That(policy.TryReserveFlush(out var rev1), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(rev1, Is.EqualTo(1));
            Assert.That(policy.HasInFlightRevision, Is.True);
            Assert.That(policy.InFlightRevision, Is.EqualTo(1));
            Assert.That(policy.IsDirty, Is.False);
        });

        // 同版本再次标脏在 rev 1 在途期间既不判定就绪也不能重复预约。
        policy.MarkDirty(1, highPriority: true);
        Assert.Multiple(() =>
        {
            Assert.That(policy.ShouldFlush(), Is.False);
            Assert.That(policy.TryReserveFlush(out _), Is.False);
        });

        // rev 1 失败后释放同版本在途态，既有待重试脏态保持有效并允许重新预约。
        policy.NotifyFlushFailed(1);
        Assert.Multiple(() =>
        {
            Assert.That(policy.HasInFlightRevision, Is.False);
            Assert.That(policy.IsDirty, Is.True);
            Assert.That(policy.DirtyRevision, Is.EqualTo(1));
            Assert.That(policy.TryReserveFlush(out var retryRev1), Is.True);
            Assert.That(retryRev1, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证过期失败通知不会覆盖更新的脏修订号、在途修订号或已成功落盘的修订号。
    /// </summary>
    [Test]
    public void NotifyFlushFailed_Should_NotOverwriteNewerDirtyInFlightOrFlushedRevisions()
    {
        var policy = new DirtyFlushDebouncePolicy(options: null);

        // 预约 rev 1 并在途期间产生更新的 rev 2；rev 1 失败不得覆盖 rev 2。
        policy.MarkDirty(1);
        Assert.That(policy.TryReserveFlush(out var rev1), Is.True);
        Assert.That(rev1, Is.EqualTo(1));
        policy.MarkDirty(2);
        policy.NotifyFlushFailed(1);
        Assert.Multiple(() =>
        {
            Assert.That(policy.HasInFlightRevision, Is.False);
            Assert.That(policy.IsDirty, Is.True);
            Assert.That(policy.DirtyRevision, Is.EqualTo(2));
        });

        // 预约 rev 2 后收到更旧的 rev 1 失败通知，不得清除 rev 2 在途态或恢复 rev 1。
        Assert.That(policy.TryReserveFlush(out var rev2), Is.True);
        Assert.That(rev2, Is.EqualTo(2));
        policy.NotifyFlushFailed(1);
        Assert.Multiple(() =>
        {
            Assert.That(policy.HasInFlightRevision, Is.True);
            Assert.That(policy.InFlightRevision, Is.EqualTo(2));
            Assert.That(policy.IsDirty, Is.False);
        });

        // rev 2 成功后收到 rev 2 的失败通知，不得恢复已落盘修订号。
        policy.NotifyFlushSucceeded(2);
        policy.NotifyFlushFailed(2);
        Assert.Multiple(() =>
        {
            Assert.That(policy.HasFlushedRevision, Is.True);
            Assert.That(policy.LastFlushedRevision, Is.EqualTo(2));
            Assert.That(policy.IsDirty, Is.False);
        });
    }

    /// <summary>
    ///     验证纯失败恢复分支：预约后未出现任何新脏态时，NotifyFlushFailed 会将脏态与静默计时恢复以供重试。
    /// </summary>
    [Test]
    public void NotifyFlushFailed_Should_RestoreDirtyStateWhenNoNewerDirtyOrFlushedRevisionExists()
    {
        var policy = new DirtyFlushDebouncePolicy(new DirtyFlushDebounceOptions(
            IdleSeconds: 1.0,
            MinIntervalSeconds: 2.0,
            MaxDirtyAgeSeconds: 10.0));

        policy.MarkDirty(5);
        Assert.That(policy.TryReserveFlush(out var rev), Is.True);
        Assert.That(rev, Is.EqualTo(5));
        policy.Step(0.5);

        policy.NotifyFlushFailed(5);
        Assert.Multiple(() =>
        {
            Assert.That(policy.HasInFlightRevision, Is.False);
            Assert.That(policy.InFlightRevision, Is.EqualTo(0));
            Assert.That(policy.IsDirty, Is.True);
            Assert.That(policy.DirtyRevision, Is.EqualTo(5));
            Assert.That(policy.IdleElapsedSeconds, Is.EqualTo(0.0));
            Assert.That(policy.ShouldFlush(1.0), Is.False);
            Assert.That(policy.ShouldFlush(0.5), Is.True);
        });
    }

    /// <summary>
    ///     验证 Step 与 ShouldFlush 会安全忽略非正数及非有限 deltaSeconds，不污染任何计时器。
    /// </summary>
    /// <param name="ignoredDelta">应被忽略的时间增量。</param>
    [TestCase(0.0)]
    [TestCase(-1.5)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void Step_Should_IgnoreNonPositiveOrNonFiniteDelta(double ignoredDelta)
    {
        var policy = new DirtyFlushDebouncePolicy(new DirtyFlushDebounceOptions(
            IdleSeconds: 2.0,
            MinIntervalSeconds: 5.0,
            MaxDirtyAgeSeconds: 30.0));

        policy.MarkDirty(1);
        Assert.That(policy.TryReserveFlush(out var rev1), Is.True);
        policy.NotifyFlushSucceeded(rev1);

        policy.MarkDirty(2);
        policy.Step(0.75);
        policy.Step(ignoredDelta);

        Assert.Multiple(() =>
        {
            Assert.That(policy.IdleElapsedSeconds, Is.EqualTo(0.75).Within(1e-9));
            Assert.That(policy.DirtyAgeSeconds, Is.EqualTo(0.75).Within(1e-9));
            Assert.That(policy.SinceLastFlushSeconds, Is.EqualTo(0.75).Within(1e-9));
            Assert.That(policy.ShouldFlush(ignoredDelta), Is.False);
        });
    }

    /// <summary>
    ///     验证 Reset 会清空全部运行时状态、恢复 SinceLastFlushSeconds 为正无穷并保留 Options。
    /// </summary>
    [Test]
    public void Reset_Should_RestoreCleanInitialStateAndPreserveOptions()
    {
        var options = new DirtyFlushDebounceOptions(
            IdleSeconds: 1.5,
            MinIntervalSeconds: 4.0,
            MaxDirtyAgeSeconds: 15.0);
        var policy = new DirtyFlushDebouncePolicy(options);

        policy.MarkDirty(10);
        Assert.That(policy.TryReserveFlush(out var rev10), Is.True);
        policy.NotifyFlushSucceeded(rev10);
        policy.MarkDirty(11, highPriority: true);
        policy.Step(1.0);

        policy.Reset();

        Assert.Multiple(() =>
        {
            Assert.That(policy.Options, Is.SameAs(options));
            Assert.That(policy.IsDirty, Is.False);
            Assert.That(policy.DirtyRevision, Is.EqualTo(0));
            Assert.That(policy.LastFlushedRevision, Is.EqualTo(0));
            Assert.That(policy.HasFlushedRevision, Is.False);
            Assert.That(policy.HasInFlightRevision, Is.False);
            Assert.That(policy.InFlightRevision, Is.EqualTo(0));
            Assert.That(policy.PendingHighPriorityFlush, Is.False);
            Assert.That(policy.IdleElapsedSeconds, Is.EqualTo(0.0));
            Assert.That(policy.DirtyAgeSeconds, Is.EqualTo(0.0));
            Assert.That(double.IsPositiveInfinity(policy.SinceLastFlushSeconds), Is.True);
            Assert.That(policy.MarkDirty(), Is.EqualTo(1));
        });
    }
}
