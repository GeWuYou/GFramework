// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Audio;
using GFramework.Godot.Audio;
using Godot;

namespace GFramework.Godot.Tests.Audio;

/// <summary>
///     验证 Wave 2C 音频引擎升级项：<see cref="Spatial2DPoolMode" /> 双向兼容与懒加载判定、统一声道派发事件参数、
///     <see cref="AudioTrackGainMode" /> 增益合成模式、总线效果控制器自动清理注册表、多通道命名环境音编排、
///     单帧最大优先级音效去重器、有界 <see cref="AudioPlaybackRecord" /> 历史缓冲以及清单前缀声道组路由规则。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class AudioWave2CExtensionsTests
{
    /// <summary>验证 <see cref="Spatial2DPoolMode" /> 与 <see cref="GodotAudioServiceOptions.EnableSpatial2DPool" /> 的双向兼容及懒加载/急加载判定。</summary>
    [Test]
    public void Spatial2DPoolMode_Should_InteropWithEnableFlagAndControlLazyAllocation()
    {
        var options = new GodotAudioServiceOptions();
        Assert.Multiple(() =>
        {
            Assert.That(options.Spatial2DPoolMode, Is.EqualTo(Spatial2DPoolMode.Disabled));
            Assert.That(options.EnableSpatial2DPool, Is.False);
            Assert.That(options.PlaybackHistoryCapacity, Is.Zero);
            Assert.That(options.PerFrameCueDedupWindowMsec, Is.Zero);
        });

        // 旧布尔开关设为 true 时默认映射至 Eager。
        options.EnableSpatial2DPool = true;
        Assert.That(options.Spatial2DPoolMode, Is.EqualTo(Spatial2DPoolMode.Eager));

        // 设为 LazyOnDemand 后，再次赋 EnableSpatial2DPool = true 保持 LazyOnDemand。
        options.Spatial2DPoolMode = Spatial2DPoolMode.LazyOnDemand;
        Assert.That(options.EnableSpatial2DPool, Is.True);
        options.EnableSpatial2DPool = true;
        Assert.That(options.Spatial2DPoolMode, Is.EqualTo(Spatial2DPoolMode.LazyOnDemand));

        // 设为 false 立即切回 Disabled。
        options.EnableSpatial2DPool = false;
        Assert.That(options.Spatial2DPoolMode, Is.EqualTo(Spatial2DPoolMode.Disabled));

        var warned = false;
        Assert.Multiple(() =>
        {
            Assert.That(GodotAudioService.ShouldAllocateSpatial2DEagerly(Spatial2DPoolMode.Disabled), Is.False);
            Assert.That(GodotAudioService.ShouldAllocateSpatial2DEagerly(Spatial2DPoolMode.LazyOnDemand), Is.False);
            Assert.That(GodotAudioService.ShouldAllocateSpatial2DEagerly(Spatial2DPoolMode.Eager), Is.True);

            Assert.That(GodotAudioService.ShouldLazyCreateSpatial2DPlayer(Spatial2DPoolMode.Disabled, hasExistingValidPlayer: false), Is.False);
            Assert.That(GodotAudioService.ShouldLazyCreateSpatial2DPlayer(Spatial2DPoolMode.LazyOnDemand, hasExistingValidPlayer: false), Is.True);
            Assert.That(GodotAudioService.ShouldLazyCreateSpatial2DPlayer(Spatial2DPoolMode.LazyOnDemand, hasExistingValidPlayer: true), Is.False);

            Assert.That(GodotAudioService.ShouldUseSpatialPanning(-0.4f, Spatial2DPoolMode.LazyOnDemand), Is.True);
            Assert.That(GodotAudioService.ShouldUseSpatialPanning(0f, Spatial2DPoolMode.LazyOnDemand), Is.False);
            Assert.That(GodotAudioService.ShouldWarnDisabledSpatialPan(-0.4f, Spatial2DPoolMode.LazyOnDemand, ref warned), Is.False);
            Assert.That(GodotAudioService.ShouldWarnDisabledSpatialPan(-0.4f, Spatial2DPoolMode.Disabled, ref warned), Is.True);
        });

        options.Spatial2DPoolMode = Spatial2DPoolMode.LazyOnDemand;
        options.PlaybackHistoryCapacity = 32;
        options.PerFrameCueDedupWindowMsec = 16UL;
        options.Reset();
        Assert.Multiple(() =>
        {
            Assert.That(options.Spatial2DPoolMode, Is.EqualTo(Spatial2DPoolMode.Disabled));
            Assert.That(options.EnableSpatial2DPool, Is.False);
            Assert.That(options.PlaybackHistoryCapacity, Is.Zero);
            Assert.That(options.PerFrameCueDedupWindowMsec, Is.Zero);
        });
    }

    /// <summary>验证统一声道派发事件参数同时表达标准声道与 2D 空间声道载荷。</summary>
    [Test]
    public void AudioVoiceDispatchedEventArgs_Should_CaptureStandardAndSpatialPayloads()
    {
        var req = new AudioCuePlayRequest("impact.heavy", AudioVoiceGroups.Combat, Priority: 3, GainDb: -2f)
        {
            Pan = 0.65f,
        };
        var standardArgs = new AudioVoiceDispatchedEventArgs(
            req,
            channelIndex: 1,
            isSpatial2D: false,
            resolvedBusName: "SFX",
            effectiveGainDb: -2f,
            pitchScale: 1.05f);
        var spatialArgs = new AudioVoiceDispatchedEventArgs(
            req,
            channelIndex: 2,
            isSpatial2D: true,
            resolvedBusName: "SFX",
            effectiveGainDb: -5f,
            pitchScale: 0.98f,
            worldPosition: new Vector2(320f, 180f));

        Assert.Multiple(() =>
        {
            Assert.That(standardArgs.IsSpatial2D, Is.False);
            Assert.That(standardArgs.WorldPosition, Is.Null);
            Assert.That(standardArgs.ChannelIndex, Is.EqualTo(1));
            Assert.That(standardArgs.ResolvedBusName, Is.EqualTo("SFX"));

            Assert.That(spatialArgs.IsSpatial2D, Is.True);
            Assert.That(spatialArgs.WorldPosition, Is.EqualTo(new Vector2(320f, 180f)));
            Assert.That(spatialArgs.EffectiveGainDb, Is.EqualTo(-5f));
            Assert.That(spatialArgs.Request.Pan, Is.EqualTo(0.65f));
        });
    }

    /// <summary>验证 <see cref="AudioTrackGainMode" /> 默认相对清单定义叠加，且绝对覆盖模式忽略清单基准增益。</summary>
    [Test]
    public void ResolveEffectiveTrackGainDb_Should_SupportRelativeDefaultAndAbsoluteOverride()
    {
        var def = new AudioTrackDefinition
        {
            TrackId = "theme",
            Paths = ["res://audio/theme.ogg"],
            GainDb = -6.0f,
        };

        var defaultGain = GodotAudioService.ResolveEffectiveTrackGainDb(-2.5f, def);
        var relativeGain = GodotAudioService.ResolveEffectiveTrackGainDb(-2.5f, def, AudioTrackGainMode.RelativeToDefinition);
        var overrideGain = GodotAudioService.ResolveEffectiveTrackGainDb(-2.5f, def, AudioTrackGainMode.AbsoluteOverride);
        var nanOverride = GodotAudioService.ResolveEffectiveTrackGainDb(float.NaN, def, AudioTrackGainMode.AbsoluteOverride);

        Assert.Multiple(() =>
        {
            Assert.That(defaultGain, Is.EqualTo(-8.5f).Within(1e-4f));
            Assert.That(relativeGain, Is.EqualTo(-8.5f).Within(1e-4f));
            Assert.That(overrideGain, Is.EqualTo(-2.5f).Within(1e-4f));
            Assert.That(nanOverride, Is.Zero);
        });
    }

    /// <summary>验证总线效果控制器生命周期注册表自动去重、支持注销并在统一关闭时安全释放所有控制器。</summary>
    [Test]
    public void AudioBusEffectsLifecycleRegistry_Should_DeduplicateAndDisposeAllControllers()
    {
        var registry = new AudioBusEffectsLifecycleRegistry();
        using var musicCtrl = new GodotAudioBusEffectsController("Music");
        using var sfxCtrl = new GodotAudioBusEffectsController("SFX");
        musicCtrl.SetDuckSource("dialog", -9f);
        sfxCtrl.SetMuffled(muffled: true);

        Assert.Multiple(() =>
        {
            Assert.That(registry.Register(musicCtrl), Is.True);
            Assert.That(registry.Register(musicCtrl), Is.False);
            Assert.That(registry.Register(sfxCtrl), Is.True);
            Assert.That(registry.Count, Is.EqualTo(2));
            Assert.That(registry.Unregister(sfxCtrl), Is.True);
            Assert.That(registry.Unregister(sfxCtrl), Is.False);
            Assert.That(registry.Count, Is.EqualTo(1));
        });

        var disposedCount = registry.DisposeAll();
        Assert.Multiple(() =>
        {
            Assert.That(disposedCount, Is.EqualTo(1));
            Assert.That(registry.Count, Is.Zero);
            Assert.That(musicCtrl.IsDisposed, Is.True);
            Assert.That(musicCtrl.DuckingState.ActiveDuckSourceCount, Is.Zero);
            Assert.That(sfxCtrl.IsDisposed, Is.False);
        });
    }

    /// <summary>验证多通道命名环境音编排器支持多个独立通用通道并行淡入淡出、单独停播与全局复位。</summary>
    [Test]
    public void AudioAmbientChannelManager_Should_DriveIndependentNamedChannels()
    {
        var sinks = new Dictionary<string, FakeAmbientSink>(StringComparer.Ordinal);
        var manager = new AudioAmbientChannelManager(
            name =>
            {
                var sink = new FakeAmbientSink();
                sinks[name] = sink;
                return sink;
            },
            silentDb: -72f,
            fadeOutRate: 5f,
            fadeInRate: 5f);

        manager.SetChannelTrack("weather", "rain_loop", targetGainDb: -4f);
        manager.SetChannelTrack("interior", "hearth_loop", targetGainDb: -8f);
        // 首帧启动音轨，次帧平滑淡入至目标分贝增益。
        manager.Update(0.1f);
        manager.Update(0.5f);

        Assert.Multiple(() =>
        {
            Assert.That(manager.ChannelCount, Is.EqualTo(2));
            Assert.That(manager.GetRequestedTrack("weather"), Is.EqualTo("rain_loop"));
            Assert.That(manager.GetRequestedTrack("interior"), Is.EqualTo("hearth_loop"));
            Assert.That(sinks["weather"].ActiveTrack, Is.EqualTo("rain_loop"));
            Assert.That(sinks["interior"].ActiveTrack, Is.EqualTo("hearth_loop"));
            Assert.That(sinks["weather"].LastVolumeDb, Is.EqualTo(-4f).Within(0.05f));
            Assert.That(sinks["interior"].LastVolumeDb, Is.EqualTo(-8f).Within(0.05f));
        });

        // 单独停止 weather 通道，不影响 interior 通道持续播放。
        Assert.That(manager.StopChannel("weather", immediate: true), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(manager.GetRequestedTrack("weather"), Is.Null);
            Assert.That(sinks["weather"].ActiveTrack, Is.Null);
            Assert.That(sinks["interior"].ActiveTrack, Is.EqualTo("hearth_loop"));
        });

        manager.StopAll(immediate: true);
        Assert.That(sinks["interior"].ActiveTrack, Is.Null);
    }

    /// <summary>验证单帧最大优先级音效去重器的显式帧批折叠排序语义与毫秒滑动窗口拦截逻辑。</summary>
    [Test]
    public void AudioCueFrameDeduplicator_Should_KeepHighestPriorityPerCueAndSupportWindowMode()
    {
        var dedup = new AudioCueFrameDeduplicator();
        dedup.BeginFrame();
        dedup.BeginFrame();

        Assert.Multiple(() =>
        {
            Assert.That(dedup.EnqueueStandard(new AudioCuePlayRequest("hit", AudioVoiceGroups.Combat, Priority: 1, GainDb: -4f)), Is.True);
            Assert.That(dedup.EnqueueStandard(new AudioCuePlayRequest("hit", AudioVoiceGroups.Combat, Priority: 1, GainDb: -6f)), Is.False);
            Assert.That(dedup.EnqueueStandard(new AudioCuePlayRequest("hit", AudioVoiceGroups.Combat, Priority: 5, GainDb: -3f)), Is.True);
            Assert.That(dedup.EnqueueStandard(new AudioCuePlayRequest("ui.click", AudioVoiceGroups.Interface, Priority: 10, GainDb: 0f)), Is.True);
            Assert.That(dedup.PendingCount, Is.EqualTo(2));
        });

        var flushed = new List<AudioCuePlayRequest>();
        // 内层 EndFrame 不冲刷，最外层才按优先级降序冲刷。
        Assert.That(dedup.EndFrame(flushed.Add), Is.Zero);
        Assert.That(flushed, Is.Empty);

        var count = dedup.EndFrame(flushed.Add);
        Assert.Multiple(() =>
        {
            Assert.That(count, Is.EqualTo(2));
            Assert.That(dedup.IsFrameActive, Is.False);
            Assert.That(dedup.DeduplicatedCount, Is.EqualTo(2));
            Assert.That(flushed[0].CueId, Is.EqualTo("ui.click"));
            Assert.That(flushed[1].CueId, Is.EqualTo("hit"));
            Assert.That(flushed[1].Priority, Is.EqualTo(5));
        });

        // 滑动时间窗模式：仅在提交准入后才记录窗口，避免分配失败阻塞同优先级重试。
        Assert.Multiple(() =>
        {
            Assert.That(dedup.CanAdmitInWindow("retry_cue", priority: 2, nowMsec: 50UL, windowMsec: 20UL), Is.True);
            // 模拟声道池拒绝（未调用 CommitWindowAdmission），窗口内同优先级重试仍须放行。
            Assert.That(dedup.CanAdmitInWindow("retry_cue", priority: 2, nowMsec: 55UL, windowMsec: 20UL), Is.True);
            dedup.CommitWindowAdmission("retry_cue", priority: 2, nowMsec: 55UL);
            Assert.That(dedup.CanAdmitInWindow("retry_cue", priority: 2, nowMsec: 60UL, windowMsec: 20UL), Is.False);
            Assert.That(dedup.CanAdmitInWindow("retry_cue", priority: 3, nowMsec: 62UL, windowMsec: 20UL), Is.True);

            Assert.That(dedup.TryAdmitInWindow("step", priority: 2, nowMsec: 100UL, windowMsec: 20UL), Is.True);
            Assert.That(dedup.TryAdmitInWindow("step", priority: 2, nowMsec: 110UL, windowMsec: 20UL), Is.False);
            Assert.That(dedup.TryAdmitInWindow("step", priority: 4, nowMsec: 115UL, windowMsec: 20UL), Is.True);
            Assert.That(dedup.TryAdmitInWindow("step", priority: 1, nowMsec: 140UL, windowMsec: 20UL), Is.True);
        });
    }

    /// <summary>验证有界 <see cref="AudioPlaybackHistoryBuffer" /> 默认禁用零开销，启用后按环形容量覆盖并支持按序列号增量查询。</summary>
    [Test]
    public void AudioPlaybackHistoryBuffer_Should_RespectCapacityWrapAndIncrementalQueries()
    {
        var disabled = new AudioPlaybackHistoryBuffer();
        Assert.Multiple(() =>
        {
            Assert.That(disabled.IsEnabled, Is.False);
            Assert.That(
                disabled.Record(
                    10UL,
                    "a",
                    AudioVoiceGroups.Interface,
                    0,
                    0f,
                    1f,
                    0f,
                    isSpatial2D: false,
                    playbackSuppressed: false,
                    admitted: true),
                Is.Zero);
            Assert.That(disabled.Snapshot(), Is.Empty);
        });

        var buffer = new AudioPlaybackHistoryBuffer(capacity: 2);
        var s1 = buffer.Record(10UL, "c1", AudioVoiceGroups.Combat, 0, -1f, 1.0f, -0.5f, isSpatial2D: true, playbackSuppressed: false, admitted: true, "admitted");
        var s2 = buffer.Record(20UL, "c2", AudioVoiceGroups.Combat, -1, 0f, 1.0f, 0f, isSpatial2D: false, playbackSuppressed: false, admitted: false, "voice_pool_rejected");
        var s3 = buffer.Record(30UL, "c3", AudioVoiceGroups.Interface, 1, 0f, 1.02f, 0f, isSpatial2D: false, playbackSuppressed: true, admitted: true, "admitted");

        var all = buffer.Snapshot();
        var delta = buffer.GetSince(sinceSequence: 2);
        Assert.Multiple(() =>
        {
            Assert.That(s1, Is.EqualTo(1));
            Assert.That(s2, Is.EqualTo(2));
            Assert.That(s3, Is.EqualTo(3));
            Assert.That(buffer.Count, Is.EqualTo(2));
            Assert.That(buffer.LatestSequence, Is.EqualTo(3));
            Assert.That(all.Select(static r => r.CueId), Is.EqualTo((string[])["c2", "c3"]));
            Assert.That(all[0].Admitted, Is.False);
            Assert.That(all[0].OutcomeReason, Is.EqualTo("voice_pool_rejected"));
            Assert.That(delta.Select(static r => r.Sequence), Is.EqualTo((long[])[3]));
        });

        buffer.Clear(resetSequence: true);
        Assert.Multiple(() =>
        {
            Assert.That(buffer.Count, Is.Zero);
            Assert.That(buffer.LatestSequence, Is.Zero);
        });
    }

    /// <summary>验证 <see cref="AudioCueCatalog" /> 前缀声道组路由规则遵循最长前缀优先并与清单解析及 2D 空间请求联动。</summary>
    [Test]
    public void AudioCueCatalog_PrefixVoiceGroupRules_Should_UseLongestPrefixAndIntegrateWithManifestAndSpatial()
    {
        var catalog = new AudioCueCatalog();
        catalog.RegisterPrefixVoiceGroupRule("ui.", AudioVoiceGroups.Interface);
        catalog.RegisterPrefixVoiceGroupRule("ui.alert.", AudioVoiceGroups.Priority);
        catalog.RegisterPrefixVoiceGroupRule("sfx.", AudioVoiceGroups.Combat);

        const string json = """
            {
              "schemaVersion": 1,
              "cues": [
                {"cueId": "ui.hover", "path": "res://hover.wav"},
                {"cueId": "ui.alert.warn", "path": "res://warn.wav"},
                {"cueId": "ui.explicit", "path": "res://exp.wav", "voiceGroup": "Priority"}
              ]
            }
            """;
        _ = catalog.MergeManifestJson(json);

        var spatialReq = GodotAudioService.BuildSpatial2DPlayRequestCore(
            catalog,
            "ui.alert.unregistered",
            new AudioSpatialResult(GainDbOffset: -1f, Pan: 0.25f, IsCulled: false),
            gainDbOffset: 0f,
            cueOptions: null,
            out var spatialGroup);

        Assert.Multiple(() =>
        {
            Assert.That(catalog.TryResolvePrefixVoiceGroup("ui.click", out var uiGroup), Is.True);
            Assert.That(uiGroup, Is.EqualTo(AudioVoiceGroups.Interface));
            Assert.That(catalog.TryResolvePrefixVoiceGroup("ui.alert.critical", out var alertGroup), Is.True);
            Assert.That(alertGroup, Is.EqualTo(AudioVoiceGroups.Priority));
            Assert.That(catalog.TryResolvePrefixVoiceGroup("unknown.cue", out _), Is.False);

            Assert.That(catalog.ResolveVoiceGroup("ui.hover"), Is.EqualTo(AudioVoiceGroups.Interface));
            Assert.That(catalog.ResolveVoiceGroup("ui.alert.warn"), Is.EqualTo(AudioVoiceGroups.Priority));
            Assert.That(catalog.ResolveVoiceGroup("ui.explicit"), Is.EqualTo(AudioVoiceGroups.Priority));
            Assert.That(catalog.ResolveVoiceGroup("misc.cue", fallbackVoiceGroup: AudioVoiceGroups.Combat), Is.EqualTo(AudioVoiceGroups.Combat));

            Assert.That(spatialGroup, Is.EqualTo(AudioVoiceGroups.Priority));
            Assert.That(spatialReq.VoiceGroup, Is.EqualTo(AudioVoiceGroups.Priority));
        });

        Assert.That(catalog.RemovePrefixVoiceGroupRule("ui.alert."), Is.True);
        Assert.That(catalog.ResolveVoiceGroup("ui.alert.new"), Is.EqualTo(AudioVoiceGroups.Interface));
        catalog.ClearPrefixVoiceGroupRules();
        Assert.That(catalog.PrefixVoiceGroupRules, Is.Empty);
    }

    private sealed class FakeAmbientSink : IAudioAmbientVoiceSink
    {
        public string? ActiveTrack
        {
            get;
            private set;
        }

        public float LastVolumeDb { get; private set; } = -72f;

        public void StartAmbient(string trackId, float initialVolumeDb)
        {
            ActiveTrack = trackId;
            LastVolumeDb = initialVolumeDb;
        }

        public void SetAmbientVolumeDb(float volumeDb) => LastVolumeDb = volumeDb;

        public void StopAmbient() => ActiveTrack = null;
    }
}
