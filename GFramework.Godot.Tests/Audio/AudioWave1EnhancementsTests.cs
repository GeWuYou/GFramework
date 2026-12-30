// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Audio;
using GFramework.Godot.Audio;

namespace GFramework.Godot.Tests.Audio;

/// <summary>
///     验证 Wave 1 音频增强项：多来源命名/定时闪避栈、安全总线效果查找与释放、清单 <c>bgm</c>/<c>ambient</c> 解析、
///     <see cref="AudioCuePlayRequest.PitchScaleBias" />、统一声道组预算与声像、声道组淡出状态机、环境音停播清理及 UI 音频弱引用可卸载生命周期。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class AudioWave1EnhancementsTests
{
    /// <summary>验证 <see cref="AudioBusDuckingState" /> 多来源命名闪避采用“最深衰减优先”语义，且定时闪避到期自动回弹。</summary>
    [Test]
    public void AudioBusDuckingState_KeyedAndTimedSources_Should_ApplyDeepestWinsAndAutoExpire()
    {
        var state = new AudioBusDuckingState(smoothingRate: 20f);

        state.SetDuckSource("dialogue", -6f);
        state.TriggerTimedDuck("impact", -14f, holdSeconds: 0.25f);
        Assert.Multiple(() =>
        {
            Assert.That(state.ActiveDuckSourceCount, Is.EqualTo(2));
            Assert.That(state.TargetGainDb, Is.EqualTo(-14f));
            Assert.That(state.HasDuckSource("dialogue"), Is.True);
            Assert.That(state.TryGetDuckSourceGainDb("impact", out var impactDb), Is.True);
            Assert.That(impactDb, Is.EqualTo(-14f));
        });

        // 0.10s 后定时闪避仍保持 -14 dB。
        state.Update(0.10f);
        Assert.That(state.TargetGainDb, Is.EqualTo(-14f));

        // 超过 0.25s 后 "impact" 自动过期，目标回弹至仍活跃的 "dialogue" (-6 dB)。
        state.Update(0.20f);
        Assert.Multiple(() =>
        {
            Assert.That(state.HasDuckSource("impact"), Is.False);
            Assert.That(state.ActiveDuckSourceCount, Is.EqualTo(1));
            Assert.That(state.TargetGainDb, Is.EqualTo(-6f));
        });

        // 清除 "dialogue" 后回到 0 dB 并旁路。
        var removed = state.ClearDuckSource("dialogue");
        state.SnapToTarget();
        Assert.Multiple(() =>
        {
            Assert.That(removed, Is.True);
            Assert.That(state.ActiveDuckSourceCount, Is.EqualTo(0));
            Assert.That(state.TargetGainDb, Is.EqualTo(0f));
            Assert.That(state.ShouldEnableEffect, Is.False);
        });

        // 非正保持时长不会留下卡死的闪避源。
        state.SetDuckSource("temp", -8f);
        state.TriggerTimedDuck("temp", -8f, holdSeconds: 0f);
        Assert.That(state.HasDuckSource("temp"), Is.False);
    }

    /// <summary>验证 <see cref="GodotAudioBusEffectsController" /> 的安全效果索引查找优先级与纯托管释放安全性。</summary>
    [Test]
    public void GodotAudioBusEffectsController_SelectEffectIndexAndDispose_Should_BeSafeWithoutGodotRuntime()
    {
        var unnamedA = new FakeBusEffect(string.Empty);
        var namedTarget = new FakeBusEffect("GF_DuckingAmplify");
        var movedCached = new FakeBusEffect("CustomOther");
        var effects = new object?[] { "unrelated", unnamedA, namedTarget, movedCached };

        // 精确实例引用优先于名称与类型顺序（防止其他系统插入效果导致索引漂移）。
        var byInstance = GodotAudioBusEffectsController.SelectEffectIndex(
            effects,
            preferredInstance: movedCached,
            preferredName: "GF_DuckingAmplify",
            static effect => effect.Name);
        // 无缓存实例时优先按名称匹配。
        var byName = GodotAudioBusEffectsController.SelectEffectIndex<FakeBusEffect>(
            effects,
            preferredInstance: null,
            preferredName: "GF_DuckingAmplify",
            static effect => effect.Name);
        // 名称未命中时回退至首个同类型效果。
        var byTypeFallback = GodotAudioBusEffectsController.SelectEffectIndex<FakeBusEffect>(
            effects,
            preferredInstance: null,
            preferredName: "MissingName",
            static effect => effect.Name);
        var missing = GodotAudioBusEffectsController.SelectEffectIndex<FakeBusEffect>(
            ["only_other"],
            preferredInstance: null,
            preferredName: null,
            static effect => effect.Name);

        using var controller = new GodotAudioBusEffectsController("Music");
        controller.SetDuckSource("cutscene", -10f);
        controller.TriggerTimedDuck("hit", -16f, holdSeconds: 0.5f);
        Assert.That(controller.DuckingState.TargetGainDb, Is.EqualTo(-16f));

        controller.TryRemoveDuckSource("hit");
        Assert.That(controller.DuckingState.TargetGainDb, Is.EqualTo(-10f));

        controller.Dispose();
        controller.Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(byInstance, Is.EqualTo(3));
            Assert.That(byName, Is.EqualTo(2));
            Assert.That(byTypeFallback, Is.EqualTo(1));
            Assert.That(missing, Is.EqualTo(-1));
            Assert.That(controller.IsDisposed, Is.True);
            Assert.That(controller.DuckingState.ActiveDuckSourceCount, Is.EqualTo(0));
            Assert.That(controller.DuckingState.CurrentGainDb, Is.EqualTo(0f));
        });
    }

    private const string SampleManifestWithBgmAndAmbientJson = """
        {
          "schemaVersion": 1,
          "sampleRate": 48000,
          "cues": [
            {
              "cueId": "ComboHit",
              "variants": ["res://audio/sfx/combo.wav"],
              "pitchJitter": 0.04,
              "pitchScaleBias": 0.15
            }
          ],
          "bgm": [
            {
              "trackId": "MainTheme",
              "paths": ["res://audio/bgm/main.ogg", "res://audio/bgm/main.mp3"],
              "gainDb": -3.0,
              "bus": "Music"
            },
            {
              "id": "VictoryFanfare",
              "path": "res://audio/bgm/victory.mp3",
              "loop": false
            }
          ],
          "ambient": [
            {
              "trackId": "RainLoop",
              "variants": ["res://audio/ambient/rain.ogg"],
              "gainDb": -8.0,
              "bus": "Ambient"
            }
          ]
        }
        """;

    /// <summary>验证 <see cref="AudioCueCatalog" /> 解析 <c>bgm</c>、<c>ambient</c> 分区与 <c>pitchScaleBias</c> 且保持向后兼容。</summary>
    [Test]
    public void AudioCueCatalog_Should_ParseBgmAmbientSectionsAndPitchScaleBias()
    {
        var catalog = new AudioCueCatalog();
        var merged = catalog.MergeManifestJson(SampleManifestWithBgmAndAmbientJson);

        Assert.Multiple(() =>
        {
            Assert.That(catalog.SampleRate, Is.EqualTo(48000));
            Assert.That(merged.Cues, Has.Count.EqualTo(1));
            Assert.That(merged.BgmTracks, Has.Count.EqualTo(2));
            Assert.That(merged.AmbientTracks, Has.Count.EqualTo(1));
            Assert.That(catalog.BgmCount, Is.EqualTo(2));
            Assert.That(catalog.AmbientCount, Is.EqualTo(1));

            Assert.That(catalog.TryGetDefinition("ComboHit", out var cueDef), Is.True);
            Assert.That(cueDef!.PitchScaleBias, Is.EqualTo(0.15f).Within(0.0001f));

            Assert.That(catalog.TryGetBgmDefinition("MainTheme", out var mainTheme), Is.True);
            Assert.That(mainTheme!.Loop, Is.True);
            Assert.That(mainTheme.Paths, Has.Count.EqualTo(2));
            Assert.That(mainTheme.GainDb, Is.EqualTo(-3.0f).Within(0.0001f));

            Assert.That(catalog.TryGetBgmDefinition("VictoryFanfare", out var fanfare), Is.True);
            Assert.That(fanfare!.Loop, Is.False);
            Assert.That(fanfare.Paths, Is.EqualTo(["res://audio/bgm/victory.mp3"]));

            Assert.That(catalog.TryGetAmbientDefinition("RainLoop", out var rain), Is.True);
            Assert.That(rain!.Loop, Is.True);
            Assert.That(rain.BusOverride, Is.EqualTo("Ambient"));
        });

        var bgmOnly = AudioCueCatalog.LoadFromJson("""{"schemaVersion":1,"bgm":[{"trackId":"Boss","path":"res://boss.mp3"}]}""");
        // 验证 cues 同步支持 id 兜底以及 variants -> paths -> path 首个非空源优先级，避免门禁通过但运行期无流静音。
        var cueFallback = AudioCueCatalog.LoadFromJson(
            """
            {
              "schemaVersion": 1,
              "cues": [
                {"cueId": "CuePaths", "paths": ["res://audio/sfx/a.wav"], "path": "res://audio/sfx/ignored.wav"},
                {"id": "LegacyCue", "path": "res://audio/sfx/legacy.wav"}
              ]
            }
            """);
        Assert.Multiple(() =>
        {
            Assert.That(bgmOnly.BgmCount, Is.EqualTo(1));
            Assert.That(cueFallback.TryGetDefinition("CuePaths", out var cuePathsDef), Is.True);
            Assert.That(cuePathsDef!.VariantPaths, Is.EqualTo((string[])["res://audio/sfx/a.wav"]));
            Assert.That(cueFallback.TryGetDefinition("LegacyCue", out var legacyCueDef), Is.True);
            Assert.That(legacyCueDef!.VariantPaths, Is.EqualTo((string[])["res://audio/sfx/legacy.wav"]));
            Assert.Throws<ArgumentException>(() => AudioCueCatalog.LoadFromJson("""{"schemaVersion":1,"bgm":{}}"""));
            Assert.Throws<ArgumentException>(() => AudioCueCatalog.LoadFromJson("""{"schemaVersion":1,"ambient":[{}]}"""));
        });
    }

    /// <summary>验证 <see cref="AudioVoicePool" /> 的 <see cref="AudioCuePlayRequest.PitchScaleBias" /> 与声像/普通音效共享声道组预算。</summary>
    [Test]
    public void AudioVoicePool_Should_ApplyPitchScaleBiasAndUnifyPannedVoiceGroupBudgets()
    {
        var playing = new bool[2];
        ulong now = 100;
        var pool = new AudioVoicePool(
            [new AudioVoiceGroupConfig(AudioVoiceGroups.Combat, 2, "SFX")],
            () => now,
            i => playing[i],
            pitchRngSeed: 0xABCDEF01u);

        var biasedUp = new AudioCuePlayRequest("combo", AudioVoiceGroups.Combat, Priority: 2, PitchJitter: 0f)
        {
            PitchScaleBias = 0.25f,
            Pan = -0.8f,
        };
        var biasedExtremeDown = new AudioCuePlayRequest("heavy", AudioVoiceGroups.Combat, Priority: 2, PitchJitter: 0f)
        {
            PitchScaleBias = -2.0f,
            Pan = 0.8f,
        };
        var centeredLowPriority = new AudioCuePlayRequest("spark", AudioVoiceGroups.Combat, Priority: 1)
        {
            Pan = 0f,
        };

        var ok1 = pool.TryAcquireChannel(biasedUp, out var ch1, out var pitch1);
        playing[ch1] = true;
        var ok2 = pool.TryAcquireChannel(biasedExtremeDown, out var ch2, out var pitch2);
        playing[ch2] = true;

        // 声道组已满（2/2）且均被高优先级声像音效占用，低优先级普通音效必须遵守统一预算被拒绝。
        var ok3 = pool.TryAcquireChannel(centeredLowPriority, out _, out _);

        Assert.Multiple(() =>
        {
            Assert.That(ok1, Is.True);
            Assert.That(ok2, Is.True);
            Assert.That(ok3, Is.False);
            Assert.That(pitch1, Is.EqualTo(1.25f).Within(0.0001f));
            Assert.That(pitch2, Is.EqualTo(0.05f).Within(0.0001f));
            Assert.That(GodotAudioService.ShouldUseSpatialPanning(0f, enableSpatial2DPool: true), Is.False);
            Assert.That(GodotAudioService.ShouldUseSpatialPanning(-0.5f, enableSpatial2DPool: true), Is.True);
            Assert.That(GodotAudioService.ShouldUseSpatialPanning(-0.5f, enableSpatial2DPool: false), Is.False);
            Assert.That(GodotAudioService.ComputePanOffsetX(-0.5f, 800f), Is.EqualTo(-400f).Within(0.001f));
        });
    }

    /// <summary>验证 <see cref="AudioVoiceFadeTracker" /> 平滑推进音量衰减至底噪并停止声道，且支持复用取消。</summary>
    [Test]
    public void AudioVoiceFadeTracker_Should_RampToSilentDbStopAndSupportCancellation()
    {
        var tracker = new AudioVoiceFadeTracker();
        var playing = new Dictionary<(int Channel, bool Spatial), bool>
        {
            [(0, false)] = true,
            [(1, true)] = true,
        };
        var volumes = new Dictionary<(int Channel, bool Spatial), float>
        {
            [(0, false)] = -6f,
            [(1, true)] = 0f,
        };
        var stopped = new List<(int Channel, bool Spatial, float RestoredDb)>();

        tracker.Schedule(channel: 0, startDb: -6f, durationSeconds: 0.4f, isSpatial2D: false);
        tracker.Schedule(channel: 1, startDb: 0f, durationSeconds: 0.4f, isSpatial2D: true);

        tracker.Update(
            deltaSeconds: 0.2f,
            silentDb: -72f,
            (ch, sp) => playing[(ch, sp)],
            (ch, sp, db) => volumes[(ch, sp)] = db,
            (ch, sp, restored) =>
            {
                playing[(ch, sp)] = false;
                volumes[(ch, sp)] = restored;
                stopped.Add((ch, sp, restored));
            });

        // 取消通道 1 的淡出（模拟被新音效复用）。
        tracker.CancelAllForChannel(1);

        tracker.Update(
            deltaSeconds: 0.25f,
            silentDb: -72f,
            (ch, sp) => playing[(ch, sp)],
            (ch, sp, db) => volumes[(ch, sp)] = db,
            (ch, sp, restored) =>
            {
                playing[(ch, sp)] = false;
                volumes[(ch, sp)] = restored;
                stopped.Add((ch, sp, restored));
            });

        Assert.Multiple(() =>
        {
            Assert.That(tracker.ActiveCount, Is.EqualTo(0));
            Assert.That(stopped, Has.Count.EqualTo(1));
            Assert.That(stopped[0], Is.EqualTo((0, false, -6f)));
            Assert.That(playing[(0, false)], Is.False);
            Assert.That(playing[(1, true)], Is.True);
            Assert.That(volumes[(1, true)], Is.EqualTo(-36f).Within(0.01f));
        });
    }

    /// <summary>验证 <see cref="AudioAmbientFader" /> 从空闲起播时不产生多余停播调用，停止或切轨时正确触发停播清理。</summary>
    [Test]
    public void AudioAmbientFader_Should_AvoidSpuriousStopFromIdleAndStopCleanlyOnClear()
    {
        var sink = new CountingAmbientSink();
        var fader = new AudioAmbientFader(sink, silentDb: -72f, fadeOutRate: 4f, fadeInRate: 4f);

        fader.SetTrack("forest", targetGainDb: -4f);
        fader.Update(0.1f);
        var stopsAfterFirstStart = sink.StopCount;

        fader.SetTrack(trackId: null);
        fader.Update(0.5f);

        Assert.Multiple(() =>
        {
            Assert.That(stopsAfterFirstStart, Is.EqualTo(0));
            Assert.That(sink.StopCount, Is.EqualTo(1));
            Assert.That(fader.ActiveTrack, Is.Null);
            Assert.That(sink.ActiveTrack, Is.Null);
        });
    }

    /// <summary>
    ///     验证 <see cref="UiButtonAudioBindingCore" /> 与 <see cref="GodotUiAudioBinder" /> 的可配置音效键、
    ///     <c>TreeExiting</c> 自动解绑与弱引用调度器生命周期。
    /// </summary>
    [Test]
    public void GodotUiAudioBinder_WeakLifecycleAndConfigurableCues_Should_DetachCleanly()
    {
        var harness = new FakeUiButtonBindingHarness();
        var options = new GodotUiAudioOptions
        {
            HoverCueId = "ui.default_hover",
            FocusCueId = "ui.default_focus",
            ClickCueId = "ui.default_click",
            DisabledClickCueId = "ui.default_disabled",
            AutoDetachOnTreeExiting = true,
        };
        var overrides = new GodotUiButtonCueOverrides
        {
            HoverCueId = "ui.confirm_hover",
            FocusCueId = "ui.confirm_focus",
            ClickCueId = "ui.confirm_click",
            DisabledClickCueId = "ui.confirm_disabled",
        };

        var core = new UiButtonAudioBindingCore(harness.Hooks, (cue, interval) => harness.Played.Add((cue, interval)), options, overrides);
        core.Attach();
        core.Attach();
        harness.TriggerHoverFocusAndPress();

        var disabledResolved = GodotUiAudioBinder.TryResolveDisabledClickCue(
            options,
            overrides.DisabledClickCueId,
            out var disabledCue,
            out var disabledInterval);

        harness.TriggerTreeExiting();

        Assert.Multiple(() =>
        {
            Assert.That(harness.Played, Is.EqualTo(
            [
                ("ui.confirm_hover", options.HoverMinIntervalMsec),
                ("ui.confirm_focus", options.FocusMinIntervalMsec),
                ("ui.confirm_click", options.ClickMinIntervalMsec),
            ]));
            Assert.That(disabledResolved, Is.True);
            Assert.That(disabledCue, Is.EqualTo("ui.confirm_disabled"));
            Assert.That(disabledInterval, Is.EqualTo(options.DisabledClickMinIntervalMsec));
            Assert.That(core.IsAttached, Is.False);
            Assert.That(harness.DetachedCount, Is.EqualTo(1));
            Assert.That(harness.TotalSubscribedHandlers, Is.Zero);
        });

        var target = new FakeAudioTarget();
        var weakDispatch = GodotUiAudioBinder.CreateWeakTargetDispatcher(
            target,
            static (svc, cue, interval) => svc.Recorded.Add((cue, interval)));
        weakDispatch("ui.weak_test", 50UL);
        Assert.That(target.Recorded, Is.EqualTo([("ui.weak_test", 50UL)]));
    }

    /// <summary>封装按钮信号钩子与触发器的纯托管测试替身。</summary>
    private sealed class FakeUiButtonBindingHarness
    {
        private readonly List<Action> _hoverHandlers = [];
        private readonly List<Action> _focusHandlers = [];
        private readonly List<Action> _pressedHandlers = [];
        private readonly List<Action> _exitingHandlers = [];

        /// <summary>初始化测试钩子。</summary>
        public FakeUiButtonBindingHarness()
        {
            Hooks = new UiButtonSignalHooks
            {
                SubscribeHover = h => _hoverHandlers.Add(h),
                UnsubscribeHover = h => _hoverHandlers.Remove(h),
                SubscribeFocus = h => _focusHandlers.Add(h),
                UnsubscribeFocus = h => _focusHandlers.Remove(h),
                SubscribePressed = h => _pressedHandlers.Add(h),
                UnsubscribePressed = h => _pressedHandlers.Remove(h),
                SubscribeTreeExiting = h => _exitingHandlers.Add(h),
                UnsubscribeTreeExiting = h => _exitingHandlers.Remove(h),
                IsDisabled = static () => false,
                HasExternalCustomClick = static () => false,
                IsQueuedForDeletion = static () => false,
                OnDetached = () => DetachedCount++,
            };
        }

        /// <summary>获取信号钩子配置。</summary>
        public UiButtonSignalHooks Hooks
        {
            get;
        }

        /// <summary>获取已触发的音效记录。</summary>
        public List<(string CueId, ulong Interval)> Played { get; } = [];

        /// <summary>获取解绑回调触发次数。</summary>
        public int DetachedCount
        {
            get; private set;
        }

        /// <summary>获取当前仍挂接的处理器总数。</summary>
        public int TotalSubscribedHandlers =>
            _hoverHandlers.Count + _focusHandlers.Count + _pressedHandlers.Count + _exitingHandlers.Count;

        /// <summary>依次触发悬停、焦点与点击信号。</summary>
        public void TriggerHoverFocusAndPress()
        {
            _hoverHandlers[0]();
            _focusHandlers[0]();
            _pressedHandlers[0]();
        }

        /// <summary>触发节点退出场景树信号。</summary>
        public void TriggerTreeExiting() => _exitingHandlers[0]();
    }

    /// <summary>用于测试总线效果索引选择算法的替身效果对象。</summary>
    private sealed class FakeBusEffect(string name)
    {
        /// <summary>获取效果器名称。</summary>
        public string Name { get; } = name;
    }

    /// <summary>用于测试弱引用音频服务调度器的替身目标。</summary>
    private sealed class FakeAudioTarget
    {
        /// <summary>获取记录到的音效调用列表。</summary>
        public List<(string CueId, ulong Interval)> Recorded { get; } = [];
    }

    /// <summary>记录停播次数的环境音接收端替身。</summary>
    private sealed class CountingAmbientSink : IAudioAmbientVoiceSink
    {
        /// <summary>获取当前活跃音轨。</summary>
        public string? ActiveTrack
        {
            get; private set;
        }

        /// <summary>获取累计调用 <see cref="StopAmbient" /> 的次数。</summary>
        public int StopCount
        {
            get; private set;
        }

        /// <inheritdoc />
        public void StartAmbient(string trackId, float initialVolumeDb) => ActiveTrack = trackId;

        /// <inheritdoc />
        public void SetAmbientVolumeDb(float volumeDb)
        {
        }

        /// <inheritdoc />
        public void StopAmbient()
        {
            StopCount++;
            ActiveTrack = null;
        }
    }

    /// <summary>验证清单中声明的 BGM/环境音 <see cref="AudioTrackDefinition.GainDb" /> 与 <see cref="AudioTrackDefinition.BusOverride" /> 生效，以及 2D 空间播放请求透传 <see cref="AudioCueOptions.PitchScaleBias" />。</summary>
    [Test]
    public void AudioTrackMetadataAndSpatialPitchBias_Should_ApplyDefinitionGainBusAndOptionPitchBias()
    {
        var bgmDef = new AudioTrackDefinition
        {
            TrackId = "boss",
            Paths = ["res://boss.ogg"],
            Loop = true,
            GainDb = -4.5f,
            BusOverride = "BossMusic",
        };
        var ambientDef = new AudioTrackDefinition
        {
            TrackId = "rain",
            Paths = ["res://rain.ogg"],
            Loop = true,
            GainDb = -6.0f,
            BusOverride = null,
        };

        var catalog = new AudioCueCatalog();
        catalog.Register(new AudioCueDefinition
        {
            CueId = "hit",
            VariantPaths = ["res://hit.wav"],
            VoiceGroup = AudioVoiceGroups.Combat,
            Priority = 2,
            GainDb = -1.0f,
            PitchJitter = 0.05f,
            MaxConcurrentSameCue = 4,
            Category = "sfx",
            PitchScaleBias = 0.12f,
        });

        var spatial = new AudioSpatialResult(GainDbOffset: -2.0f, Pan: 0.5f, IsCulled: false);
        var request = GodotAudioService.BuildSpatial2DPlayRequestCore(
            catalog,
            "hit",
            spatial,
            gainDbOffset: 0.5f,
            new AudioCueOptions { PitchScaleBias = 0.18f, VoiceGroup = AudioVoiceGroups.Interface },
            out var logicalGroup);

        Assert.Multiple(() =>
        {
            Assert.That(GodotAudioService.ResolveEffectiveTrackGainDb(1.5f, bgmDef), Is.EqualTo(-3.0f).Within(0.0001f));
            Assert.That(GodotAudioService.ResolveEffectiveTrackGainDb(0f, ambientDef), Is.EqualTo(-6.0f).Within(0.0001f));
            Assert.That(GodotAudioService.ResolveTrackBusName("Music", bgmDef), Is.EqualTo("BossMusic"));
            Assert.That(GodotAudioService.ResolveTrackBusName("Ambient", ambientDef), Is.EqualTo("Ambient"));
            Assert.That(logicalGroup, Is.EqualTo(AudioVoiceGroups.Interface));
            Assert.That(request.PitchScaleBias, Is.EqualTo(0.30f).Within(0.0001f));
            Assert.That(request.Pan, Is.EqualTo(0.5f).Within(0.0001f));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotAudioService" /> 的非缩放真实时钟步进（<c>Engine.TimeScale == 0</c> 下不冻结）
    ///     与未启用 2D 空间池时的一次性声像警告去重逻辑。
    /// </summary>
    [Test]
    public void GodotAudioService_UnscaledDeltaAndDisabledSpatialPanWarning_Should_EnforceContracts()
    {
        const long freq = 1_000_000L;
        var normalDt = GodotAudioService.ComputeUnscaledDeltaSeconds(1_000_000L, 1_016_000L, freq, fallbackDeltaSeconds: 0d);
        var clampedHitchDt = GodotAudioService.ComputeUnscaledDeltaSeconds(1_000_000L, 3_500_000L, freq, fallbackDeltaSeconds: 0d);
        var firstFrameFallback = GodotAudioService.ComputeUnscaledDeltaSeconds(0L, 1_000_000L, freq, fallbackDeltaSeconds: 0.016d);
        var firstFrameZeroScale = GodotAudioService.ComputeUnscaledDeltaSeconds(0L, 1_000_000L, freq, fallbackDeltaSeconds: 0d);
        var nonMonotonicDt = GodotAudioService.ComputeUnscaledDeltaSeconds(2_000_000L, 1_000_000L, freq, fallbackDeltaSeconds: 0.016d);

        var warned = false;
        var warnCentered = GodotAudioService.ShouldWarnDisabledSpatialPan(0f, enableSpatial2DPool: false, ref warned);
        var warnEnabledPool = GodotAudioService.ShouldWarnDisabledSpatialPan(0.6f, enableSpatial2DPool: true, ref warned);
        var warnFirstDisabled = GodotAudioService.ShouldWarnDisabledSpatialPan(-0.5f, enableSpatial2DPool: false, ref warned);
        var warnSecondDisabled = GodotAudioService.ShouldWarnDisabledSpatialPan(0.8f, enableSpatial2DPool: false, ref warned);

        Assert.Multiple(() =>
        {
            Assert.That(normalDt, Is.EqualTo(0.016f).Within(0.0001f));
            Assert.That(clampedHitchDt, Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(firstFrameFallback, Is.EqualTo(0.016f).Within(0.0001f));
            Assert.That(firstFrameZeroScale, Is.Zero);
            Assert.That(nonMonotonicDt, Is.Zero);

            Assert.That(warnCentered, Is.False);
            Assert.That(warnEnabledPool, Is.False);
            Assert.That(warnFirstDisabled, Is.True);
            Assert.That(warned, Is.True);
            Assert.That(warnSecondDisabled, Is.False);
            Assert.That(new GodotAudioServiceOptions().EnableSpatial2DPool, Is.False);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotAudioService" /> 的入树前显式静音保留写回、只读 <c>IsMuted</c> 不吞事件
    ///     以及外部改写主总线后的静音状态对齐逻辑。
    /// </summary>
    [Test]
    public void GodotAudioService_MuteStartupAndExternalReconciliation_Should_PreserveRequestsAndEvents()
    {
        var lastNotifiedMuted = false;
        var cachedMuted = false;
        var liveReadBeforeSync = GodotAudioService.ReadEffectiveMuteState(cachedMuted, hasLiveBus: true, liveBusMuted: true);
        var externalMuteChanged = GodotAudioService.ReconcileExternalMuteState(
            ref lastNotifiedMuted, ref cachedMuted, hasLiveBus: true, liveBusMuted: true);
        var externalMuteSecondCheck = GodotAudioService.ReconcileExternalMuteState(
            ref lastNotifiedMuted, ref cachedMuted, hasLiveBus: true, liveBusMuted: true);
        var noBusCheck = GodotAudioService.ReconcileExternalMuteState(
            ref lastNotifiedMuted, ref cachedMuted, hasLiveBus: false, liveBusMuted: false);

        var startupExplicitMute = GodotAudioService.ResolveInitialMuteState(
            hasExplicitMuteRequest: true, requestedMuted: true, liveBusMuted: false, out var shouldWriteStartupMute);
        var startupInheritBus = GodotAudioService.ResolveInitialMuteState(
            hasExplicitMuteRequest: false, requestedMuted: false, liveBusMuted: true, out var shouldWriteInherited);

        var unmuteAfterExternalMute = GodotAudioService.EvaluateSetMutedTransition(
            lastNotifiedMuted: false, hasLiveBus: true, liveBusMuted: true, targetMuted: false);
        var confirmExternalMute = GodotAudioService.EvaluateSetMutedTransition(
            lastNotifiedMuted: false, hasLiveBus: true, liveBusMuted: true, targetMuted: true);
        var alreadySynced = GodotAudioService.EvaluateSetMutedTransition(
            lastNotifiedMuted: true, hasLiveBus: true, liveBusMuted: true, targetMuted: true);

        Assert.Multiple(() =>
        {
            Assert.That(liveReadBeforeSync, Is.True);
            Assert.That(externalMuteChanged, Is.True);
            Assert.That(lastNotifiedMuted, Is.True);
            Assert.That(cachedMuted, Is.True);
            Assert.That(externalMuteSecondCheck, Is.False);
            Assert.That(noBusCheck, Is.False);
            Assert.That(startupExplicitMute, Is.True);
            Assert.That(shouldWriteStartupMute, Is.True);
            Assert.That(startupInheritBus, Is.True);
            Assert.That(shouldWriteInherited, Is.False);
            Assert.That(unmuteAfterExternalMute, Is.EqualTo((true, true)));
            Assert.That(confirmExternalMute, Is.EqualTo((true, true)));
            Assert.That(alreadySynced, Is.EqualTo((false, false)));
        });
    }
}
