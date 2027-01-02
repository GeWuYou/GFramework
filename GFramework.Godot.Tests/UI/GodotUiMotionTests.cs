// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;
using GFramework.Godot.Typography;
using GFramework.Godot.UI;
using Godot;

namespace GFramework.Godot.Tests.UI;

/// <summary>
///     验证 <see cref="GodotUiMotion" /> 与 <see cref="GodotUiMotionOptions" /> 的减少动态时间解析、
///     交错延迟计算、参数规范化与空引用守卫。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotUiMotionTests
{
    /// <summary>
    ///     验证 <see cref="GodotUiMotion.ResolveEffectiveDuration" /> 与 <see cref="GodotUiMotion.ComputeStaggerDelay" />
    ///     在减少动态模式或非法输入下归零，正常输入下按比例计算。
    /// </summary>
    [Test]
    public void DurationAndStaggerHelpers_Should_RespectReducedMotionAndGuardInvalidInputs()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotUiMotion.ResolveEffectiveDuration(0.22, reducedMotion: false), Is.EqualTo(0.22));
            Assert.That(GodotUiMotion.ResolveEffectiveDuration(0.22, reducedMotion: true), Is.Zero);
            Assert.That(GodotUiMotion.ResolveEffectiveDuration(-0.1, reducedMotion: false), Is.Zero);
            Assert.That(GodotUiMotion.ResolveEffectiveDuration(double.NaN, reducedMotion: false), Is.Zero);
            Assert.That(GodotUiMotion.ResolveEffectiveDuration(double.PositiveInfinity, reducedMotion: false), Is.Zero);

            Assert.That(GodotUiMotion.ComputeStaggerDelay(0, 0.035, reducedMotion: false), Is.Zero);
            Assert.That(GodotUiMotion.ComputeStaggerDelay(3, 0.035, reducedMotion: false), Is.EqualTo(0.105).Within(0.0001));
            Assert.That(GodotUiMotion.ComputeStaggerDelay(3, 0.035, reducedMotion: true), Is.Zero);
            Assert.That(GodotUiMotion.ComputeStaggerDelay(-1, 0.035, reducedMotion: false), Is.Zero);
            Assert.That(GodotUiMotion.ComputeStaggerDelay(2, double.NaN, reducedMotion: false), Is.Zero);
            Assert.That(GodotUiMotion.ComputeStaggerDelay(2, double.MaxValue, reducedMotion: false), Is.Zero);
        });
    }

    /// <summary>
    ///     验证透明度钳制、缩放规范化、终态调制色保色与 <see cref="GodotUiMotionOptions" /> 默认配置。
    /// </summary>
    [Test]
    public void NormalizationHelpersAndOptionsDefaults_Should_ProduceSafeValues()
    {
        var options = new GodotUiMotionOptions();
        var transparentTint = new Color(0.2f, 0.6f, 0.9f, 0f);
        var translucentTint = new Color(0.2f, 0.6f, 0.9f, 0.75f);

        Assert.Multiple(() =>
        {
            Assert.That(GodotUiMotion.ClampAlpha(-0.5f), Is.Zero);
            Assert.That(GodotUiMotion.ClampAlpha(1.5f), Is.EqualTo(1f));
            Assert.That(GodotUiMotion.ClampAlpha(float.NaN), Is.Zero);
            Assert.That(GodotUiMotion.NormalizeScale(0f), Is.EqualTo(1f));
            Assert.That(GodotUiMotion.NormalizeScale(-0.5f), Is.EqualTo(1f));
            Assert.That(GodotUiMotion.NormalizeScale(float.NaN), Is.EqualTo(1f));
            Assert.That(GodotUiMotion.NormalizeScale(0.95f), Is.EqualTo(0.95f));

            Assert.That(GodotUiMotion.ComputeRestingModulate(transparentTint), Is.EqualTo(new Color(0.2f, 0.6f, 0.9f, 1f)));
            Assert.That(GodotUiMotion.ComputeRestingModulate(translucentTint), Is.EqualTo(translucentTint));

            Assert.That(options.ReducedMotion, Is.False);
            Assert.That(options.DurationSeconds, Is.EqualTo(0.20));
            Assert.That(options.OffsetY, Is.EqualTo(14f));
            Assert.That(options.InitialAlpha, Is.Zero);
            Assert.That(options.InitialScale, Is.EqualTo(0.94f));
            Assert.That(options.StaggerStepSeconds, Is.EqualTo(0.035));
            Assert.That(options.Transition, Is.EqualTo(Tween.TransitionType.Cubic));
            Assert.That(options.Ease, Is.EqualTo(Tween.EaseType.Out));
        });
    }

    /// <summary>
    ///     验证传入 <see langword="null" /> 控件、选项或序列时立即抛出 <see cref="ArgumentNullException" />。
    /// </summary>
    [Test]
    public void MotionEntryPoints_WhenArgumentsNull_Should_ThrowArgumentNullException()
    {
        var options = new GodotUiMotionOptions();
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => GodotUiMotion.AnimateEntrance(null!));
            Assert.Throws<ArgumentNullException>(() => GodotUiMotion.AnimateEntrance(null!, options));
            Assert.Throws<ArgumentNullException>(() => GodotUiMotion.AnimatePopup(null!));
            Assert.Throws<ArgumentNullException>(() => GodotUiMotion.AnimatePopup(null!, options));
            Assert.Throws<ArgumentNullException>(() => GodotUiMotion.StaggerReveal(null!));
            Assert.Throws<ArgumentNullException>(() => GodotUiMotion.StaggerReveal(null!, options));
            Assert.Throws<ArgumentNullException>(() => GodotUiMotion.StaggerReveal([], (GodotUiMotionOptions)null!));
            Assert.Throws<ArgumentNullException>(() => GodotUiMotion.PulseHighlight(null!, Colors.White, Colors.White));
        });
    }

    /// <summary>
    ///     验证重复入场或跨类型重叠动效会取消前一次活动动效，并保留原始静止终态而不会捕获半透明/偏移中间态。
    /// </summary>
    [Test]
    public void MotionTrackState_OverlappingCalls_Should_CancelPreviousAndPreserveRestingState()
    {
        var state = new GodotUiMotionTrackState();
        var canceled = new List<object>();
        var restingColor = new Color(0.9f, 0.8f, 0.7f, 1f);
        var restingPosition = new Vector2(120f, 80f);
        var token1 = new object();
        var token2 = new object();

        var (firstColor, firstPosition, _) = state.BeginEntrance(restingColor, restingPosition, canceled.Add);
        state.AttachActive(token1);

        // 模拟前一次入场动效执行到一半时再次触发入场（此时控件处于半透明且有垂直偏移）。
        var midFadeColor = new Color(0.9f, 0.8f, 0.7f, 0.35f);
        var midOffsetPosition = new Vector2(120f, 87f);
        var (secondColor, secondPosition, _) = state.BeginEntrance(midFadeColor, midOffsetPosition, canceled.Add);
        state.AttachActive(token2);

        // 过期回调不应清空当前活动动效的终态记录。
        state.CompleteIfCurrent(token1);

        Assert.Multiple(() =>
        {
            Assert.That(firstColor, Is.EqualTo(restingColor));
            Assert.That(firstPosition, Is.EqualTo(restingPosition));
            Assert.That(secondColor, Is.EqualTo(restingColor));
            Assert.That(secondPosition, Is.EqualTo(restingPosition));
            Assert.That(canceled, Is.EqualTo((object[])[token1]));
            Assert.That(state.ActiveToken, Is.SameAs(token2));
        });

        // 随后切到脉冲高亮时应返回残留位移供归位，且当前活动动效完成时彻底清空状态。
        var pulseToken = new object();
        var (restorePosition, _) = state.BeginPulse(Colors.White, canceled.Add);
        state.AttachActive(pulseToken);
        state.CompleteIfCurrent(pulseToken);

        Assert.Multiple(() =>
        {
            Assert.That(restorePosition, Is.EqualTo(restingPosition));
            Assert.That(canceled, Is.EqualTo((object[])[token1, token2]));
            Assert.That(state.ActiveToken, Is.Null);
            Assert.That(state.RestingModulate, Is.Null);
            Assert.That(state.RestingPosition, Is.Null);
            Assert.That(state.RestingScale, Is.Null);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotUiMotion.CreateCompletionCallback" /> 生成的生产完成回调在被信号表强持有期间不会阻止弱引用目标回收，
    ///     且过期代次回调不会误清后续活动动效状态。
    /// </summary>
    [Test]
    public void MotionTrackState_GenerationCompletion_Should_IgnoreStaleAndAllowWeakTargetCollection()
    {
        var state = new GodotUiMotionTrackState();
        var canceled = new List<object>();

        var (weakTarget, heldCallback1, gen1) = AttachWeakTargetWithProductionCallback(state, canceled);
        var gen2 = state.NextGeneration();
        state.BeginPulse(Colors.White, canceled.Add);
        var heldCallback2 = GodotUiMotion.CreateCompletionCallback(state, gen2);
        state.AttachActive(new object(), gen2);

        // 即使模拟原生信号表仍强持有前一次动效的完成回调，触发该过期回调也不应影响当前活动动效。
        heldCallback1();
        Assert.Multiple(() =>
        {
            Assert.That(state.ActiveGeneration, Is.EqualTo(gen2));
            Assert.That(state.ActiveToken, Is.Not.Null);
            Assert.That(canceled, Has.Count.EqualTo(1));
            Assert.That(gen2, Is.GreaterThan(gen1));
        });

        // 在 heldCallback1 仍存活的条件下触发 GC，验证弱引用目标可被回收（证明回调闭包未形成强引用环）。
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.That(weakTarget.TryGetTarget(out _), Is.False);
        GC.KeepAlive(heldCallback1);

        // 触发当前代次的生产完成回调时应彻底重置状态。
        heldCallback2();
        Assert.Multiple(() =>
        {
            Assert.That(state.ActiveGeneration, Is.Zero);
            Assert.That(state.ActiveToken, Is.Null);
            Assert.That(state.RestingModulate, Is.Null);
        });
    }

    /// <summary>
    ///     验证折叠动画在中途反向展开时保留原始静止透明度，并在取消缩放类动效时返回待恢复的原始缩放。
    /// </summary>
    [Test]
    public void MotionTrackState_CollapsibleReversal_Should_PreserveOriginalRestingAlpha()
    {
        var state = new GodotUiMotionTrackState();
        var canceled = new List<object>();
        var restingColor = new Color(0.85f, 0.9f, 1f, 0.9f);
        var popupToken = new object();
        var collapseToken = new object();
        var expandToken = new object();

        // 先启动弹出动效，随后立即切入折叠，应取消弹出并返回原始静止缩放 Vector2.One。
        _ = state.BeginPopupOrStagger(restingColor, canceled.Add);
        state.AttachActive(popupToken);

        var (collapseResting, restoredScale) = state.BeginCollapsible(new Color(0.85f, 0.9f, 1f, 0.4f), canceled.Add);
        state.AttachActive(collapseToken);

        // 模拟折叠淡出至 alpha=0.2 时立即反向展开。
        var midFadeColor = new Color(0.85f, 0.9f, 1f, 0.2f);
        var (expandResting, secondScale) = state.BeginCollapsible(midFadeColor, canceled.Add);
        state.AttachActive(expandToken);

        Assert.Multiple(() =>
        {
            Assert.That(collapseResting, Is.EqualTo(restingColor));
            Assert.That(restoredScale, Is.EqualTo(Vector2.One));
            Assert.That(expandResting, Is.EqualTo(restingColor));
            Assert.That(secondScale, Is.Null);
            Assert.That(canceled, Is.EqualTo((object[])[popupToken, collapseToken]));
            Assert.That(state.RestingModulate, Is.EqualTo(restingColor));
        });

        state.CompleteIfCurrent(expandToken);
        Assert.That(state.RestingModulate, Is.Null);
    }

    /// <summary>
    ///     验证 <see cref="GodotUiMotion" /> 与 <see cref="GodotButtonFeedback" /> 共用的 UI 补间策略：
    ///     统一启用 <see cref="Tween.TweenPauseMode.Process" /> 并忽略 <c>Engine.TimeScale</c>，确保暂停态与慢动作下 UI 动效不冻结。
    /// </summary>
    [Test]
    public void UiTweenPolicy_Should_ProcessWhilePausedAndIgnoreTimeScale()
    {
        Tween.TweenPauseMode? observedPauseMode = null;
        bool? observedIgnoreTimeScale = null;

        GodotUiMotion.ApplyUiTweenPolicy(
            mode => observedPauseMode = mode,
            ignore => observedIgnoreTimeScale = ignore);

        Assert.Multiple(() =>
        {
            Assert.That(GodotUiMotion.UiTweenPauseMode, Is.EqualTo(Tween.TweenPauseMode.Process));
            Assert.That(GodotUiMotion.UiTweenIgnoreTimeScale, Is.True);
            Assert.That(observedPauseMode, Is.EqualTo(Tween.TweenPauseMode.Process));
            Assert.That(observedIgnoreTimeScale, Is.True);
            Assert.Throws<ArgumentNullException>(() => GodotUiMotion.ApplyUiTweenPolicy(null!, static _ => { }));
            Assert.Throws<ArgumentNullException>(() => GodotUiMotion.ApplyUiTweenPolicy(static _ => { }, null!));
        });
    }

    /// <summary>
    ///     验证折叠面板展开与收起起始高度解析：隐藏态展开始终从 <c>0</c> 起步（忽略残留 <c>Size.Y</c> 与 <c>CustomMinimumSize.Y</c>），
    ///     可见态中途反向展开保留当前裁剪高度，非有限或负值安全归零。
    /// </summary>
    [Test]
    public void CollapsibleStartHeightHelpers_Should_ZeroHiddenHostsAndPreserveMidTransitionHeight()
    {
        Assert.Multiple(() =>
        {
            // 隐藏态展开：即使残留旧 Size.Y 或 CustomMinimumSize.Y，也必须从 0 起步。
            Assert.That(GodotUiMotion.ResolveCollapsibleExpandStartHeight(wasHidden: true, customMinHeight: 0f, currentSizeHeight: 120f), Is.Zero);
            Assert.That(GodotUiMotion.ResolveCollapsibleExpandStartHeight(wasHidden: true, customMinHeight: 80f, currentSizeHeight: 120f), Is.Zero);

            // 可见态展开（如收起中途反向展开）：优先沿用 CustomMinimumSize.Y，其次回落当前 Size.Y。
            Assert.That(GodotUiMotion.ResolveCollapsibleExpandStartHeight(wasHidden: false, customMinHeight: 65f, currentSizeHeight: 90f), Is.EqualTo(65f));
            Assert.That(GodotUiMotion.ResolveCollapsibleExpandStartHeight(wasHidden: false, customMinHeight: 0f, currentSizeHeight: 90f), Is.EqualTo(90f));
            Assert.That(GodotUiMotion.ResolveCollapsibleExpandStartHeight(wasHidden: false, customMinHeight: float.NaN, currentSizeHeight: float.PositiveInfinity), Is.Zero);
            Assert.That(GodotUiMotion.ResolveCollapsibleExpandStartHeight(wasHidden: false, customMinHeight: -10f, currentSizeHeight: -5f), Is.Zero);

            // 收起起始高度：隐藏态归零；可见态优先取 Size.Y，其次回落 CustomMinimumSize.Y。
            Assert.That(GodotUiMotion.ResolveCollapsibleCollapseStartHeight(wasHidden: true, customMinHeight: 80f, currentSizeHeight: 120f), Is.Zero);
            Assert.That(GodotUiMotion.ResolveCollapsibleCollapseStartHeight(wasHidden: false, customMinHeight: 0f, currentSizeHeight: 120f), Is.EqualTo(120f));
            Assert.That(GodotUiMotion.ResolveCollapsibleCollapseStartHeight(wasHidden: false, customMinHeight: 80f, currentSizeHeight: 0f), Is.EqualTo(80f));
            Assert.That(GodotUiMotion.ResolveCollapsibleCollapseStartHeight(wasHidden: false, customMinHeight: float.NaN, currentSizeHeight: -1f), Is.Zero);
        });
    }

    /// <summary>
    ///     验证折叠编排在展开残留旧高度的隐藏面板时先捕获隐藏态、再显示内容、在首帧补间前将裁剪高度归零并初始化淡入位移起势。
    /// </summary>
    [Test]
    public void ExecuteCollapsibleTransition_WhenReopeningHiddenHostWithStaleSize_Should_CaptureVisibilityAndZeroHeightBeforeTween()
    {
        var visible = false;
        var customMinY = 0f;
        const float staleSizeY = 148f;
        var events = new List<string>();
        float? tweenStart = null;
        float? tweenTarget = null;
        var snapped = false;

        var animated = GodotUiMotion.ExecuteCollapsibleTransition(
            expand: true,
            reducedMotion: false,
            globalReducedMotion: false,
            ownerReady: true,
            readWasHidden: () =>
            {
                events.Add(visible ? "readVisible" : "readHidden");
                return !visible;
            },
            readCustomMinY: () => customMinY,
            readSizeY: () => staleSizeY,
            prepareContent: () =>
            {
                visible = true;
                events.Add("prepareContent");
                return 160f;
            },
            writeCustomMinY: h =>
            {
                customMinY = h;
                events.Add("writeMinY");
            },
            initializeHiddenReveal: () => events.Add("initReveal"),
            snapState: () => snapped = true,
            startExpandTween: (s, t) =>
            {
                tweenStart = s;
                tweenTarget = t;
                events.Add("startExpand");
            },
            startCollapseTween: _ => Assert.Fail("展开流程不应触发收起补间。"),
            onSnapped: () => Assert.Fail("正常展开流程不应触发立即落位回调。"));

        Assert.Multiple(() =>
        {
            Assert.That(animated, Is.True);
            Assert.That(snapped, Is.False);
            Assert.That(visible, Is.True);
            Assert.That(customMinY, Is.Zero);
            Assert.That(tweenStart, Is.Zero);
            Assert.That(tweenTarget, Is.EqualTo(160f));
            Assert.That(events, Is.EqualTo((string[])["readHidden", "prepareContent", "writeMinY", "initReveal", "startExpand"]));
        });
    }

    /// <summary>
    ///     验证折叠编排在对已隐藏容器重复调用收起时直接静默落位并跳过补间与回弹，而在收起中途反向展开时保留当前高度且不重置淡入。
    /// </summary>
    [Test]
    public void ExecuteCollapsibleTransition_WhenCollapsingHiddenHostOrReversingMidCollapse_Should_BehaveDeterministically()
    {
        var snapCount = 0;
        var snappedCallbackCount = 0;
        var collapseStarted = false;

        var collapseAnimated = GodotUiMotion.ExecuteCollapsibleTransition(
            expand: false,
            reducedMotion: false,
            globalReducedMotion: false,
            ownerReady: true,
            readWasHidden: () => true,
            readCustomMinY: () => 0f,
            readSizeY: () => 120f,
            prepareContent: () => 120f,
            writeCustomMinY: _ => Assert.Fail("已隐藏容器收起不应写入补间起始高度。"),
            initializeHiddenReveal: () => Assert.Fail("收起不应初始化隐藏起势。"),
            snapState: () => snapCount++,
            startExpandTween: (_, _) => Assert.Fail("收起不应触发展开补间。"),
            startCollapseTween: _ => collapseStarted = true,
            onSnapped: () => snappedCallbackCount++);

        var reverseMinY = 64f;
        var revealInitialized = false;
        float? reverseStart = null;
        var reverseAnimated = GodotUiMotion.ExecuteCollapsibleTransition(
            expand: true,
            reducedMotion: false,
            globalReducedMotion: false,
            ownerReady: true,
            readWasHidden: () => false,
            readCustomMinY: () => reverseMinY,
            readSizeY: () => 96f,
            prepareContent: () => 160f,
            writeCustomMinY: h => reverseMinY = h,
            initializeHiddenReveal: () => revealInitialized = true,
            snapState: () => Assert.Fail("可见态反向展开不应直接落位。"),
            startExpandTween: (s, _) => reverseStart = s,
            startCollapseTween: _ => Assert.Fail("反向展开不应触发收起补间。"),
            onSnapped: () => Assert.Fail("反向展开不应触发立即落位回调。"));

        Assert.Multiple(() =>
        {
            Assert.That(collapseAnimated, Is.False);
            Assert.That(collapseStarted, Is.False);
            Assert.That(snapCount, Is.EqualTo(1));
            Assert.That(snappedCallbackCount, Is.EqualTo(1));

            Assert.That(reverseAnimated, Is.True);
            Assert.That(revealInitialized, Is.False);
            Assert.That(reverseMinY, Is.EqualTo(64f));
            Assert.That(reverseStart, Is.EqualTo(64f));
        });
    }

    /// <summary>
    ///     验证折叠动效在中途反向切换时只捕获一次原始水平布局，且立即落位会复原水平布局并关闭静止裁剪，
    ///     正常播放补间期间则先开启裁剪掩码。
    /// </summary>
    [Test]
    public void CollapsibleLayoutSnapshotAndClipToggle_Should_PreserveOriginalAnchorsAndReleaseStaticClip()
    {
        var state = new GodotUiMotionTrackState();
        var originalLayout = new GodotUiMotionTrackState.CollapsibleLayoutSnapshot(AnchorRight: 1f, OffsetLeft: 4f, OffsetRight: -4f);
        var clobberedLayout = new GodotUiMotionTrackState.CollapsibleLayoutSnapshot(AnchorRight: 0f, OffsetLeft: 0f, OffsetRight: 0f);
        var (_, _, firstLayout) = state.BeginCollapsible(Colors.White, originalLayout, cancelActive: null);
        state.AttachActive(new object());
        var (_, _, reversedLayout) = state.BeginCollapsible(new Color(1f, 1f, 1f, 0.4f), clobberedLayout, cancelActive: null);

        var clipHistory = new List<bool>();
        var restoredCount = 0;
        var snappedAnimated = GodotUiMotion.ExecuteCollapsibleTransition(
            expand: true, reducedMotion: true, globalReducedMotion: false, ownerReady: true,
            readWasHidden: () => true, readCustomMinY: () => 0f, readSizeY: () => 0f, prepareContent: () => 120f,
            writeCustomMinY: _ => { }, setClipContents: clipHistory.Add, restoreContentLayout: () => restoredCount++,
            initializeHiddenReveal: () => { }, snapState: () => { },
            startExpandTween: (_, _) => Assert.Fail("减少动态模式不应启动补间。"),
            startCollapseTween: _ => Assert.Fail("展开不应启动收起补间。"),
            onSnapped: () => { });

        var tweenClipHistory = new List<bool>();
        var tweenAnimated = GodotUiMotion.ExecuteCollapsibleTransition(
            expand: true, reducedMotion: false, globalReducedMotion: false, ownerReady: true,
            readWasHidden: () => true, readCustomMinY: () => 0f, readSizeY: () => 0f, prepareContent: () => 140f,
            writeCustomMinY: _ => { }, setClipContents: tweenClipHistory.Add,
            restoreContentLayout: () => Assert.Fail("补间启动阶段不应提前恢复布局。"),
            initializeHiddenReveal: () => { }, snapState: () => Assert.Fail("动画模式不应直接落位。"),
            startExpandTween: (_, _) => { }, startCollapseTween: _ => Assert.Fail("展开不应启动收起补间。"),
            onSnapped: () => Assert.Fail("动画模式不应触发落位回调。"));

        Assert.Multiple(() =>
        {
            Assert.That(firstLayout, Is.EqualTo(originalLayout));
            Assert.That(reversedLayout, Is.EqualTo(originalLayout));
            Assert.That(state.RestingCollapsibleLayout, Is.EqualTo(originalLayout));
            Assert.That(snappedAnimated, Is.False);
            Assert.That(restoredCount, Is.EqualTo(1));
            Assert.That(clipHistory, Is.EqualTo((bool[])[false]));
            Assert.That(tweenAnimated, Is.True);
            Assert.That(tweenClipHistory, Is.EqualTo((bool[])[true]));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotCollapsibleContainer" /> 纯托管最小高度、子控件矩形、起势高度与动画门控逻辑。
    /// </summary>
    [Test]
    public void GodotCollapsibleContainer_PureLayoutHelpers_Should_ComputeDeterministicGeometry()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotCollapsibleContainer.ResolveMinimumHeight(hasContent: false, isVisible: true, contentVisible: true, isExpanded: true, -1f, 80f), Is.Zero);
            Assert.That(GodotCollapsibleContainer.ResolveMinimumHeight(hasContent: true, isVisible: false, contentVisible: true, isExpanded: true, -1f, 80f), Is.Zero);
            Assert.That(GodotCollapsibleContainer.ResolveMinimumHeight(hasContent: true, isVisible: true, contentVisible: true, isExpanded: false, -1f, 80f), Is.Zero);
            Assert.That(GodotCollapsibleContainer.ResolveMinimumHeight(hasContent: true, isVisible: true, contentVisible: true, isExpanded: true, 42f, 80f), Is.EqualTo(42f));
            Assert.That(GodotCollapsibleContainer.ResolveMinimumHeight(hasContent: true, isVisible: true, contentVisible: true, isExpanded: true, -1f, 80f), Is.EqualTo(80f));
            Assert.That(GodotCollapsibleContainer.ResolveMinimumHeight(hasContent: true, isVisible: true, contentVisible: true, isExpanded: true, -1f, 0f), Is.EqualTo(1f));

            Assert.That(GodotCollapsibleContainer.ResolveChildFitRect(260f, 120f, animatedHeight: -1f, animatedOffsetY: -8f), Is.EqualTo(new Rect2(0f, 0f, 260f, 120f)));
            Assert.That(GodotCollapsibleContainer.ResolveChildFitRect(260f, 120f, animatedHeight: 40f, animatedOffsetY: -6f), Is.EqualTo(new Rect2(0f, -6f, 260f, 120f)));

            Assert.That(GodotCollapsibleContainer.ResolveExpandOrCollapseStartHeight(isVisible: false, 50f, 120f, 100f), Is.Zero);
            Assert.That(GodotCollapsibleContainer.ResolveExpandOrCollapseStartHeight(isVisible: true, 48f, 120f, 100f), Is.EqualTo(48f));
            Assert.That(GodotCollapsibleContainer.ResolveExpandOrCollapseStartHeight(isVisible: true, -1f, 120f, 100f), Is.EqualTo(120f));
            Assert.That(GodotCollapsibleContainer.ResolveExpandOrCollapseStartHeight(isVisible: true, -1f, 0f, 100f), Is.EqualTo(100f));

            Assert.That(GodotCollapsibleContainer.ShouldAnimateTransition(animate: true, reducedMotion: false, globalReducedMotion: false, isInsideTree: true, 0f, 100f), Is.True);
            Assert.That(GodotCollapsibleContainer.ShouldAnimateTransition(animate: false, reducedMotion: false, globalReducedMotion: false, isInsideTree: true, 0f, 100f), Is.False);
            Assert.That(GodotCollapsibleContainer.ShouldAnimateTransition(animate: true, reducedMotion: true, globalReducedMotion: false, isInsideTree: true, 0f, 100f), Is.False);
            Assert.That(GodotCollapsibleContainer.ShouldAnimateTransition(animate: true, reducedMotion: false, globalReducedMotion: true, isInsideTree: true, 0f, 100f), Is.False);
            Assert.That(GodotCollapsibleContainer.ShouldAnimateTransition(animate: true, reducedMotion: false, globalReducedMotion: false, isInsideTree: false, 0f, 100f), Is.False);
            Assert.That(GodotCollapsibleContainer.ShouldAnimateTransition(animate: true, reducedMotion: false, globalReducedMotion: false, isInsideTree: true, 100f, 100.5f), Is.False);

            var restingTint = new Color(0.9f, 0.95f, 1f, 0.85f);
            var settledCollapsed = GodotCollapsibleContainer.ResolveSettledVisualState(isExpanded: false, restingTint);
            var settledExpanded = GodotCollapsibleContainer.ResolveSettledVisualState(isExpanded: true, restingTint);
            Assert.That(settledCollapsed, Is.EqualTo((false, false, restingTint)));
            Assert.That(settledExpanded, Is.EqualTo((true, true, restingTint)));
        });
    }

    /// <summary>
    ///     验证折叠动效在取消或被其他动效/新折叠宿主替换时会执行旧宿主 <c>ClipContents</c> 清理回调，
    ///     而在正常完成（<see cref="GodotUiMotionTrackState.CompleteIfCurrent(object)" /> / <see cref="GodotUiMotionTrackState.Reset" />）时不重复触发清理。
    /// </summary>
    [Test]
    public void MotionTrackState_CollapsibleHostCleanup_Should_RunOnCancelOrReplacementAndClearOnNormalCompletion()
    {
        var state = new GodotUiMotionTrackState();
        var originalLayout = new GodotUiMotionTrackState.CollapsibleLayoutSnapshot(AnchorRight: 1f, OffsetLeft: 2f, OffsetRight: -2f);
        var hostACleanups = 0;
        var hostBCleanups = 0;

        _ = state.BeginCollapsible(Colors.White, originalLayout, cancelActive: null, () => hostACleanups++);
        state.AttachActive(new object());

        // 中途取消应释放宿主 A 裁剪且幂等（二次调用不重复触发）。
        state.RunAndClearCollapsibleHostCleanup();
        state.RunAndClearCollapsibleHostCleanup();

        // 重新启动后被另一个宿主替换应先释放宿主 A，并保留原始水平布局快照；随后被入场动效替换应释放宿主 B。
        _ = state.BeginCollapsible(Colors.White, originalLayout, cancelActive: null, () => hostACleanups++);
        state.AttachActive(new object());
        var (_, _, preservedLayout) = state.BeginCollapsible(
            new Color(1f, 1f, 1f, 0.5f),
            new GodotUiMotionTrackState.CollapsibleLayoutSnapshot(AnchorRight: 0f, OffsetLeft: 0f, OffsetRight: 0f),
            cancelActive: null,
            () => hostBCleanups++);
        state.AttachActive(new object());
        _ = state.BeginEntrance(Colors.White, Vector2.Zero, cancelActive: null);

        // 正常完成应清空清理回调而不重复调用。
        var completedCleanups = 0;
        var completionToken = new object();
        _ = state.BeginCollapsible(Colors.White, originalLayout, cancelActive: null, () => completedCleanups++);
        state.AttachActive(completionToken);
        state.CompleteIfCurrent(completionToken);
        state.RunAndClearCollapsibleHostCleanup();

        Assert.Multiple(() =>
        {
            Assert.That(hostACleanups, Is.EqualTo(2));
            Assert.That(hostBCleanups, Is.EqualTo(1));
            Assert.That(preservedLayout, Is.EqualTo(originalLayout));
            Assert.That(completedCleanups, Is.Zero);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotTextScaleCoordinator.GlobalScaleFactorChanged" /> 仅在缩放系数实际变更时触发，并随协调器档位切换联动广播。
    /// </summary>
    [Test]
    public void GodotTextScaleCoordinator_GlobalScaleFactorChanged_Should_FireOnlyOnRealChange()
    {
        var previousScale = GodotTextScaleCoordinator.GlobalScaleFactor;
        var notifications = 0;
        void OnScaleChanged(object? sender, EventArgs e) => notifications++;

        GodotTextScaleCoordinator.GlobalScaleFactorChanged += OnScaleChanged;
        try
        {
            GodotTextScaleCoordinator.SetGlobalScaleFactor(1.0f, applyToControls: false);
            notifications = 0;

            GodotTextScaleCoordinator.SetGlobalScaleFactor(1.0f, applyToControls: false);
            Assert.That(notifications, Is.Zero);

            GodotTextScaleCoordinator.SetGlobalScaleFactor(1.25f, applyToControls: false);
            Assert.That(notifications, Is.EqualTo(1));

            using var coordinator = GodotTextScaleCoordinator.CreateDefault();
            coordinator.SetPreset(GodotTextScalePreset.ExtraLarge, applyToSceneTree: false);
            Assert.That(notifications, Is.EqualTo(2));
        }
        finally
        {
            GodotTextScaleCoordinator.GlobalScaleFactorChanged -= OnScaleChanged;
            GodotTextScaleCoordinator.SetGlobalScaleFactor(previousScale, applyToControls: false);
        }
    }

    /// <summary>
    ///     验证 <see cref="GodotUiLayoutMeasure.ComputeEffectiveViewportHeightPx" /> 正确区分独立 <see cref="SubViewport" />、
    ///     无头哑渲染器与不同物理窗口拉伸倍率（720p/1080p/1440p/4K）。
    /// </summary>
    [Test]
    public void GodotUiLayoutMeasure_ComputeEffectiveViewportHeightPx_Should_NormalizeStretchSubViewportAndHeadless()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotUiLayoutMeasure.ComputeEffectiveViewportHeightPx(512f, 2160, isSubViewport: true, isHeadless: false), Is.EqualTo(512f));
            Assert.That(GodotUiLayoutMeasure.ComputeEffectiveViewportHeightPx(1080f, 64, isSubViewport: false, isHeadless: true), Is.EqualTo(1080f));
            Assert.That(GodotUiLayoutMeasure.ComputeEffectiveViewportHeightPx(1080f, 64, isSubViewport: false, isHeadless: false), Is.EqualTo(1080f));
            Assert.That(GodotUiLayoutMeasure.ComputeEffectiveViewportHeightPx(1080f, 720, isSubViewport: false, isHeadless: false), Is.EqualTo(720f).Within(0.01f));
            Assert.That(GodotUiLayoutMeasure.ComputeEffectiveViewportHeightPx(1080f, 1080, isSubViewport: false, isHeadless: false), Is.EqualTo(1080f).Within(0.01f));
            Assert.That(GodotUiLayoutMeasure.ComputeEffectiveViewportHeightPx(1080f, 1440, isSubViewport: false, isHeadless: false), Is.EqualTo(1440f).Within(0.01f));
            Assert.That(GodotUiLayoutMeasure.ComputeEffectiveViewportHeightPx(1080f, 2160, isSubViewport: false, isHeadless: false), Is.EqualTo(2160f).Within(0.01f));
            Assert.That(GodotUiLayoutMeasure.ComputeEffectiveViewportHeightPx(1080f, 4320, isSubViewport: false, isHeadless: false), Is.EqualTo(3240f).Within(0.01f));

            // 1920x1080 逻辑视口在 1600x1200 物理窗口下：Keep 黑边模式按宽度 0.8333 缩放 -> 900f；KeepHeight 保持 1200f。
            Assert.That(
                GodotUiLayoutMeasure.ComputeEffectiveViewportHeightPx(
                    new Vector2(1920f, 1080f),
                    new Vector2I(1600, 1200),
                    Window.ContentScaleAspectEnum.Keep,
                    isSubViewport: false,
                    isHeadless: false),
                Is.EqualTo(900f).Within(0.01f));
            Assert.That(
                GodotUiLayoutMeasure.ComputeEffectiveViewportHeightPx(
                    new Vector2(1920f, 1080f),
                    new Vector2I(1600, 1200),
                    Window.ContentScaleAspectEnum.KeepHeight,
                    isSubViewport: false,
                    isHeadless: false),
                Is.EqualTo(1200f).Within(0.01f));
            Assert.That(
                GodotUiLayoutMeasure.ComputeEffectiveViewportHeightPx(
                    new Vector2(1920f, 1080f),
                    new Vector2I(1600, 1200),
                    Window.ContentScaleAspectEnum.KeepWidth,
                    isSubViewport: false,
                    isHeadless: false),
                Is.EqualTo(900f).Within(0.01f));
        });
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference<object> WeakTarget, Action HeldCallback, long Generation)
        AttachWeakTargetWithProductionCallback(
            GodotUiMotionTrackState state,
            List<object> canceled)
    {
        var target = new object();
        var weakRef = new WeakReference<object>(target);
        state.BeginPulse(Colors.White, canceled.Add);
        var gen = state.NextGeneration();
        var callback = GodotUiMotion.CreateCompletionCallback(state, gen);
        state.AttachActive(weakRef, gen);
        return (weakRef, callback, gen);
    }
}
