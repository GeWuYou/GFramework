// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Audio;
using GFramework.Godot.Camera;
using GFramework.Godot.Rendering;
using Godot;

namespace GFramework.Godot.Tests.Rendering;

/// <summary>
///     验证 Wave 2C 新增的纯托管音频总线效果插值、播放遥测、声道组范围查询、
///     子视口烘焙门控/节流控制器、MSAA 安全探针与光标锚点缩放数学契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotRenderingAndAudioExtensionsTests
{
    /// <summary>验证音频总线低通滤波状态机的闷音平滑过渡与开放态自动旁路判定。</summary>
    [Test]
    public void AudioBusEffectState_Should_SmoothCutoffAndBypassWhenOpen()
    {
        var state = new AudioBusEffectState(openCutoffHz: 20500f, muffledCutoffHz: 1000f, smoothingRate: 10f);
        Assert.That(state.ShouldEnableEffect, Is.False);

        state.SetMuffled(muffled: true);
        Assert.That(state.Update(0.1f), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(state.CurrentCutoffHz, Is.LessThan(15000f).And.GreaterThan(1000f));
            Assert.That(state.ShouldEnableEffect, Is.True);
        });

        state.SetMuffled(muffled: false);
        state.SnapToTarget();
        Assert.Multiple(() =>
        {
            Assert.That(state.CurrentCutoffHz, Is.EqualTo(20500f));
            Assert.That(state.ShouldEnableEffect, Is.False);
        });
    }

    /// <summary>验证音频播放遥测计数器准确统计准入/拒绝、按组分布与并发声道峰值，并校验声道组槽位范围查询。</summary>
    [Test]
    public void AudioTelemetryAndVoicePoolGroupRange_Should_TrackMetricsAccurately()
    {
        var telemetry = new AudioPlaybackTelemetry();
        telemetry.RecordAdmitted(AudioVoiceGroups.Combat, activeVoices: 3);
        telemetry.RecordAdmitted(AudioVoiceGroups.Combat, activeVoices: 5);
        telemetry.RecordAdmitted(AudioVoiceGroups.Interface, activeVoices: 2);
        telemetry.RecordRejected();

        var snap = telemetry.CaptureSnapshot();
        var pool = new AudioVoicePool(
            [
                new AudioVoiceGroupConfig(AudioVoiceGroups.Combat, 6, "SFX"),
                new AudioVoiceGroupConfig(AudioVoiceGroups.Interface, 2, "UI"),
            ],
            static () => 0UL,
            static _ => false);

        var hasUi = pool.TryGetGroupChannelRange(AudioVoiceGroups.Interface, out var start, out var count);
        Assert.Multiple(() =>
        {
            Assert.That(snap.TotalAdmitted, Is.EqualTo(3));
            Assert.That(snap.TotalRejected, Is.EqualTo(1));
            Assert.That(snap.PeakConcurrentVoices, Is.EqualTo(5));
            Assert.That(snap.AdmittedByGroup[AudioVoiceGroups.Combat], Is.EqualTo(2));
            Assert.That(snap.AdmittedByGroup[AudioVoiceGroups.Interface], Is.EqualTo(1));
            Assert.That(hasUi, Is.True);
            Assert.That(start, Is.EqualTo(6));
            Assert.That(count, Is.EqualTo(2));
        });
    }

    /// <summary>验证子视口烘焙门控、节流刷新控制器与 MSAA 兼容性安全回退逻辑。</summary>
    [Test]
    public void SubViewportControllersAndMsaaProbe_Should_FollowDeterministicPolicies()
    {
        var gate = new SubViewportBakeGate(requiredFrames: 2);
        gate.RequestBake();
        Assert.Multiple(() =>
        {
            Assert.That(gate.ShouldRenderThisFrame, Is.True);
            Assert.That(gate.OnFrameRendered(), Is.False);
            Assert.That(gate.IsReady, Is.False);
            Assert.That(gate.OnFrameRendered(), Is.True);
            Assert.That(gate.IsReady, Is.True);
            Assert.That(gate.ShouldRenderThisFrame, Is.False);
        });

        var throttled = new ThrottledSubViewportController(targetFps: 10.0);
        Assert.Multiple(() =>
        {
            Assert.That(throttled.Step(0.016), Is.True);
            Assert.That(throttled.Step(0.05), Is.False);
            Assert.That(throttled.Step(0.06), Is.True);
        });

        throttled.IsPaused = true;
        throttled.MarkDirty();
        Assert.That(throttled.Step(1.0), Is.False);
        throttled.IsPaused = false;
        Assert.That(throttled.Step(0.001), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(GodotMsaaProbe.ResolveSafeMsaa(Viewport.Msaa.Msaa8X, "gl_compatibility"), Is.EqualTo(Viewport.Msaa.Msaa4X));
            Assert.That(GodotMsaaProbe.ResolveSafeMsaa(Viewport.Msaa.Msaa8X, "forward_plus"), Is.EqualTo(Viewport.Msaa.Msaa8X));
            Assert.That(GodotMsaaProbe.ResolveSafeMsaa(Viewport.Msaa.Msaa4X, "forward_plus", isHeadless: true), Is.EqualTo(Viewport.Msaa.Disabled));
        });
    }

    /// <summary>验证光标锚点缩放前后光标下的世界坐标保持精确不变。</summary>
    [Test]
    public void GodotTopDownCamera2D_CursorAnchoredZoom_Should_PreserveWorldPointUnderCursor()
    {
        var camPos = new Vector2(400f, 300f);
        var viewport = new Vector2(1280f, 720f);
        var cursor = new Vector2(960f, 180f);
        const float oldZoom = 1.0f;
        const float newZoom = 2.0f;

        var worldBefore = camPos + ((cursor - (viewport * 0.5f)) / oldZoom);
        var nextCamPos = GodotTopDownCamera2D.ComputeCursorAnchoredZoomPosition(camPos, viewport, cursor, oldZoom, newZoom);
        var worldAfter = nextCamPos + ((cursor - (viewport * 0.5f)) / newZoom);

        Assert.Multiple(() =>
        {
            Assert.That(worldAfter.X, Is.EqualTo(worldBefore.X).Within(0.001f));
            Assert.That(worldAfter.Y, Is.EqualTo(worldBefore.Y).Within(0.001f));
        });
    }
}
