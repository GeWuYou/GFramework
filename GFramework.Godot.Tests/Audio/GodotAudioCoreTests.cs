// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Audio;

namespace GFramework.Godot.Tests.Audio;

/// <summary>
///     验证 <see cref="AudioVoicePool" />、<see cref="AudioDualVoiceCrossfader" /> 与 <see cref="AudioAmbientFader" />
///     的声道隔离、限流、优先级抢占、等功率交叉淡入淡出及环境音平滑切轨行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotAudioCoreTests
{
    /// <summary>
    ///     验证声道池按组隔离并发槽、执行限流、优先复用空闲槽，并在满载时仅抢占不高于请求优先级的槽位。
    /// </summary>
    [Test]
    public void AudioVoicePool_Should_IsolateGroupsThrottleAndPreemptByPriority()
    {
        var playing = new bool[4];
        ulong now = 100;
        var pool = new AudioVoicePool(
            [
                new AudioVoiceGroupConfig(AudioVoiceGroups.Combat, 2, "SFX"),
                new AudioVoiceGroupConfig(AudioVoiceGroups.Interface, 2, "UI"),
            ],
            () => now,
            index => playing[index],
            pitchRngSeed: 0x12345678u);

        Assert.That(pool.TryAcquireChannel(new AudioCuePlayRequest("shot", AudioVoiceGroups.Combat, Priority: 1, MinIntervalMsec: 50, PitchJitter: 0.07f), out var ch0, out var pitch0), Is.True);
        playing[ch0] = true;

        // 冷却窗口内重复请求被限流。
        now = 120;
        Assert.That(pool.TryAcquireChannel(new AudioCuePlayRequest("shot", AudioVoiceGroups.Combat, Priority: 1, MinIntervalMsec: 50), out _, out _), Is.False);

        // 冷却过后分配第二个战斗槽，且不影响界面槽。
        now = 160;
        Assert.That(pool.TryAcquireChannel(new AudioCuePlayRequest("explosion", AudioVoiceGroups.Combat, Priority: 2), out var ch1, out _), Is.True);
        playing[ch1] = true;

        // 战斗组满载时低优先级请求不得抢占高优先级槽，但同等或更高优先级允许抢占。
        Assert.That(pool.TryAcquireChannel(new AudioCuePlayRequest("spark", AudioVoiceGroups.Combat, Priority: 0), out _, out _), Is.False);
        Assert.That(pool.TryAcquireChannel(new AudioCuePlayRequest("crit", AudioVoiceGroups.Combat, Priority: 1), out var preempted, out _), Is.True);
        Assert.That(pool.TryAcquireChannel(new AudioCuePlayRequest("click", AudioVoiceGroups.Interface), out var uiCh, out _), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(ch0, Is.EqualTo(0));
            Assert.That(ch1, Is.EqualTo(1));
            Assert.That(preempted, Is.EqualTo(0));
            Assert.That(uiCh, Is.EqualTo(2));
            Assert.That(pitch0, Is.InRange(0.93f, 1.07f));
            Assert.That(pool.GetChannelDefaultBus(uiCh), Is.EqualTo("UI"));
        });
    }

    /// <summary>
    ///     验证 <see cref="AudioVoicePool" /> 的同音效并发上限与确定性分贝增益抖动偏移计算。
    /// </summary>
    [Test]
    public void AudioVoicePool_Should_EnforceMaxConcurrentSameCueAndComputeVolumeJitter()
    {
        var playing = new bool[4];
        ulong now = 500;
        var pool = new AudioVoicePool(
            [new AudioVoiceGroupConfig(AudioVoiceGroups.Combat, 4, "SFX")],
            () => now,
            index => playing[index],
            pitchRngSeed: 0x2468ACE0u);

        var req = new AudioCuePlayRequest("rifle", AudioVoiceGroups.Combat, Priority: 1, PitchJitter: 0.05f)
        {
            VolumeJitterDb = 1.5f,
            MaxConcurrentSameCue = 2,
        };

        Assert.That(pool.TryAcquireChannel(req, out var c0, out _, out var gain0), Is.True);
        playing[c0] = true;
        Assert.That(pool.TryAcquireChannel(req, out var c1, out _, out var gain1), Is.True);
        playing[c1] = true;

        // 已有 2 个同名音效正在播放时拒绝第 3 个，但不影响不同音效进入空闲槽。
        Assert.That(pool.TryAcquireChannel(req, out _, out _, out _), Is.False);
        Assert.That(pool.TryAcquireChannel(new AudioCuePlayRequest("cannon", AudioVoiceGroups.Combat), out var c2, out _, out var gain2), Is.True);

        // 释放一个同名槽后恢复准入。
        playing[c0] = false;
        Assert.That(pool.TryAcquireChannel(req, out _, out _, out _), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(gain0, Is.InRange(-1.5f, 1.5f));
            Assert.That(gain1, Is.InRange(-1.5f, 1.5f));
            Assert.That(gain2, Is.EqualTo(0f));
            Assert.That(c2, Is.EqualTo(2));
        });
    }

    /// <summary>
    ///     验证双声道 BGM 交叉淡入淡出满足等功率中点增益、支持双槽占满时挂起第三首目标并在淡出完成后自动续切。
    /// </summary>
    [Test]
    public void AudioDualVoiceCrossfader_Should_UseEqualPowerCurveAndQueuePendingTrack()
    {
        var sink = new FakeMusicSink();
        var fader = new AudioDualVoiceCrossfader(sink, silentDb: -72f, defaultCrossfadeSeconds: 1f, defaultStopFadeSeconds: 0.25f);

        fader.RequestTrack("menu", targetGainDb: 0f);
        fader.Update(1f);
        Assert.That(sink.Volumes[0], Is.EqualTo(0f).Within(0.01f));

        // 切至 battle，推进到中点 0.5s：等功率曲线下双声道各自约为 sqrt(0.5) => ~-3.01 dB，高于线性中点 -6.02 dB。
        fader.RequestTrack("battle", targetGainDb: 0f);
        fader.Update(0.5f);
        var midpointDb = sink.Volumes[1];

        // 双槽都被占用期间再请求 boss，应挂起目标直至 battle 过渡完成释放旧槽后自动续切。
        fader.RequestTrack("boss", targetGainDb: 0f);
        Assert.Multiple(() =>
        {
            Assert.That(midpointDb, Is.EqualTo(-3.01f).Within(0.15f));
            Assert.That(fader.RequestedTrack, Is.EqualTo("boss"));
            Assert.That(fader.ActiveTargetTrack, Is.EqualTo("battle"));
        });

        fader.Update(0.5f);
        Assert.Multiple(() =>
        {
            Assert.That(sink.StoppedSlots, Does.Contain(0));
            Assert.That(fader.ActiveTargetTrack, Is.EqualTo("boss"));
            Assert.That(sink.ActiveTracks[0], Is.EqualTo("boss"));
        });

        // 淡出至静音应停止全部声道。
        fader.Update(1f);
        fader.RequestTrack(trackId: null);
        fader.Update(0.25f);
        Assert.Multiple(() =>
        {
            Assert.That(fader.IsTransitioning, Is.False);
            Assert.That(sink.ActiveTracks[0], Is.Null);
            Assert.That(sink.ActiveTracks[1], Is.Null);
        });
    }

    /// <summary>
    ///     验证同一音轨稳态播放后仅调整目标分贝增益时，交叉淡入控制器会平滑更新增益而不会重启声道。
    /// </summary>
    [Test]
    public void AudioDualVoiceCrossfader_SameTrackGainChange_Should_SmoothlyAdjustVolumeWithoutRestart()
    {
        var sink = new FakeMusicSink();
        var fader = new AudioDualVoiceCrossfader(sink, silentDb: -72f, defaultCrossfadeSeconds: 1f, defaultStopFadeSeconds: 0.25f);

        fader.RequestTrack("menu", targetGainDb: 0f);
        fader.Update(1f);
        var startsAfterInitial = sink.StartCalls;

        fader.RequestTrack("menu", targetGainDb: -12f, fadeSeconds: 0.5f);
        Assert.That(fader.IsTransitioning, Is.True);

        fader.Update(0.5f);
        Assert.Multiple(() =>
        {
            Assert.That(fader.IsTransitioning, Is.False);
            Assert.That(sink.StartCalls, Is.EqualTo(startsAfterInitial));
            Assert.That(sink.Volumes[0], Is.EqualTo(-12f).Within(0.1f));
        });
    }

    /// <summary>
    ///     验证环境音淡入淡出控制器按“先淡出旧轨 -> 停止切流 -> 淡入新轨”的顺序执行切轨。
    /// </summary>
    [Test]
    public void AudioAmbientFader_Should_FadeOutSwitchAndFadeInCleanly()
    {
        var sink = new FakeAmbientSink();
        var fader = new AudioAmbientFader(sink, silentDb: -72f, fadeOutRate: 2f, fadeInRate: 2f);

        fader.SetTrack("rain", targetGainDb: -6f);
        fader.Update(0.1f);
        fader.Update(0.5f);

        Assert.Multiple(() =>
        {
            Assert.That(fader.ActiveTrack, Is.EqualTo("rain"));
            Assert.That(fader.CurrentLevel, Is.EqualTo(1f).Within(0.001f));
            Assert.That(sink.LastVolumeDb, Is.EqualTo(-6f).Within(0.1f));
        });

        fader.SetTrack("battle_wind", targetGainDb: -3f);
        fader.Update(0.25f);
        Assert.That(fader.ActiveTrack, Is.EqualTo("rain"));

        fader.Update(0.3f);
        Assert.That(fader.ActiveTrack, Is.EqualTo("battle_wind"));

        fader.Update(0.5f);
        Assert.Multiple(() =>
        {
            Assert.That(fader.CurrentLevel, Is.EqualTo(1f).Within(0.001f));
            Assert.That(sink.LastVolumeDb, Is.EqualTo(-3f).Within(0.1f));
        });

        fader.Reset();
        Assert.Multiple(() =>
        {
            Assert.That(fader.ActiveTrack, Is.Null);
            Assert.That(fader.RequestedTrack, Is.Null);
            Assert.That(sink.LastVolumeDb, Is.EqualTo(-72f));
        });
    }

    /// <summary>
    ///     验证 <see cref="AudioVoicePool" /> 满载抢占时总是优先淘汰最低优先级且最旧的声道，而不是按游标盲目覆盖高优先级声道。
    /// </summary>
    [Test]
    public void AudioVoicePool_Should_PreemptLowestPriorityOldestChannel()
    {
        var playing = new bool[3];
        ulong now = 100;
        var pool = new AudioVoicePool(
            [new AudioVoiceGroupConfig(AudioVoiceGroups.Combat, 3, "SFX")],
            () => now,
            index => playing[index]);

        Assert.That(pool.TryAcquireChannel(new AudioCuePlayRequest("boss", AudioVoiceGroups.Combat, Priority: 5), out var ch0, out _), Is.True);
        playing[ch0] = true;
        Assert.That(pool.TryAcquireChannel(new AudioCuePlayRequest("low_old", AudioVoiceGroups.Combat, Priority: 1), out var ch1, out _), Is.True);
        playing[ch1] = true;
        Assert.That(pool.TryAcquireChannel(new AudioCuePlayRequest("low_new", AudioVoiceGroups.Combat, Priority: 1), out var ch2, out _), Is.True);
        playing[ch2] = true;

        // 游标此时已回到 ch0（priority=5），请求 priority=5 必须淘汰 ch1（最低优先级 1 中最旧的声道）而非 ch0 或 ch2。
        Assert.That(pool.TryAcquireChannel(new AudioCuePlayRequest("crit", AudioVoiceGroups.Combat, Priority: 5), out var victim, out _), Is.True);
        Assert.That(victim, Is.EqualTo(ch1));
    }

    /// <summary>
    ///     验证 <see cref="AudioAmbientFader" /> 达到稳态增益后在后续无变化帧中跳过重复的 <see cref="IAudioAmbientVoiceSink.SetAmbientVolumeDb" /> 调用。
    /// </summary>
    [Test]
    public void AudioAmbientFader_WhenSteady_Should_SkipRedundantVolumeWrites()
    {
        var sink = new FakeAmbientSink();
        var fader = new AudioAmbientFader(sink, silentDb: -72f, fadeOutRate: 2f, fadeInRate: 2f);

        fader.SetTrack("rain", targetGainDb: -6f);
        fader.Update(0.1f);
        fader.Update(1.0f);
        var writesAtSteady = sink.VolumeWriteCount;

        for (var i = 0; i < 10; i++)
        {
            fader.Update(0.016f);
        }

        Assert.That(sink.VolumeWriteCount, Is.EqualTo(writesAtSteady));
    }

    /// <summary>
    ///     验证 <see cref="AudioAmbientFader" /> 在音量写入抛出异常时不提前污染缓存，后续帧仍会重试写入新音量。
    /// </summary>
    [Test]
    public void AudioAmbientFader_WhenVolumeWriteThrows_Should_RetryOnNextUpdate()
    {
        var sink = new FakeAmbientSink();
        var fader = new AudioAmbientFader(sink, silentDb: -72f, fadeOutRate: 2f, fadeInRate: 2f);

        fader.SetTrack("rain", targetGainDb: -6f);
        fader.Update(0.1f);
        fader.Update(1.0f);

        sink.ThrowOnNextVolumeWrite = true;
        fader.SetTrack("rain", targetGainDb: -3f);
        Assert.Throws<InvalidOperationException>(() => fader.Update(0.016f));

        fader.Update(0.016f);
        Assert.That(sink.LastVolumeDb, Is.EqualTo(-3f).Within(0.01f));
    }

    private sealed class FakeMusicSink : IAudioMusicVoiceSink
    {
        public string?[] ActiveTracks { get; } = new string?[2];

        public float[] Volumes { get; } = [-72f, -72f];

        public List<int> StoppedSlots { get; } = [];

        public int StartCalls
        {
            get;
            private set;
        }

        public void StartVoice(int slot, string trackId, float initialVolumeDb)
        {
            StartCalls++;
            ActiveTracks[slot] = trackId;
            Volumes[slot] = initialVolumeDb;
        }

        public void SetVoiceVolumeDb(int slot, float volumeDb) => Volumes[slot] = volumeDb;

        public void StopVoice(int slot)
        {
            ActiveTracks[slot] = null;
            Volumes[slot] = -72f;
            StoppedSlots.Add(slot);
        }
    }

    private sealed class FakeAmbientSink : IAudioAmbientVoiceSink
    {
        public string? ActiveTrack
        {
            get;
            private set;
        }

        public float LastVolumeDb { get; private set; } = -72f;

        public int VolumeWriteCount
        {
            get;
            private set;
        }

        public bool ThrowOnNextVolumeWrite
        {
            get;
            set;
        }

        public void StartAmbient(string trackId, float initialVolumeDb)
        {
            ActiveTrack = trackId;
            LastVolumeDb = initialVolumeDb;
        }

        public void SetAmbientVolumeDb(float volumeDb)
        {
            if (ThrowOnNextVolumeWrite)
            {
                ThrowOnNextVolumeWrite = false;
                throw new InvalidOperationException("Transient ambient sink failure.");
            }

            VolumeWriteCount++;
            LastVolumeDb = volumeDb;
        }

        public void StopAmbient() => ActiveTrack = null;
    }
}
