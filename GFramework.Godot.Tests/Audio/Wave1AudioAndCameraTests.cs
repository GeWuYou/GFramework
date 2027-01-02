// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using GFramework.Godot.Audio;
using GFramework.Godot.Camera;
using Godot;

namespace GFramework.Godot.Tests.Audio;

/// <summary>
///     验证 Wave 1 音频与 2D 相机升级项：BGM 中点切入/相位对齐交叉淡入淡出、缩放感知空间衰减零分配重载、
///     Dummy 音频驱动探测与限流试听闸门、播放历史总线/优先级/标签元数据，以及相机显式取消拖拽、目标跟随、HUD 边距补偿与无头坐标注入。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class Wave1AudioAndCameraTests
{
    /// <summary>验证 <see cref="AudioDualVoiceCrossfader" /> 的相位对齐与中点切入定位以及显式秒数取模。</summary>
    [Test]
    public void AudioDualVoiceCrossfader_SeekModes_Should_AlignPhaseMidpointAndExplicitSeek()
    {
        var sink = new SeekAwareMusicSink();
        sink.TrackLengths["explore"] = 60f;
        sink.TrackLengths["combat"] = 30f;
        sink.TrackLengths["boss"] = 48f;

        var fader = new AudioDualVoiceCrossfader(sink, defaultCrossfadeSeconds: 0.5f);
        fader.RequestTrack("explore", targetGainDb: 0f, fadeSeconds: 0f);
        sink.SlotPositions[0] = 42.5f;

        // 相位对齐：42.5s % 30s = 12.5s。
        fader.RequestTrack("combat", BgmSeekMode.MatchActivePhase, targetGainDb: -2f, fadeSeconds: 0.5f);
        var (_, combatTrackId, combatSeekSeconds) = sink.Starts[^1];

        // 完成过渡后切换到 boss 并使用中点切入（48 * 0.5 = 24s）。
        fader.Update(0.5f);
        fader.RequestTrack("boss", BgmSeekMode.TrackMidpoint, targetGainDb: 0f, fadeSeconds: 0.5f);
        var (_, bossTrackId, bossSeekSeconds) = sink.Starts[^1];

        // 显式 seekSeconds 覆盖 seekMode 并按目标音轨长度取模（65 % 60 = 5s）。
        fader.Update(0.5f);
        fader.RequestTrack("explore", BgmSeekMode.TrackMidpoint, targetGainDb: 0f, fadeSeconds: 0.5f, seekSeconds: 65f);
        var (_, explicitTrackId, explicitSeekSeconds) = sink.Starts[^1];

        Assert.Multiple(() =>
        {
            Assert.That(combatTrackId, Is.EqualTo("combat"));
            Assert.That(combatSeekSeconds, Is.EqualTo(12.5f).Within(1e-4f));
            Assert.That(bossTrackId, Is.EqualTo("boss"));
            Assert.That(bossSeekSeconds, Is.EqualTo(24f).Within(1e-4f));
            Assert.That(explicitTrackId, Is.EqualTo("explore"));
            Assert.That(explicitSeekSeconds, Is.EqualTo(5f).Within(1e-4f));
            Assert.That(AudioDualVoiceCrossfader.ComputePhaseAlignedSeekSeconds(10f, 30f, 2f, offsetByHalfCrossfade: true), Is.EqualTo(11f).Within(1e-4f));
            Assert.That(AudioDualVoiceCrossfader.NormalizeSeekSeconds(-3f, 30f), Is.Zero);
            Assert.That(AudioDualVoiceCrossfader.ComputeMidpointSeekSeconds(0f), Is.Zero);
        });
    }

    /// <summary>验证三拍式 <see cref="BgmTransitionMode.FadeOutGapFadeIn" /> 与旧版三参数 <see cref="IAudioMusicVoiceSink" /> 默认接口方法兼容。</summary>
    [Test]
    public void AudioDualVoiceCrossfader_GapTransitionAndLegacySink_Should_PreserveSeekAndCompatibility()
    {
        var seekSink = new SeekAwareMusicSink();
        seekSink.TrackLengths["intro"] = 40f;
        seekSink.TrackLengths["calm"] = 80f;
        var fader = new AudioDualVoiceCrossfader(seekSink, defaultStopFadeSeconds: 0.2f);

        fader.RequestTrack("intro", targetGainDb: 0f, fadeSeconds: 0f);
        fader.RequestTrack(
            "calm",
            targetGainDb: -3f,
            fadeSeconds: 0.4f,
            BgmTransitionMode.FadeOutGapFadeIn,
            gapSeconds: 0.1f,
            fadeOutSeconds: 0.2f,
            seekSeconds: null,
            BgmSeekMode.TrackMidpoint);
        fader.Update(0.2f);
        fader.Update(0.15f);

        var legacySink = new LegacyThreeArgMusicSink();
        var legacyFader = new AudioDualVoiceCrossfader(legacySink);
        legacyFader.RequestTrack("theme", BgmSeekMode.FromStart, targetGainDb: 0f, fadeSeconds: 0f, seekSeconds: 10f);

        Assert.Multiple(() =>
        {
            Assert.That(seekSink.Starts[^1].TrackId, Is.EqualTo("calm"));
            Assert.That(seekSink.Starts[^1].SeekSeconds, Is.EqualTo(40f).Within(1e-4f));
            Assert.That(legacySink.StartedTracks, Has.Count.EqualTo(1));
            Assert.That(legacySink.StartedTracks[0], Is.EqualTo("theme"));
        });
    }

    /// <summary>验证 <see cref="AudioSpatialCalculator" /> 缩放感知重载按 <c>1 / zoom</c> 缩放听距与声像半宽并处理非法缩放值。</summary>
    [Test]
    public void AudioSpatialCalculator_ZoomOverload_Should_ScaleDistancesAndPanHalfWidth()
    {
        var options = new AudioSpatialOptions
        {
            ReferenceDistance = 100f,
            MaxDistance = 500f,
            MaxAttenuationDb = 12f,
            PanHalfWidth = 400f,
            CullBeyondMaxDistance = true,
        };

        var baseline = AudioSpatialCalculator.Compute(600f, 0f, 0f, 0f, options);
        var atUnity = AudioSpatialCalculator.Compute(600f, 0f, 0f, 0f, cameraZoom: 1f, options);
        var zoomedOut = AudioSpatialCalculator.Compute(600f, 0f, 0f, 0f, cameraZoom: 0.5f, options);
        var zoomedIn = AudioSpatialCalculator.Compute(200f, 0f, 0f, 0f, cameraZoom: 2f, options);
        var invalidZoom = AudioSpatialCalculator.Compute(300f, 0f, 0f, 0f, cameraZoom: float.NaN, options);
        var expectedFallback = AudioSpatialCalculator.Compute(300f, 0f, 0f, 0f, options);
        var scaledOptions = GodotAudioService.BuildZoomScaledSpatialOptions(options, fallbackMaxDistance: 2000f, cameraZoom: 0.5f);

        Assert.Multiple(() =>
        {
            Assert.That(atUnity, Is.EqualTo(baseline));
            Assert.That(baseline.IsCulled, Is.True);
            Assert.That(zoomedOut.IsCulled, Is.False);
            Assert.That(zoomedOut.Pan, Is.EqualTo(0.75f).Within(1e-4f));
            Assert.That(zoomedIn.IsCulled, Is.False);
            Assert.That(zoomedIn.Pan, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(invalidZoom, Is.EqualTo(expectedFallback));
            Assert.That(AudioSpatialCalculator.SanitizeCameraZoom(0.01f), Is.EqualTo(AudioSpatialCalculator.MinCameraZoom));
            Assert.That(AudioSpatialCalculator.SanitizeCameraZoom(99f), Is.EqualTo(AudioSpatialCalculator.MaxCameraZoom));
            Assert.That(scaledOptions, Is.Not.Null);
            Assert.That(scaledOptions!.MaxDistance, Is.EqualTo(1000f).Within(1e-4f));
            Assert.That(GodotAudioService.BuildZoomScaledSpatialOptions(options, 2000f, 1f), Is.SameAs(options));
        });
    }

    /// <summary>验证虚拟音频驱动名称识别与试听限流复合键构造逻辑。</summary>
    [Test]
    public void GodotAudioService_DummyDriverNameAndThrottleKey_Should_HandleCaseAndWhitespace()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotAudioService.IsDummyDriverName("Dummy"), Is.True);
            Assert.That(GodotAudioService.IsDummyDriverName("  dummy "), Is.True);
            Assert.That(GodotAudioService.IsDummyDriverName("DUMMY"), Is.True);
            Assert.That(GodotAudioService.IsDummyDriverName("PulseAudio"), Is.False);
            Assert.That(GodotAudioService.IsDummyDriverName(string.Empty), Is.False);
            Assert.That(GodotAudioService.IsDummyDriverName(null), Is.False);
            Assert.That(GodotAudioService.BuildPreviewThrottleKey("ui.click", "SFX"), Is.EqualTo("ui.click|SFX"));
            Assert.That(GodotAudioService.BuildPreviewThrottleKey("ui.click", busOverride: null), Is.EqualTo("ui.click"));
            Assert.That(GodotAudioService.BuildPreviewThrottleKey("  ", "SFX"), Is.Empty);
        });
    }

    /// <summary>验证设置试听闸门在 Dummy 驱动降级、显式放行及最小冷却间隔下的准入决策。</summary>
    [Test]
    public void GodotAudioService_EvaluatePreviewGate_Should_EnforceDummyGuardAndCooldown()
    {
        var blockedDummy = EvaluatePreview(isDummyDriver: true, allowWhenDummyDriver: false, nowMsec: 500UL, hasPreviousPlay: false, lastPlayedMsec: 0UL, out var dummyReason);
        var allowedDummy = EvaluatePreview(isDummyDriver: true, allowWhenDummyDriver: true, nowMsec: 500UL, hasPreviousPlay: false, lastPlayedMsec: 0UL, out var allowedReason);
        var throttled = EvaluatePreview(isDummyDriver: false, allowWhenDummyDriver: false, nowMsec: 580UL, hasPreviousPlay: true, lastPlayedMsec: 500UL, out var throttledReason);
        var admitted = EvaluatePreview(isDummyDriver: false, allowWhenDummyDriver: false, nowMsec: 640UL, hasPreviousPlay: true, lastPlayedMsec: 500UL, out var admittedReason);

        Assert.Multiple(() =>
        {
            Assert.That(blockedDummy, Is.False);
            Assert.That(dummyReason, Is.EqualTo("dummy_driver"));
            Assert.That(allowedDummy, Is.True);
            Assert.That(allowedReason, Is.Empty);
            Assert.That(throttled, Is.False);
            Assert.That(throttledReason, Is.EqualTo("preview_throttled"));
            Assert.That(admitted, Is.True);
            Assert.That(admittedReason, Is.Empty);
        });
    }

    /// <summary>验证试听请求将 <c>"preview"</c> 标签随请求保留至帧批派发，且不把按总线隔离的试听间隔透传进通用声道池。</summary>
    [Test]
    public void GodotAudioService_BuildPreviewPlayRequest_Should_PreserveTagInFrameBatchAndCatalogCooldown()
    {
        var catalog = new AudioCueCatalog();
        catalog.Register(new AudioCueDefinition
        {
            CueId = "ui.slider",
            VoiceGroup = AudioVoiceGroups.Interface,
            MinIntervalMsec = 0UL,
            GainDb = -3f,
        });

        var sfxPreview = GodotAudioService.BuildPreviewPlayRequest(catalog, "ui.slider", busOverride: "SFX", gainDb: 1f, voiceGroup: null);
        var uiPreview = GodotAudioService.BuildPreviewPlayRequest(catalog, "ui.slider", busOverride: "UI", gainDb: 0f, voiceGroup: null);

        var dedup = new AudioCueFrameDeduplicator();
        dedup.BeginFrame();
        _ = dedup.EnqueueStandard(sfxPreview);
        AudioCuePlayRequest? flushed = null;
        var dispatched = dedup.EndFrame(request => flushed = request);

        Assert.Multiple(() =>
        {
            Assert.That(sfxPreview.Tag, Is.EqualTo("preview"));
            Assert.That(sfxPreview.BusOverride, Is.EqualTo("SFX"));
            Assert.That(sfxPreview.MinIntervalMsec, Is.Zero);
            Assert.That(sfxPreview.GainDb, Is.EqualTo(-2f).Within(1e-4f));
            Assert.That(uiPreview.Tag, Is.EqualTo("preview"));
            Assert.That(uiPreview.BusOverride, Is.EqualTo("UI"));
            Assert.That(uiPreview.MinIntervalMsec, Is.Zero);
            Assert.That(dispatched, Is.EqualTo(1));
            Assert.That(flushed.HasValue, Is.True);
            Assert.That(flushed!.Value.Tag, Is.EqualTo("preview"));
        });
    }

    private static bool EvaluatePreview(
        bool isDummyDriver,
        bool allowWhenDummyDriver,
        ulong nowMsec,
        bool hasPreviousPlay,
        ulong lastPlayedMsec,
        out string rejectionReason) =>
        GodotAudioService.EvaluatePreviewGate(
            "ui.click",
            isInitialized: true,
            isDummyDriver,
            allowWhenDummyDriver,
            isRegistered: true,
            nowMsec,
            minIntervalMsec: 120UL,
            hasPreviousPlay,
            lastPlayedMsec,
            out rejectionReason);

    /// <summary>验证 <see cref="AudioPlaybackRecord" /> 与 <see cref="AudioPlaybackHistoryBuffer" /> 可选总线/优先级/标签元数据向后兼容。</summary>
    [Test]
    public void AudioPlaybackHistoryBuffer_OptionalMetadata_Should_RecordBusPriorityAndTagWithoutBreakingLegacyOverload()
    {
        var buffer = new AudioPlaybackHistoryBuffer(capacity: 8);
        var seq1 = buffer.Record(
            100UL,
            "legacy.cue",
            AudioVoiceGroups.Interface,
            channelIndex: 0,
            effectiveGainDb: -2f,
            pitchScale: 1f,
            pan: 0f,
            isSpatial2D: false,
            playbackSuppressed: false,
            admitted: true,
            "admitted");
        var seq2 = buffer.Record(
            150UL,
            "ui.preview",
            AudioVoiceGroups.Interface,
            channelIndex: 1,
            effectiveGainDb: -1f,
            pitchScale: 1.02f,
            pan: 0.2f,
            isSpatial2D: false,
            playbackSuppressed: true,
            admitted: true,
            "admitted",
            bus: "UI",
            priority: 4,
            tag: "preview");

        var snapshot = buffer.Snapshot();
        Assert.Multiple(() =>
        {
            Assert.That(seq1, Is.EqualTo(1L));
            Assert.That(seq2, Is.EqualTo(2L));
            Assert.That(snapshot, Has.Length.EqualTo(2));
            Assert.That(snapshot[0].Bus, Is.Null);
            Assert.That(snapshot[0].Priority, Is.Zero);
            Assert.That(snapshot[0].Tag, Is.Null);
            Assert.That(snapshot[1].Bus, Is.EqualTo("UI"));
            Assert.That(snapshot[1].Priority, Is.EqualTo(4));
            Assert.That(snapshot[1].Tag, Is.EqualTo("preview"));
        });
    }

    /// <summary>验证 <see cref="GodotTopDownCamera2D" /> 的目标跟随死区、HUD 边距补偿与边界夹取扩展。</summary>
    [Test]
    public void GodotTopDownCamera2D_FollowAndHudMargins_Should_CompensateCenterAndBounds()
    {
        var bounds = new Rect2(0f, 0f, 1600f, 1200f);
        var inDeadzone = GodotTopDownCamera2D.StepFollowPosition(new Vector2(100f, 100f), new Vector2(103f, 102f), 12f, 5f, 0.05f);
        var movedFollow = GodotTopDownCamera2D.StepFollowPosition(new Vector2(100f, 100f), new Vector2(300f, 100f), 12f, 5f, 0.05f);
        var compensated = GodotTopDownCamera2D.ComputeHudCompensatedCameraPosition(new Vector2(800f, 600f), zoom: 1f, 0f, 0f, 300f, 100f);
        var clampedWithHud = GodotTopDownCamera2D.ClampPositionWithHudMargins(new Vector2(2100f, 1600f), bounds, 100f, zoom: 1f, 0f, 0f, 300f, 100f);
        var clampedZeroHud = GodotTopDownCamera2D.ClampPositionWithHudMargins(new Vector2(2100f, 1600f), bounds, 100f, zoom: 1f, 0f, 0f, 0f, 0f);
        var legacyClamp = GodotTopDownCamera2D.ClampPosition(new Vector2(2100f, 1600f), bounds, 100f);
        var cancelDragMethod = typeof(GodotTopDownCamera2D).GetMethod(
            nameof(GodotTopDownCamera2D.CancelDrag),
            BindingFlags.Public | BindingFlags.Instance);

        Assert.Multiple(() =>
        {
            Assert.That(cancelDragMethod, Is.Not.Null);
            Assert.That(inDeadzone, Is.EqualTo(new Vector2(100f, 100f)));
            Assert.That(movedFollow.X, Is.GreaterThan(100f).And.LessThan(295f));
            Assert.That(compensated, Is.EqualTo(new Vector2(950f, 650f)));
            Assert.That(clampedWithHud, Is.EqualTo(new Vector2(2000f, 1400f)));
            Assert.That(clampedZeroHud, Is.EqualTo(legacyClamp));
        });
    }

    /// <summary>验证无头视口/鼠标坐标注入解析以及确定性单帧跟随与边缘滚动打断契约。</summary>
    [Test]
    public void GodotTopDownCamera2D_HeadlessInjectionAndDeterministicStep_Should_FollowAndCancelOnEdgePan()
    {
        var bounds = new Rect2(0f, 0f, 1600f, 1200f);
        var options = new GodotTopDownCameraOptions
        {
            BoundsPaddingPx = 100f,
            FollowSmoothSpeed = 12f,
            FollowDeadzonePx = 5f,
            CancelFollowOnManualPan = true,
            HudMarginRightPx = 300f,
            HudMarginBottomPx = 100f,
        };

        var effectiveViewport = GodotTopDownCamera2D.ResolveEffectiveViewportSize(Vector2.Zero, new Vector2(1280f, 720f));
        var hasMouse = GodotTopDownCamera2D.TryResolveEffectiveMousePosition(
            hasLiveViewport: false,
            Vector2.Zero,
            new Vector2(4f, 360f),
            out var injectedMouse);
        var (followNextPosition, _, _, followStillActive) = GodotTopDownCamera2D.StepDeterministicFrameWithFollowAndHud(
            new Vector2(500f, 500f),
            zoom: 1f,
            targetZoom: 1f,
            bounds,
            options,
            deltaSeconds: 0.05,
            followTargetWorld: new Vector2(800f, 600f));
        var (edgeNextPosition, _, _, edgeStillFollowing) = GodotTopDownCamera2D.StepDeterministicFrameWithFollowAndHud(
            new Vector2(500f, 500f),
            zoom: 1f,
            targetZoom: 1f,
            bounds,
            options,
            deltaSeconds: 0.05,
            followTargetWorld: new Vector2(800f, 600f),
            injectedViewportSize: new Vector2(1280f, 720f),
            injectedMousePosition: new Vector2(2f, 360f));

        Assert.Multiple(() =>
        {
            Assert.That(effectiveViewport, Is.EqualTo(new Vector2(1280f, 720f)));
            Assert.That(hasMouse, Is.True);
            Assert.That(injectedMouse, Is.EqualTo(new Vector2(4f, 360f)));
            Assert.That(followStillActive, Is.True);
            Assert.That(followNextPosition.X, Is.GreaterThan(500f));
            Assert.That(edgeStillFollowing, Is.False);
            Assert.That(edgeNextPosition.X, Is.LessThan(500f));
        });
    }

    /// <summary>验证确定性推进探针在 <c>isInputBlocked</c> 或外部 <c>PanSuppressPredicate</c> 激活时同样冻结目标跟随，与 <c>_Process</c> 对齐。</summary>
    [Test]
    public void GodotTopDownCamera2D_DeterministicStep_Should_FreezeFollowWhenInputOrPredicateBlocked()
    {
        var bounds = new Rect2(0f, 0f, 1600f, 1200f);
        var startPos = new Vector2(500f, 500f);
        var followTarget = new Vector2(900f, 700f);

        var (blockedPos, _, _, blockedStillFollowing) = GodotTopDownCamera2D.StepDeterministicFrameWithFollowAndHud(
            startPos,
            zoom: 1f,
            targetZoom: 1f,
            bounds,
            new GodotTopDownCameraOptions
            {
                FollowSmoothSpeed = 12f,
                FollowDeadzonePx = 0f,
            },
            deltaSeconds: 0.05,
            followTargetWorld: followTarget,
            isInputBlocked: true);
        var (suppressedPos, _, _, suppressedStillFollowing) = GodotTopDownCamera2D.StepDeterministicFrameWithFollowAndHud(
            startPos,
            zoom: 1f,
            targetZoom: 1f,
            bounds,
            new GodotTopDownCameraOptions
            {
                FollowSmoothSpeed = 12f,
                FollowDeadzonePx = 0f,
                PanSuppressPredicate = static () => true,
            },
            deltaSeconds: 0.05,
            followTargetWorld: followTarget,
            isInputBlocked: false);

        Assert.Multiple(() =>
        {
            Assert.That(blockedPos, Is.EqualTo(startPos));
            Assert.That(blockedStillFollowing, Is.True);
            Assert.That(suppressedPos, Is.EqualTo(startPos));
            Assert.That(suppressedStillFollowing, Is.True);
        });
    }

    private sealed class SeekAwareMusicSink : IAudioMusicVoiceSink
    {
        public Dictionary<string, float> TrackLengths { get; } = new(StringComparer.Ordinal);

        public float[] SlotPositions { get; } = new float[2];

        public List<(int Slot, string TrackId, float SeekSeconds)> Starts { get; } = [];

        public void StartVoice(int slot, string trackId, float initialVolumeDb) =>
            Starts.Add((slot, trackId, 0f));

        public void StartVoice(int slot, string trackId, float initialVolumeDb, float seekSeconds) =>
            Starts.Add((slot, trackId, seekSeconds));

        public float GetVoicePlaybackPosition(int slot) =>
            slot >= 0 && slot < SlotPositions.Length ? SlotPositions[slot] : 0f;

        public float GetTrackLengthSeconds(string trackId) =>
            TrackLengths.TryGetValue(trackId, out var length) ? length : 0f;

        public void SetVoiceVolumeDb(int slot, float volumeDb)
        {
        }

        public void StopVoice(int slot)
        {
        }
    }

    private sealed class LegacyThreeArgMusicSink : IAudioMusicVoiceSink
    {
        public List<string> StartedTracks { get; } = [];

        public void StartVoice(int slot, string trackId, float initialVolumeDb) =>
            StartedTracks.Add(trackId);

        public void SetVoiceVolumeDb(int slot, float volumeDb)
        {
        }

        public void StopVoice(int slot)
        {
        }
    }

    /// <summary>
    ///     验证 <see cref="AudioSpatialCalculator.Compute(float, float, float, float, float, AudioSpatialOptions?)" /> 稳态零托管堆分配契约。
    /// </summary>
    [TestFixture]
    [Category("PerformanceContract")]
    [NonParallelizable]
    public sealed class SpatialZoomAllocationContractTests
    {
        /// <summary>验证显式配置与 <see langword="null" /> 默认配置下的缩放感知空间计算均严格分配 0 字节。</summary>
        [Test]
        public void AudioSpatialCalculator_ZoomOverload_Should_AllocateZeroBytesInSteadyState()
        {
            var options = new AudioSpatialOptions
            {
                ReferenceDistance = 120f,
                MaxDistance = 900f,
                MaxAttenuationDb = 18f,
                PanHalfWidth = 640f,
                CullBeyondMaxDistance = true,
            };

            var accumulator = 0f;
            for (var i = 0; i < 64; i++)
            {
                var r1 = AudioSpatialCalculator.Compute(320f, 140f, 0f, 0f, cameraZoom: 0.75f, options);
                var r2 = AudioSpatialCalculator.Compute(320f, 140f, 0f, 0f, cameraZoom: 1.5f, options: null);
                accumulator += r1.GainDbOffset + r2.Pan;
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 5_000; i++)
            {
                var r1 = AudioSpatialCalculator.Compute(100f + (i & 255), 80f, 0f, 0f, cameraZoom: 0.65f, options);
                var r2 = AudioSpatialCalculator.Compute(100f + (i & 255), 80f, 0f, 0f, cameraZoom: 1.25f, options: null);
                accumulator += r1.GainDbOffset + r1.Pan + r2.GainDbOffset + r2.Pan;
            }

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Multiple(() =>
            {
                Assert.That(allocated, Is.Zero, "AudioSpatialCalculator.Compute zoom overload must allocate 0 bytes.");
                Assert.That(float.IsFinite(accumulator), Is.True);
            });
        }
    }
}
