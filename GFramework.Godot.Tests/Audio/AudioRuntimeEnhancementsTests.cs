// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Audio;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Audio;

/// <summary>
///     验证音频保活看门狗判定、总线增益闪避与 6 段均衡器状态机以及程序化立体声声像渲染。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class AudioRuntimeEnhancementsTests
{
    /// <summary>验证 GodotAudioService.ShouldReviveStream 仅在活跃轨道意外停止且非静音/挂起/抑制时返回 true。</summary>
    [Test]
    public void GodotAudioService_ShouldReviveStream_Should_RespectStateFlags()
    {
        Assert.Multiple(() =>
        {
            Assert.That(
                GodotAudioService.ShouldReviveStream(
                    hasRequestedTrack: true,
                    hasStream: true,
                    isPlaying: false,
                    isStreamPaused: false,
                    isSuppressed: false,
                    isSuspended: false,
                    volumeDb: -6f,
                    silentDb: -72f),
                Is.True);

            Assert.That(
                GodotAudioService.ShouldReviveStream(hasRequestedTrack: true, hasStream: true, isPlaying: true, isStreamPaused: false, isSuppressed: false, isSuspended: false, -6f, -72f),
                Is.False);
            Assert.That(
                GodotAudioService.ShouldReviveStream(hasRequestedTrack: true, hasStream: true, isPlaying: false, isStreamPaused: true, isSuppressed: false, isSuspended: false, -6f, -72f),
                Is.False);
            Assert.That(
                GodotAudioService.ShouldReviveStream(hasRequestedTrack: true, hasStream: true, isPlaying: false, isStreamPaused: false, isSuppressed: true, isSuspended: false, -6f, -72f),
                Is.False);
            Assert.That(
                GodotAudioService.ShouldReviveStream(hasRequestedTrack: true, hasStream: true, isPlaying: false, isStreamPaused: false, isSuppressed: false, isSuspended: true, -6f, -72f),
                Is.False);
            Assert.That(
                GodotAudioService.ShouldReviveStream(hasRequestedTrack: true, hasStream: true, isPlaying: false, isStreamPaused: false, isSuppressed: false, isSuspended: false, volumeDb: -72f, silentDb: -72f),
                Is.False);
            Assert.That(
                GodotAudioService.ShouldReviveStream(hasRequestedTrack: false, hasStream: true, isPlaying: false, isStreamPaused: false, isSuppressed: false, isSuspended: false, 0f, -72f),
                Is.False);
            Assert.That(
                GodotAudioService.ShouldReviveStream(
                    hasRequestedTrack: true,
                    hasStream: true,
                    isPlaying: false,
                    isStreamPaused: false,
                    isSuppressed: false,
                    isSuspended: false,
                    volumeDb: -6f,
                    silentDb: -72f,
                    isLooping: false),
                Is.False);
        });
    }

    /// <summary>验证 AudioBusDuckingState 的平滑逼近、闪避切换、旁路阈值与边界夹取行为。</summary>
    [Test]
    public void AudioBusDuckingState_Should_SmoothlyDuckAndBypassWhenOpen()
    {
        var state = new AudioBusDuckingState(smoothingRate: 10f);
        Assert.That(state.ShouldEnableEffect, Is.False);

        state.SetDucked(ducked: true, duckGainDb: -12f);
        var moved = state.Update(0.1f);
        Assert.Multiple(() =>
        {
            Assert.That(moved, Is.True);
            Assert.That(state.CurrentGainDb, Is.LessThan(0f).And.GreaterThan(-12f));
            Assert.That(state.ShouldEnableEffect, Is.True);
        });

        state.SnapToTarget();
        Assert.That(state.CurrentGainDb, Is.EqualTo(-12f));

        state.SetDucked(ducked: false);
        state.SnapToTarget();
        Assert.Multiple(() =>
        {
            Assert.That(state.CurrentGainDb, Is.EqualTo(0f));
            Assert.That(state.ShouldEnableEffect, Is.False);
        });
    }

    /// <summary>验证 AudioBusEq6State 的 6 频段增益插值、平直重置旁路与非法索引/长度校验。</summary>
    [Test]
    public void AudioBusEq6State_Should_InterpolateSixBandsAndValidateBounds()
    {
        var eq = new AudioBusEq6State(smoothingRate: 12f);
        Assert.That(eq.ShouldEnableEffect, Is.False);

        eq.SetBandGainsDb([-6f, -3f, 0f, 2f, 4f, -2f]);
        Assert.That(eq.Update(0.1f), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(eq.ShouldEnableEffect, Is.True);
            Assert.That(eq.GetBandGainDb(0), Is.LessThan(0f));
            Assert.That(eq.GetBandGainDb(4), Is.GreaterThan(0f));
        });

        eq.ResetFlat();
        eq.SnapToTarget();
        Assert.Multiple(() =>
        {
            Assert.That(eq.ShouldEnableEffect, Is.False);
            Assert.That(() => eq.SetBandGainDb(6, 1f), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => eq.SetBandGainsDb([1f, 2f]), Throws.ArgumentException);
        });
    }

    /// <summary>验证 ProceduralPcmSynth 根据 ProceduralSfxLayer.Pan 执行等功率立体声渲染与能量定位。</summary>
    [Test]
    public void ProceduralPcmSynth_WithStereoPan_Should_RouteEnergyToExpectedChannel()
    {
        var synth = new ProceduralPcmSynth(22050);

        var monoRecipe = new ProceduralSfxRecipe
        {
            DurationSeconds = 0.05f,
            Layers = [new ProceduralSfxLayer { Waveform = ProceduralWaveform.Sine, StartFrequencyHz = 440f, Pan = 0f }],
        };
        var leftRecipe = new ProceduralSfxRecipe
        {
            DurationSeconds = 0.05f,
            Layers = [new ProceduralSfxLayer { Waveform = ProceduralWaveform.Sine, StartFrequencyHz = 440f, Pan = -1f }],
        };
        var rightRecipe = new ProceduralSfxRecipe
        {
            DurationSeconds = 0.05f,
            Layers = [new ProceduralSfxLayer { Waveform = ProceduralWaveform.Sine, StartFrequencyHz = 440f, Pan = 1f }],
        };

        var leftInterleaved = synth.RenderStereoSamples(leftRecipe);
        var rightInterleaved = synth.RenderStereoSamples(rightRecipe);
        var stereoPcm = synth.RenderStereoPcm16(leftRecipe);

        var (leftL, leftR) = ComputeChannelEnergy(leftInterleaved);
        var (rightL, rightR) = ComputeChannelEnergy(rightInterleaved);

        Assert.Multiple(() =>
        {
            Assert.That(ProceduralPcmSynth.RequiresStereo(monoRecipe), Is.False);
            Assert.That(ProceduralPcmSynth.RequiresStereo(leftRecipe), Is.True);
            Assert.That(leftL, Is.GreaterThan(0.1));
            Assert.That(leftR, Is.LessThan(1e-6));
            Assert.That(rightR, Is.GreaterThan(0.1));
            Assert.That(rightL, Is.LessThan(1e-6));
            Assert.That(stereoPcm.Length % 4, Is.Zero);
            Assert.That(stereoPcm.Length, Is.EqualTo(leftInterleaved.Length * 2));
        });
    }

    private static (double LeftEnergy, double RightEnergy) ComputeChannelEnergy(float[] interleaved)
    {
        var left = 0.0;
        var right = 0.0;
        for (var i = 0; i < interleaved.Length; i += 2)
        {
            left += interleaved[i] * interleaved[i];
            right += interleaved[i + 1] * interleaved[i + 1];
        }

        return (left, right);
    }
}
