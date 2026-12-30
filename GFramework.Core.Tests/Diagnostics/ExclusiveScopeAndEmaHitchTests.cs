// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using GFramework.Core.Diagnostics;
using NUnit.Framework;

namespace GFramework.Core.Tests.Diagnostics;

/// <summary>
///     验证零稳态分配独占耗时作用域追踪器（<see cref="ExclusiveScopeTracker" /> + <see cref="ExclusiveScopeToken" />）
///     以及指数移动平均自适应卡顿检测器（<see cref="EmaHitchDetector" />）与 <see cref="HitchRingBuffer{TSample}" /> 协同契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ExclusiveScopeAndEmaHitchTests
{
    /// <summary>验证嵌套独占作用域准确扣除子作用域耗时、按独占耗时降序提取 Top-K，并在遗漏内层释放时不破坏外层统计。</summary>
    [Test]
    public void ExclusiveScopeTracker_Should_ComputeExclusiveDurationsAndTopKDeterministically()
    {
        var ticksPerMs = Stopwatch.Frequency / 1000.0;
        long fakeTicks = 0L;
        var tracker = new ExclusiveScopeTracker(timestampProvider: () => fakeTicks);

        tracker.BeginFrame();
        using (tracker.BeginScope("frame"))
        {
            fakeTicks += (long)(2.0 * ticksPerMs);
            using (tracker.BeginScope("ai"))
            {
                fakeTicks += (long)(6.0 * ticksPerMs);
            }

            using (tracker.BeginScope("render"))
            {
                fakeTicks += (long)(1.0 * ticksPerMs);
                // 模拟遗漏释放内层作用域，验证外层退出时自动清理且不污染下一帧。
                _ = tracker.BeginScope("abandoned");
                fakeTicks += (long)(3.0 * ticksPerMs);
            }
        }

        var top = new ExclusiveScopeFrameSample[3];
        var written = tracker.CopyTopExclusiveScopes(top);

        Assert.Multiple(() =>
        {
            Assert.That(written, Is.EqualTo(3));
            Assert.That(top[0].Name, Is.EqualTo("ai"));
            Assert.That(top[0].ExclusiveMs, Is.EqualTo(6.0).Within(0.05));
            Assert.That(top[1].Name, Is.EqualTo("render"));
            Assert.That(top[1].ExclusiveMs, Is.EqualTo(4.0).Within(0.05));
            Assert.That(top[2].Name, Is.EqualTo("frame"));
            Assert.That(top[2].InclusiveMs, Is.EqualTo(12.0).Within(0.05));
            Assert.That(top[2].ExclusiveMs, Is.EqualTo(2.0).Within(0.05));
        });

        tracker.BeginFrame();
        Assert.Multiple(() =>
        {
            Assert.That(tracker.CurrentDepth, Is.Zero);
            Assert.That(tracker.TryGetFrameSample("ai", out _), Is.False);
        });
    }

    /// <summary>验证预热后 <see cref="ExclusiveScopeTracker" /> 在嵌套作用域与 Top-K 拷贝稳态热路径上严格 0 字节托管堆分配。</summary>
    [Test]
    [NonParallelizable]
    public void ExclusiveScopeTracker_SteadyStateNestedScopes_Should_AllocateZeroBytes()
    {
        var tracker = new ExclusiveScopeTracker();
        var top = new ExclusiveScopeFrameSample[4];

        // 预热名称注册与 JIT。
        for (var i = 0; i < 8; i++)
        {
            tracker.BeginFrame();
            using (tracker.BeginScope("outer"))
            {
                using (tracker.BeginScope("inner"))
                {
                }
            }

            _ = tracker.CopyTopExclusiveScopes(top);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            tracker.BeginFrame();
            using (tracker.BeginScope("outer"))
            {
                using (tracker.BeginScope("inner"))
                {
                }
            }

            _ = tracker.CopyTopExclusiveScopes(top);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero, "ExclusiveScopeTracker steady-state loop must allocate 0 bytes.");
    }

    /// <summary>验证 <see cref="EmaHitchDetector" /> 的预热收敛、极端尖刺基线隔离与常规/严重卡顿判定。</summary>
    [Test]
    public void EmaHitchDetector_Should_TrackBaselineAndDetectRegularAndSevereSpikes()
    {
        var detector = new EmaHitchDetector(new EmaHitchDetectorOptions
        {
            EmaAlpha = 0.2,
            AbsoluteThresholdMs = 33.3,
            RelativeMultiplier = 2.0,
            SevereThresholdMs = 50.0,
            EmaUpdateClampMs = 40.0,
            WarmupFrames = 5,
        });
        var ring = new HitchRingBuffer<EmaHitchEvaluation>(capacity: 4);

        for (var i = 0; i < 4; i++)
        {
            Assert.That(detector.EvaluateFrame(16.0, out var warm), Is.False);
            Assert.That(warm.WasSuppressed, Is.True);
        }

        Assert.That(detector.EvaluateFrame(80.0, out var warmSpike), Is.False);
        Assert.That(warmSpike.WasSuppressed, Is.True);

        for (var i = 0; i < 10; i++)
        {
            Assert.That(detector.EvaluateFrame(16.0, out _), Is.False);
        }

        var emaBeforeSpike = detector.EmaFrameMs;
        var hitRegular = detector.EvaluateFrame(36.0, out var regularEval);
        if (hitRegular)
        {
            _ = ring.Record(regularEval);
        }

        var hitSevere = detector.EvaluateFrame(500.0, out var severeEval);
        if (hitSevere)
        {
            _ = ring.Record(severeEval);
        }

        Assert.Multiple(() =>
        {
            Assert.That(emaBeforeSpike, Is.InRange(15.0, 20.0));
            Assert.That(hitRegular, Is.True);
            Assert.That(regularEval.IsSevere, Is.False);
            Assert.That(hitSevere, Is.True);
            Assert.That(severeEval.IsSevere, Is.True);
            Assert.That(detector.EmaFrameMs, Is.LessThan(26.0));
            Assert.That(ring.Count, Is.EqualTo(2));
            Assert.That(detector.TotalHitchCount, Is.EqualTo(2L));
            Assert.That(detector.SevereHitchCount, Is.EqualTo(1L));
        });
    }

    /// <summary>验证 <see cref="EmaHitchDetector" /> 的多原因叠加抑制与全部解除后的 2 帧恢复宽限窗口。</summary>
    [Test]
    public void EmaHitchDetector_Should_EnforceMultiReasonSuppressionAndTwoFrameGraceWindow()
    {
        var detector = new EmaHitchDetector(new EmaHitchDetectorOptions
        {
            WarmupFrames = 2,
            PostResumeSuppressionFrames = 2,
            SevereThresholdMs = 50.0,
        });

        _ = detector.EvaluateFrame(16.0, out _);
        _ = detector.EvaluateFrame(16.0, out _);

        detector.Suppress("focus_loss");
        detector.Suppress("pause");
        Assert.That(detector.EvaluateFrame(90.0, out _), Is.False);
        detector.Resume("focus_loss");
        Assert.That(detector.IsSuppressed, Is.True);
        Assert.That(detector.EvaluateFrame(90.0, out _), Is.False);
        detector.Resume("pause");

        Assert.Multiple(() =>
        {
            Assert.That(detector.IsSuppressed, Is.False);
            Assert.That(detector.GraceFramesRemaining, Is.EqualTo(2));
            Assert.That(detector.EvaluateFrame(90.0, out var grace1), Is.False);
            Assert.That(grace1.WasSuppressed, Is.True);
            Assert.That(detector.EvaluateFrame(90.0, out var grace2), Is.False);
            Assert.That(grace2.WasSuppressed, Is.True);
            Assert.That(detector.EvaluateFrame(90.0, out var postGrace), Is.True);
            Assert.That(postGrace.IsSevere, Is.True);
        });
    }
}
