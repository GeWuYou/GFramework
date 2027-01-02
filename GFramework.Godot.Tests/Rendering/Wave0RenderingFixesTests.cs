// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Rendering;
using Godot;

namespace GFramework.Godot.Tests.Rendering;

/// <summary>
///     验证 Wave 0 渲染与子视口可靠性修复：
///     <see cref="GodotMsaaProbe" /> 2D/3D MSAA 分流与 <see cref="GodotSubViewportResolution.ResolveRequestedMsaa" /> 映射、
///     <see cref="GodotShaderPrewarmer" /> 2D 实例化与 3D 网格预热队列路由、
///     <see cref="SubViewportBakeGate" /> 多画布计数屏障/跨帧守卫/有限重武装重试，
///     以及 <see cref="ThrottledSubViewportController" /> 未消费 <c>Once</c> 保护策略。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class Wave0RenderingFixesTests
{
    /// <summary>验证 <see cref="GodotMsaaProbe" /> 严格区分 2D 与 3D MSAA 兼容回退，并保持既有 <c>ResolveSafeMsaa</c> 语义。</summary>
    [Test]
    public void GodotMsaaProbe_ResolveSafeMsaa2DAnd3D_Should_DistinguishCompatibilityAndHeadless()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotMsaaProbe.ResolveSafeMsaa2D(Viewport.Msaa.Msaa2X, "gl_compatibility"), Is.EqualTo(Viewport.Msaa.Disabled));
            Assert.That(GodotMsaaProbe.ResolveSafeMsaa2D(Viewport.Msaa.Msaa4X, "GL_COMPATIBILITY"), Is.EqualTo(Viewport.Msaa.Disabled));
            Assert.That(GodotMsaaProbe.ResolveSafeMsaa2D(Viewport.Msaa.Msaa8X, "gl_compatibility"), Is.EqualTo(Viewport.Msaa.Disabled));
            Assert.That(GodotMsaaProbe.ResolveSafeMsaa2D(Viewport.Msaa.Msaa4X, "forward_plus"), Is.EqualTo(Viewport.Msaa.Msaa4X));
            Assert.That(GodotMsaaProbe.ResolveSafeMsaa2D(Viewport.Msaa.Msaa8X, "forward_plus"), Is.EqualTo(Viewport.Msaa.Msaa8X));
            Assert.That(GodotMsaaProbe.ResolveSafeMsaa2D(Viewport.Msaa.Msaa4X, "forward_plus", isHeadless: true), Is.EqualTo(Viewport.Msaa.Disabled));
            Assert.That(GodotMsaaProbe.ResolveSafeMsaa2D(Viewport.Msaa.Disabled, "forward_plus"), Is.EqualTo(Viewport.Msaa.Disabled));

            Assert.That(GodotMsaaProbe.ResolveSafeMsaa3D(Viewport.Msaa.Msaa2X, "gl_compatibility"), Is.EqualTo(Viewport.Msaa.Msaa2X));
            Assert.That(GodotMsaaProbe.ResolveSafeMsaa3D(Viewport.Msaa.Msaa4X, "gl_compatibility"), Is.EqualTo(Viewport.Msaa.Msaa4X));
            Assert.That(GodotMsaaProbe.ResolveSafeMsaa3D(Viewport.Msaa.Msaa8X, "gl_compatibility"), Is.EqualTo(Viewport.Msaa.Msaa4X));
            Assert.That(GodotMsaaProbe.ResolveSafeMsaa3D(Viewport.Msaa.Msaa8X, "GL_COMPATIBILITY"), Is.EqualTo(Viewport.Msaa.Msaa4X));
            Assert.That(GodotMsaaProbe.ResolveSafeMsaa3D(Viewport.Msaa.Msaa8X, "forward_plus"), Is.EqualTo(Viewport.Msaa.Msaa8X));
            Assert.That(GodotMsaaProbe.ResolveSafeMsaa3D(Viewport.Msaa.Msaa4X, "gl_compatibility", isHeadless: true), Is.EqualTo(Viewport.Msaa.Disabled));

            Assert.That(
                GodotMsaaProbe.ResolveSafeMsaa(Viewport.Msaa.Msaa8X, "gl_compatibility"),
                Is.EqualTo(GodotMsaaProbe.ResolveSafeMsaa3D(Viewport.Msaa.Msaa8X, "gl_compatibility")));
            Assert.That(
                GodotMsaaProbe.ResolveSafeMsaa(Viewport.Msaa.Msaa8X, "forward_plus", isHeadless: true),
                Is.EqualTo(Viewport.Msaa.Disabled));
        });
    }

    /// <summary>验证 <see cref="GodotSubViewportResolution.ResolveRequestedMsaa" /> 分别将 2D/3D 轴路由到对应的 MSAA 兼容策略。</summary>
    [Test]
    public void GodotSubViewportResolution_ResolveRequestedMsaa_Should_Apply2DAnd3DPoliciesIndependently()
    {
        var compatBoth = GodotSubViewportResolution.ResolveRequestedMsaa(
            Viewport.Msaa.Msaa8X,
            Viewport.Msaa.Msaa8X,
            "gl_compatibility",
            isHeadless: false);
        var forwardBoth = GodotSubViewportResolution.ResolveRequestedMsaa(
            Viewport.Msaa.Msaa4X,
            Viewport.Msaa.Msaa8X,
            "forward_plus",
            isHeadless: false);
        var compatOnly2D = GodotSubViewportResolution.ResolveRequestedMsaa(
            Viewport.Msaa.Msaa4X,
            requestedMsaa3D: null,
            "gl_compatibility",
            isHeadless: false);
        var compatOnly3D = GodotSubViewportResolution.ResolveRequestedMsaa(
            requestedMsaa2D: null,
            Viewport.Msaa.Msaa8X,
            "gl_compatibility",
            isHeadless: false);
        var headlessBoth = GodotSubViewportResolution.ResolveRequestedMsaa(
            Viewport.Msaa.Msaa4X,
            Viewport.Msaa.Msaa4X,
            "forward_plus",
            isHeadless: true);

        Assert.Multiple(() =>
        {
            Assert.That(compatBoth, Is.EqualTo((Viewport.Msaa.Disabled, Viewport.Msaa.Msaa4X)));
            Assert.That(forwardBoth, Is.EqualTo((Viewport.Msaa.Msaa4X, Viewport.Msaa.Msaa8X)));
            Assert.That(compatOnly2D, Is.EqualTo((Viewport.Msaa.Disabled, (Viewport.Msaa?)null)));
            Assert.That(compatOnly3D, Is.EqualTo(((Viewport.Msaa?)null, Viewport.Msaa.Msaa4X)));
            Assert.That(headlessBoth, Is.EqualTo((Viewport.Msaa.Disabled, Viewport.Msaa.Disabled)));
        });
    }

    /// <summary>验证 <see cref="GodotShaderPrewarmer" /> 新增 <c>PrewarmInstanced2D</c> 与 <c>PrewarmMesh3D</c> 四段队列路由与代次决策。</summary>
    [Test]
    public void GodotShaderPrewarmer_FourBucketStateMachine_Should_RouteInstanced2DAndMesh3D()
    {
        var instancedEntry = new GodotShaderPrewarmer.PrewarmInstanced2DEntry(Material: null!);
        var mesh3DEntry = new GodotShaderPrewarmer.PrewarmMesh3DEntry(Material: null!);

        Assert.Multiple(() =>
        {
            Assert.That(instancedEntry.Texture, Is.Null);
            Assert.That(instancedEntry.Mesh, Is.Null);
            Assert.That(mesh3DEntry.Mesh, Is.Null);

            Assert.That(GodotShaderPrewarmer.ComputeTotalPrewarmCount(2, 1, 2, 3), Is.EqualTo(8));
            Assert.That(GodotShaderPrewarmer.ComputeTotalPrewarmCount(-1, 2, -2, 1), Is.EqualTo(3));

            Assert.That(
                GodotShaderPrewarmer.ResolveItemKindForIndex(0, canvasMaterialCount: 2, particleEntryCount: 1, instanced2DCount: 2),
                Is.EqualTo(GodotShaderPrewarmer.PrewarmItemKind.CanvasMaterial));
            Assert.That(
                GodotShaderPrewarmer.ResolveItemKindForIndex(1, canvasMaterialCount: 2, particleEntryCount: 1, instanced2DCount: 2),
                Is.EqualTo(GodotShaderPrewarmer.PrewarmItemKind.CanvasMaterial));
            Assert.That(
                GodotShaderPrewarmer.ResolveItemKindForIndex(2, canvasMaterialCount: 2, particleEntryCount: 1, instanced2DCount: 2),
                Is.EqualTo(GodotShaderPrewarmer.PrewarmItemKind.GpuParticles));
            Assert.That(
                GodotShaderPrewarmer.ResolveItemKindForIndex(3, canvasMaterialCount: 2, particleEntryCount: 1, instanced2DCount: 2),
                Is.EqualTo(GodotShaderPrewarmer.PrewarmItemKind.PrewarmInstanced2D));
            Assert.That(
                GodotShaderPrewarmer.ResolveItemKindForIndex(4, canvasMaterialCount: 2, particleEntryCount: 1, instanced2DCount: 2),
                Is.EqualTo(GodotShaderPrewarmer.PrewarmItemKind.PrewarmInstanced2D));
            Assert.That(
                GodotShaderPrewarmer.ResolveItemKindForIndex(5, canvasMaterialCount: 2, particleEntryCount: 1, instanced2DCount: 2),
                Is.EqualTo(GodotShaderPrewarmer.PrewarmItemKind.PrewarmMesh3D));

            Assert.That(
                GodotShaderPrewarmer.EvaluateDeferredAttach(scheduledGeneration: 3, currentGeneration: 4, isValidInTree: true, isRunning: true),
                Is.EqualTo(GodotShaderPrewarmer.DeferredAttachDecision.IgnoreStale));
            Assert.That(
                GodotShaderPrewarmer.EvaluateDeferredAttach(scheduledGeneration: 4, currentGeneration: 4, isValidInTree: true, isRunning: false),
                Is.EqualTo(GodotShaderPrewarmer.DeferredAttachDecision.DisposeOrphan));
            Assert.That(
                GodotShaderPrewarmer.EvaluateDeferredAttach(scheduledGeneration: 4, currentGeneration: 4, isValidInTree: true, isRunning: true),
                Is.EqualTo(GodotShaderPrewarmer.DeferredAttachDecision.Attach));
        });
    }

    /// <summary>验证 <see cref="SubViewportBakeGate" /> 的多画布计数屏障、同帧防误判守卫与 <c>TryBeginDraw</c> 协同语义。</summary>
    [Test]
    public void SubViewportBakeGate_MultiCanvasAndCrossFrameBarrier_Should_WaitForAllCanvasesAndNewFrame()
    {
        var serverMode = RenderingServer.ViewportUpdateMode.Disabled;
        var gate = new SubViewportBakeGate(
            requiredFrames: 1,
            stallWatchdogFrames: 4,
            maxStallRetries: 0,
            isHeadless: false,
            updateModeProbe: () => serverMode);

        var serial = gate.BeginBake(expectedCanvasDraws: 2);
        var pollBeforeDraws = gate.PollReadiness(probeOverride: null, currentFrame: 10UL);
        var firstDrawDone = gate.NotifyCanvasDrawn(currentFrame: 10UL);
        var pollAfterOneDraw = gate.PollReadiness(probeOverride: null, currentFrame: 10UL);
        var secondDrawDone = gate.NotifyCanvasDrawn(currentFrame: 10UL);
        var pollSameFrame = gate.PollReadiness(probeOverride: null, currentFrame: 10UL);
        var pollNextFrame = gate.PollReadiness(probeOverride: null, currentFrame: 11UL);

        Assert.Multiple(() =>
        {
            Assert.That(serial, Is.EqualTo(1L));
            Assert.That(pollBeforeDraws, Is.False);
            Assert.That(firstDrawDone, Is.False);
            Assert.That(pollAfterOneDraw, Is.False);
            Assert.That(secondDrawDone, Is.True);
            Assert.That(gate.DrawSubmittedFrame, Is.EqualTo(10UL));
            Assert.That(pollSameFrame, Is.False);
            Assert.That(pollNextFrame, Is.True);
            Assert.That(gate.State, Is.EqualTo(SubViewportBakeState.Ready));
            Assert.That(gate.HasReadyTexture, Is.True);
            Assert.That(gate.ReadySerial, Is.EqualTo(1L));
            Assert.That(gate.WasCompletedByWatchdog, Is.False);
        });

        _ = gate.BeginBake(expectedCanvasDraws: 2);
        using (var firstScope = EnterRequiredDraw(gate))
        {
            Assert.That(firstScope.Entered, Is.True);
            Assert.That(gate.State, Is.EqualTo(SubViewportBakeState.PendingDraw));
            Assert.That(gate.CompletedCanvasDraws, Is.EqualTo(1));
        }

        using (var secondScope = EnterRequiredDraw(gate))
        {
            Assert.That(secondScope.Entered, Is.True);
            Assert.That(gate.State, Is.EqualTo(SubViewportBakeState.DrawSubmitted));
            Assert.That(gate.CompletedCanvasDraws, Is.EqualTo(2));
        }

        _ = gate.BeginBake(expectedCanvasDraws: 1, requireCanvasNotification: true);
        Assert.That(gate.MarkDrawSubmitted(submittedFrame: 20UL), Is.True);
        Assert.That(gate.PollReadiness(probeOverride: null, currentFrame: 20UL), Is.False);
        Assert.That(gate.PollReadiness(probeOverride: null, currentFrame: 21UL), Is.True);
        Assert.That(() => gate.BeginBake(expectedCanvasDraws: 0), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    /// <summary>验证 <see cref="SubViewportBakeGate" /> 在有限重武装重试后保留提交态且 GPU 恢复时正常进入 Ready。</summary>
    [Test]
    public void SubViewportBakeGate_FiniteStallRetries_Should_RecoverAfterRearm()
    {
        var serverMode = RenderingServer.ViewportUpdateMode.Once;
        var rearmCount = 0;
        var gate = new SubViewportBakeGate(
            requiredFrames: 1,
            stallWatchdogFrames: 2,
            maxStallRetries: 2,
            isHeadless: false,
            updateModeProbe: () => serverMode);

        _ = gate.BeginBake(expectedCanvasDraws: 1);
        Assert.That(gate.MarkDrawSubmitted(submittedFrame: 100UL), Is.True);
        Assert.That(gate.PollReadiness(probeOverride: null, currentFrame: 101UL, onRearm: () => rearmCount++), Is.False);
        Assert.That(gate.PollReadiness(probeOverride: null, currentFrame: 102UL, onRearm: () => rearmCount++), Is.False);

        Assert.Multiple(() =>
        {
            Assert.That(rearmCount, Is.EqualTo(1));
            Assert.That(gate.State, Is.EqualTo(SubViewportBakeState.DrawSubmitted));
            Assert.That(gate.ShouldRenderThisFrame, Is.True);
            Assert.That(gate.StallRetriesUsed, Is.EqualTo(1));
            Assert.That(gate.RearmRetryCount, Is.EqualTo(1L));
            Assert.That(gate.WatchdogFallbackCount, Is.Zero);
            Assert.That(gate.DrawSubmittedFrame, Is.EqualTo(102UL));
        });

        // 重武装同帧仍受跨帧守卫保护，下一帧 GPU 完成时无需重新提交画布即可转入 Ready。
        serverMode = RenderingServer.ViewportUpdateMode.Disabled;
        Assert.That(gate.PollReadiness(probeOverride: null, currentFrame: 102UL, onRearm: () => rearmCount++), Is.False);
        Assert.That(gate.PollReadiness(probeOverride: null, currentFrame: 103UL, onRearm: () => rearmCount++), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(gate.HasReadyTexture, Is.True);
            Assert.That(gate.WasCompletedByWatchdog, Is.False);
            Assert.That(gate.WatchdogFallbackCount, Is.Zero);
        });
    }

    /// <summary>验证 <see cref="SubViewportBakeGate" /> 耗尽重武装重试上限后自动回退看门狗兜底，并拒绝负重试次数。</summary>
    [Test]
    public void SubViewportBakeGate_FiniteStallRetries_Should_FallbackToWatchdogWhenExhausted()
    {
        var exhaustedRearms = 0;
        var stuckGate = new SubViewportBakeGate(
            requiredFrames: 1,
            stallWatchdogFrames: 2,
            maxStallRetries: 1,
            isHeadless: false,
            updateModeProbe: static () => RenderingServer.ViewportUpdateMode.Once);

        _ = stuckGate.BeginBake(expectedCanvasDraws: 1);
        Assert.That(stuckGate.MarkDrawSubmitted(submittedFrame: 200UL), Is.True);
        Assert.That(stuckGate.PollReadiness(probeOverride: null, currentFrame: 201UL, onRearm: () => exhaustedRearms++), Is.False);
        Assert.That(stuckGate.PollReadiness(probeOverride: null, currentFrame: 202UL, onRearm: () => exhaustedRearms++), Is.False);
        Assert.That(stuckGate.PollReadiness(probeOverride: null, currentFrame: 203UL, onRearm: () => exhaustedRearms++), Is.False);
        Assert.That(stuckGate.PollReadiness(probeOverride: null, currentFrame: 204UL, onRearm: () => exhaustedRearms++), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(exhaustedRearms, Is.EqualTo(1));
            Assert.That(stuckGate.RearmRetryCount, Is.EqualTo(1L));
            Assert.That(stuckGate.WatchdogFallbackCount, Is.EqualTo(1L));
            Assert.That(stuckGate.WasCompletedByWatchdog, Is.True);
            Assert.That(stuckGate.HasReadyTexture, Is.True);
            Assert.That(
                () => new SubViewportBakeGate(requiredFrames: 1, stallWatchdogFrames: 2, maxStallRetries: -1),
                Throws.TypeOf<ArgumentOutOfRangeException>());
        });
    }

    /// <summary>验证严格画布通知模式（多画布与单画布）在重武装后不会因画布计数被清零而永久卡死。</summary>
    [Test]
    public void SubViewportBakeGate_StrictCanvasNotificationWithRetries_Should_CompleteWithoutDeadlock()
    {
        var serverMode = RenderingServer.ViewportUpdateMode.Once;
        var rearmCount = 0;
        var multiGate = new SubViewportBakeGate(
            requiredFrames: 1,
            stallWatchdogFrames: 2,
            maxStallRetries: 2,
            isHeadless: false,
            updateModeProbe: () => serverMode);

        var serial = multiGate.BeginBake(expectedCanvasDraws: 2);
        Assert.That(multiGate.NotifyCanvasDrawn(currentFrame: 50UL), Is.False);
        Assert.That(multiGate.NotifyCanvasDrawn(currentFrame: 50UL), Is.True);
        Assert.That(multiGate.PollReadiness(probeOverride: null, currentFrame: 51UL, onRearm: () => rearmCount++), Is.False);
        Assert.That(multiGate.PollReadiness(probeOverride: null, currentFrame: 52UL, onRearm: () => rearmCount++), Is.False);

        // 重武装后不重新触发 NotifyCanvasDrawn，下一帧 GPU 变为 Disabled 即可完成就绪。
        serverMode = RenderingServer.ViewportUpdateMode.Disabled;
        var completedMulti = multiGate.PollReadiness(probeOverride: null, currentFrame: 53UL, onRearm: () => rearmCount++);

        // 严格单画布通知在永久卡死时也应正常走完重武装并触发看门狗兜底而非死锁。
        var strictSingleRearms = 0;
        var strictSingleGate = new SubViewportBakeGate(
            requiredFrames: 1,
            stallWatchdogFrames: 2,
            maxStallRetries: 1,
            isHeadless: false,
            updateModeProbe: static () => RenderingServer.ViewportUpdateMode.Once);
        _ = strictSingleGate.BeginBake(expectedCanvasDraws: 1, requireCanvasNotification: true);
        Assert.That(strictSingleGate.NotifyCanvasDrawn(currentFrame: 70UL), Is.True);
        Assert.That(strictSingleGate.PollReadiness(probeOverride: null, currentFrame: 71UL, onRearm: () => strictSingleRearms++), Is.False);
        Assert.That(strictSingleGate.PollReadiness(probeOverride: null, currentFrame: 72UL, onRearm: () => strictSingleRearms++), Is.False);
        Assert.That(strictSingleGate.PollReadiness(probeOverride: null, currentFrame: 73UL, onRearm: () => strictSingleRearms++), Is.False);
        var fallbackSingle = strictSingleGate.PollReadiness(probeOverride: null, currentFrame: 74UL, onRearm: () => strictSingleRearms++);

        Assert.Multiple(() =>
        {
            Assert.That(rearmCount, Is.EqualTo(1));
            Assert.That(completedMulti, Is.True);
            Assert.That(multiGate.CompletedCanvasDraws, Is.EqualTo(2));
            Assert.That(multiGate.ReadySerial, Is.EqualTo(serial));
            Assert.That(multiGate.WasCompletedByWatchdog, Is.False);

            Assert.That(strictSingleRearms, Is.EqualTo(1));
            Assert.That(fallbackSingle, Is.True);
            Assert.That(strictSingleGate.CompletedCanvasDraws, Is.EqualTo(1));
            Assert.That(strictSingleGate.WasCompletedByWatchdog, Is.True);
            Assert.That(strictSingleGate.HasReadyTexture, Is.True);
        });
    }

    /// <summary>验证 <see cref="ThrottledSubViewportController.ResolveTargetUpdateMode" /> 仅在非渲染帧保留未消费的 <c>Once</c>，其余连续模式一律切回 <c>Disabled</c>。</summary>
    [Test]
    public void ThrottledSubViewportController_ResolveTargetUpdateMode_Should_ProtectUnconsumedOnceRender()
    {
        Assert.Multiple(() =>
        {
            Assert.That(
                ThrottledSubViewportController.ResolveTargetUpdateMode(
                    shouldRender: true,
                    RenderingServer.ViewportUpdateMode.Disabled),
                Is.EqualTo(SubViewport.UpdateMode.Once));
            Assert.That(
                ThrottledSubViewportController.ResolveTargetUpdateMode(
                    shouldRender: true,
                    RenderingServer.ViewportUpdateMode.Once),
                Is.EqualTo(SubViewport.UpdateMode.Once));
            Assert.That(
                ThrottledSubViewportController.ResolveTargetUpdateMode(
                    shouldRender: false,
                    RenderingServer.ViewportUpdateMode.Disabled),
                Is.EqualTo(SubViewport.UpdateMode.Disabled));
            Assert.That(
                ThrottledSubViewportController.ResolveTargetUpdateMode(
                    shouldRender: false,
                    RenderingServer.ViewportUpdateMode.Once),
                Is.Null);
            Assert.That(
                ThrottledSubViewportController.ResolveTargetUpdateMode(
                    shouldRender: false,
                    RenderingServer.ViewportUpdateMode.Always),
                Is.EqualTo(SubViewport.UpdateMode.Disabled));
            Assert.That(
                ThrottledSubViewportController.ResolveTargetUpdateMode(
                    shouldRender: false,
                    RenderingServer.ViewportUpdateMode.WhenVisible),
                Is.EqualTo(SubViewport.UpdateMode.Disabled));
            Assert.That(
                ThrottledSubViewportController.ResolveTargetUpdateMode(
                    shouldRender: false,
                    RenderingServer.ViewportUpdateMode.WhenParentVisible),
                Is.EqualTo(SubViewport.UpdateMode.Disabled));
        });
    }

    private static SubViewportBakeGate.DrawScope EnterRequiredDraw(SubViewportBakeGate gate)
    {
        Assert.That(gate.TryBeginDraw(out var scope), Is.True);
        return scope;
    }
}
