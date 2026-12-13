// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Scene;

namespace GFramework.Godot.Tests.Scene;

/// <summary>
///     验证 <see cref="SplashSequenceController" /> 的纯托管状态迁移、跳过冷却、快速淡出、无障碍降级与静帧预览契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SplashSequenceControllerTests
{
    private static readonly int[] ExpectedTwoSlides = [0, 1];
    private static readonly SplashSlidePhase[] ExpectedTwoFadeIns = [SplashSlidePhase.FadeIn, SplashSlidePhase.FadeIn];
    /// <summary>
    ///     构造参数为空或包含空幻灯片描述时应立即拒绝。
    /// </summary>
    [Test]
    public void Constructor_Should_RejectNullSlidesAndNullEntries()
    {
        Assert.Multiple(() =>
        {
            var nullList = Assert.Throws<ArgumentNullException>(() => _ = new SplashSequenceController(null!));
            Assert.That(nullList!.ParamName, Is.EqualTo("slides"));

            var nullEntry = Assert.Throws<ArgumentException>(() => _ = new SplashSequenceController([null!]));
            Assert.That(nullEntry!.ParamName, Is.EqualTo("slides"));
        });
    }

    /// <summary>
    ///     空序列或启用 <see cref="SplashPlaybackOptions.SkipImmediately" /> 时应在启动瞬间完成且不触发任何幻灯片入场事件。
    /// </summary>
    [TestCase(true, false)]
    [TestCase(false, true)]
    public void Start_Should_CompleteImmediately_WhenEmptyOrSkipped(bool emptySlides, bool skipImmediately)
    {
        IReadOnlyList<SplashSlideDescriptor> slides = emptySlides
            ? Array.Empty<SplashSlideDescriptor>()
            : [new SplashSlideDescriptor()];
        var controller = new SplashSequenceController(slides, new SplashPlaybackOptions { SkipImmediately = skipImmediately });
        var entered = new List<int>();
        var completedCount = 0;
        controller.SlideEntered += (_, args) => entered.Add(args.SlideIndex);
        controller.SequenceCompleted += (_, _) => completedCount++;

        var progress = controller.Start();

        Assert.Multiple(() =>
        {
            Assert.That(controller.IsStarted, Is.True);
            Assert.That(controller.IsCompleted, Is.True);
            Assert.That(progress.Phase, Is.EqualTo(SplashSlidePhase.Completed));
            Assert.That(progress.SlideIndex, Is.EqualTo(-1));
            Assert.That(progress.SlideOpacity, Is.EqualTo(0f));
            Assert.That(entered, Is.Empty);
            Assert.That(completedCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     多张幻灯片应按序经历淡入、停留、淡出与中间间隔，并在最后一张幻灯片淡出后直接结束而不追加尾随间隔。
    /// </summary>
    [Test]
    public void Advance_Should_WalkFullMultiSlideTimelineWithoutTrailingGap()
    {
        var timing = new SplashSlideTiming
        {
            FadeInSeconds = 0.20,
            HoldSeconds = 0.30,
            FadeOutSeconds = 0.20,
            GapAfterSeconds = 0.10,
        };
        var controller = new SplashSequenceController(
            [
                new SplashSlideDescriptor { Timing = timing },
                new SplashSlideDescriptor { Timing = timing },
            ],
            new SplashPlaybackOptions { MaxFrameDeltaSeconds = 0d });
        var entered = new List<int>();
        var completedCount = 0;
        controller.SlideEntered += (_, args) => entered.Add(args.SlideIndex);
        controller.SequenceCompleted += (_, _) => completedCount++;

        var start = controller.Start();
        var midFadeIn = controller.Advance(0.10);
        var hold = controller.Advance(0.15);
        var fadeOut = controller.Advance(0.35);
        var gap = controller.Advance(0.15);
        var slideTwo = controller.Advance(0.10);
        // 第二张幻灯片总可见时长为 0.70 秒，完成后不应进入尾随 Gap，而应直接完成。
        var end = controller.Advance(0.70);

        Assert.Multiple(() =>
        {
            Assert.That(start.SlideIndex, Is.EqualTo(0));
            Assert.That(start.Phase, Is.EqualTo(SplashSlidePhase.FadeIn));
            Assert.That(midFadeIn.SlideOpacity, Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(hold.Phase, Is.EqualTo(SplashSlidePhase.Hold));
            Assert.That(hold.SlideOpacity, Is.EqualTo(1f));
            Assert.That(fadeOut.Phase, Is.EqualTo(SplashSlidePhase.FadeOut));
            Assert.That(fadeOut.SlideOpacity, Is.InRange(0.01f, 0.99f));
            Assert.That(gap.Phase, Is.EqualTo(SplashSlidePhase.Gap));
            Assert.That(slideTwo.SlideIndex, Is.EqualTo(1));
            Assert.That(entered, Is.EqualTo(ExpectedTwoSlides));
            Assert.That(controller.IsCompleted, Is.True);
            Assert.That(end.Phase, Is.EqualTo(SplashSlidePhase.Completed));
            Assert.That(completedCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     跳过冷却期内输入应被忽略，冷却后单卡跳过应平滑进入快速淡出并切换到下一张幻灯片，全跳过应直接终止剩余幻灯片。
    /// </summary>
    [Test]
    public void RequestSkip_Should_HonorCooldownAndSupportCurrentAndAllModes()
    {
        var timing = new SplashSlideTiming
        {
            FadeInSeconds = 0.40,
            HoldSeconds = 1.00,
            FadeOutSeconds = 0.40,
            GapAfterSeconds = 0.20,
            SkipFadeOutSeconds = 0.10,
        };
        var slides = new[]
        {
            new SplashSlideDescriptor { Timing = timing },
            new SplashSlideDescriptor { Timing = timing },
            new SplashSlideDescriptor { Timing = timing },
        };
        var controller = new SplashSequenceController(
            slides,
            new SplashPlaybackOptions
            {
                SkipCooldownSeconds = 0.15,
                ShowSkipHintAfterSeconds = 0.50,
                MaxFrameDeltaSeconds = 0d,
            });
        var entered = new List<int>();
        controller.SlideEntered += (_, args) => entered.Add(args.SlideIndex);

        _ = controller.Start();
        _ = controller.Advance(0.10);
        Assert.That(controller.RequestSkip(SplashSkipMode.SkipCurrentSlide), Is.False);
        Assert.That(controller.ShouldShowSkipHint, Is.False);

        _ = controller.Advance(0.45);
        Assert.That(controller.ShouldShowSkipHint, Is.True);

        var accepted = controller.RequestSkip(SplashSkipMode.SkipCurrentSlide);
        Assert.Multiple(() =>
        {
            Assert.That(accepted, Is.True);
            Assert.That(controller.CurrentProgress.Phase, Is.EqualTo(SplashSlidePhase.FadeOut));
            Assert.That(controller.CurrentProgress.SlideOpacity, Is.EqualTo(1f).Within(0.001f));
        });

        var halfSkipFade = controller.Advance(0.05);
        Assert.That(halfSkipFade.SlideOpacity, Is.EqualTo(0.5f).Within(0.02f));

        var secondSlide = controller.Advance(0.06);
        Assert.Multiple(() =>
        {
            Assert.That(secondSlide.SlideIndex, Is.EqualTo(1));
            Assert.That(entered, Is.EqualTo(ExpectedTwoSlides));
        });

        Assert.That(controller.RequestSkip(SplashSkipMode.SkipAll), Is.True);
        _ = controller.Advance(0.11);
        Assert.Multiple(() =>
        {
            Assert.That(controller.IsCompleted, Is.True);
            Assert.That(entered, Is.EqualTo(ExpectedTwoSlides));
        });
    }

    /// <summary>
    ///     禁止跳过的幻灯片必须忽略跳过输入并隐藏跳过提示。
    /// </summary>
    [Test]
    public void RequestSkip_Should_BeRejected_WhenSlideDisallowsSkip()
    {
        var controller = new SplashSequenceController(
            [new SplashSlideDescriptor { AllowSkip = false }],
            new SplashPlaybackOptions
            {
                SkipCooldownSeconds = 0d,
                ShowSkipHintAfterSeconds = 0d,
                MaxFrameDeltaSeconds = 0d,
            });

        _ = controller.Start();
        _ = controller.Advance(0.20);

        Assert.Multiple(() =>
        {
            Assert.That(controller.ShouldShowSkipHint, Is.False);
            Assert.That(controller.RequestSkip(SplashSkipMode.SkipCurrentSlide), Is.False);
            Assert.That(controller.RequestSkip(SplashSkipMode.SkipAll), Is.False);
            Assert.That(controller.IsCompleted, Is.False);
        });
    }

    /// <summary>
    ///     无障碍减少动态模式应按配置缩短过渡时长或直接跳过序列。
    /// </summary>
    [Test]
    public void ReducedMotion_Should_ShortenDurationsOrSkipImmediately()
    {
        var skipImmediately = new SplashSequenceController(
            [new SplashSlideDescriptor()],
            new SplashPlaybackOptions
            {
                ReducedMotion = true,
                ReducedMotionMode = SplashReducedMotionMode.SkipImmediately,
            });
        _ = skipImmediately.Start();
        Assert.That(skipImmediately.IsCompleted, Is.True);

        var shortened = new SplashSequenceController(
            [new SplashSlideDescriptor { Timing = SplashSlideTiming.Default }],
            new SplashPlaybackOptions
            {
                ReducedMotion = true,
                ReducedMotionMode = SplashReducedMotionMode.ShortenAndFadeOnly,
                MaxFrameDeltaSeconds = 0d,
            });
        var initial = shortened.Start();
        // 默认 0.45+1.00+0.35 = 1.80s；减少动态后为 0.22+0.75+0.20 = 1.17s。
        var afterShortenedTotal = shortened.Advance(1.18);

        Assert.Multiple(() =>
        {
            Assert.That(initial.ReducedMotion, Is.True);
            Assert.That(shortened.IsCompleted, Is.True);
            Assert.That(afterShortenedTotal.Phase, Is.EqualTo(SplashSlidePhase.Completed));
        });
    }

    /// <summary>
    ///     超大单帧卡顿应被 <see cref="SplashPlaybackOptions.MaxFrameDeltaSeconds" /> 钳制，非法帧间隔应被安全忽略。
    /// </summary>
    [Test]
    public void Advance_Should_ClampLargeFrameSpikesAndIgnoreNonFiniteDeltas()
    {
        var controller = new SplashSequenceController(
            [new SplashSlideDescriptor { Timing = SplashSlideTiming.Default }],
            new SplashPlaybackOptions { MaxFrameDeltaSeconds = 0.05 });

        _ = controller.Start();
        _ = controller.Advance(double.NaN);
        _ = controller.Advance(double.PositiveInfinity);
        _ = controller.Advance(-1.0);
        Assert.That(controller.ElapsedSeconds, Is.EqualTo(0d));

        _ = controller.Advance(2.0);
        Assert.Multiple(() =>
        {
            Assert.That(controller.ElapsedSeconds, Is.EqualTo(0.05).Within(0.0001));
            Assert.That(controller.CurrentProgress.Phase, Is.EqualTo(SplashSlidePhase.FadeIn));
            Assert.That(controller.IsCompleted, Is.False);
        });
    }

    /// <summary>
    ///     静帧预览快照应返回停留期满透明度状态并拒绝越界索引。
    /// </summary>
    [Test]
    public void BuildPreviewSnapshot_Should_ReturnPeakHoldAndRejectOutOfRangeIndex()
    {
        var controller = new SplashSequenceController(
            [
                new SplashSlideDescriptor { Timing = SplashSlideTiming.Default },
                new SplashSlideDescriptor { Timing = SplashSlideTiming.Quick },
            ]);

        var snapshot = controller.BuildPreviewSnapshot(1, 0.5f);

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.SlideIndex, Is.EqualTo(1));
            Assert.That(snapshot.SlideCount, Is.EqualTo(2));
            Assert.That(snapshot.Phase, Is.EqualTo(SplashSlidePhase.Hold));
            Assert.That(snapshot.PhaseProgress, Is.EqualTo(0.5f));
            Assert.That(snapshot.SlideOpacity, Is.EqualTo(1f));
            Assert.That(snapshot.SlideNormalizedTime, Is.InRange(0.2f, 0.8f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = controller.BuildPreviewSnapshot(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = controller.BuildPreviewSnapshot(2));
        });
    }

    /// <summary>
    ///     在 <see cref="SplashSequenceController.SlideEntered" /> 回调内重入调用 <see cref="SplashSequenceController.RequestSkip" />
    ///     跳过全部时，状态机应直接保持完成终态，不得被外层入场逻辑覆写回有效阶段或导致后续推进抛错。
    /// </summary>
    [Test]
    public void SlideEntered_Should_AllowReentrantSkipAll_WithoutCorruptingState()
    {
        var timing = new SplashSlideTiming
        {
            FadeInSeconds = 0.20,
            HoldSeconds = 0.30,
            FadeOutSeconds = 0.20,
            GapAfterSeconds = 0.10,
            SkipFadeOutSeconds = 0.10,
        };
        var controller = new SplashSequenceController(
            [
                new SplashSlideDescriptor { Timing = timing },
                new SplashSlideDescriptor { Timing = timing },
            ],
            new SplashPlaybackOptions
            {
                SkipCooldownSeconds = 0.05,
                MaxFrameDeltaSeconds = 0d,
            });
        var observedPhases = new List<SplashSlidePhase>();
        controller.SlideEntered += (_, args) =>
        {
            observedPhases.Add(controller.CurrentProgress.Phase);
            if (args.SlideIndex == 1)
            {
                Assert.That(controller.RequestSkip(SplashSkipMode.SkipAll), Is.True);
            }
        };

        _ = controller.Start();
        // 推进完整第一张（0.70s）+ 间隔（0.10s），触发进入第二张并在回调内立即 SkipAll。
        var afterSecondEntry = controller.Advance(0.80);
        var afterExtraAdvance = controller.Advance(0.05);

        Assert.Multiple(() =>
        {
            Assert.That(observedPhases, Is.EqualTo(ExpectedTwoFadeIns));
            Assert.That(controller.IsCompleted, Is.True);
            Assert.That(controller.CurrentSlideIndex, Is.EqualTo(-1));
            Assert.That(afterSecondEntry.Phase, Is.EqualTo(SplashSlidePhase.Completed));
            Assert.That(afterExtraAdvance.Phase, Is.EqualTo(SplashSlidePhase.Completed));
        });
    }
}
