// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Buffers.Binary;
using System.Linq;
using GFramework.Godot.Audio;

namespace GFramework.Godot.Tests.Audio;

/// <summary>
///     验证 <see cref="ProceduralPcmSynth" /> 的确定性分层合成、模态共振、滤波、拨弦与异常校验语义。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ProceduralPcmSynthTests
{
    /// <summary>
    ///     验证同配方两次渲染输出逐字节一致，且所有采样有限并处于峰值天花板内。
    /// </summary>
    [Test]
    public void RenderSamples_Should_BeDeterministicAndBoundedAcrossLayerTypes()
    {
        var recipe = CreateLayeredRecipe();
        var synth = new ProceduralPcmSynth(24000);
        var a = synth.RenderSamples(recipe);
        var b = synth.RenderSamples(recipe);
        var pcm = synth.RenderPcm16(recipe);

        var peakIdx = 0;
        for (var i = 1; i < a.Length; i++)
        {
            if (MathF.Abs(a[i]) > MathF.Abs(a[peakIdx]))
            {
                peakIdx = i;
            }
        }

        var decodedPeak = BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(peakIdx * 2, 2)) / (float)short.MaxValue;

        Assert.Multiple(() =>
        {
            Assert.That(a.Length, Is.EqualTo(5280));
            Assert.That(a, Is.EqualTo(b));
            Assert.That(pcm.Length, Is.EqualTo(a.Length * 2));
            Assert.That(a.All(float.IsFinite), Is.True);
            Assert.That(a.Max(MathF.Abs), Is.GreaterThan(0.05f));
            Assert.That(a.Max(MathF.Abs), Is.LessThanOrEqualTo(0.801f));
            Assert.That(decodedPeak, Is.EqualTo(a[peakIdx]).Within(1e-3f));
        });
    }

    /// <summary>
    ///     验证非法采样率、非正时长、超界峰值上限以及 <see cref="ProceduralAudio.SynthesizeRecipe" /> 的参数校验会被拒绝。
    /// </summary>
    [Test]
    public void Synth_Should_RejectInvalidParameters()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = new ProceduralPcmSynth(0));
        var synth = new ProceduralPcmSynth(24000);
        Assert.Throws<ArgumentNullException>(() => synth.RenderSamples(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => synth.RenderSamples(new ProceduralSfxRecipe { DurationSeconds = 0f }));
        Assert.Throws<ArgumentOutOfRangeException>(() => synth.RenderSamples(new ProceduralSfxRecipe { PeakCeiling = 1.2f }));

        var audio = new ProceduralAudio(24000);
        Assert.Throws<ArgumentNullException>(() => audio.SynthesizeRecipe(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => audio.SynthesizeRecipe(new ProceduralSfxRecipe { DurationSeconds = 0f }));
    }

    /// <summary>
    ///     验证延迟层保留前导静音且拨弦层响应起音包络参数。
    /// </summary>
    [Test]
    public void RenderSamples_Should_PreserveDelayedSilenceAndPluckEnvelope()
    {
        var delayed = new ProceduralPcmSynth(24000).RenderSamples(new ProceduralSfxRecipe
        {
            DurationSeconds = 0.1f,
            GlobalHighPassHz = 0f,
            Layers =
            [
                new ProceduralSfxLayer
                {
                    Waveform = ProceduralWaveform.Pluck,
                    DelaySeconds = 0.0625f,
                    DurationSeconds = 0.02f,
                    StartFrequencyHz = 220f,
                    Gain = 0.5f,
                },
            ],
        });
        Assert.That(delayed.Take(1500).All(static s => s == 0f), Is.True);

        var fastAttack = RenderPluckWithAttack(0.004f);
        var slowAttack = RenderPluckWithAttack(0.05f);
        Assert.That(fastAttack, Is.Not.EqualTo(slowAttack));
    }

    /// <summary>
    ///     验证低采样率默认配方、极小峰值天花板限幅以及非有限采样溢出保护。
    /// </summary>
    [Test]
    public void RenderSamples_Should_HandleLowSampleRateTinyCeilingAndOverflow()
    {
        var lowRate = new ProceduralPcmSynth(20).RenderSamples(new ProceduralSfxRecipe());
        Assert.Multiple(() =>
        {
            Assert.That(lowRate.Length, Is.GreaterThan(0));
            Assert.That(lowRate.All(float.IsFinite), Is.True);
        });

        var tiny = new ProceduralPcmSynth(24000).RenderSamples(new ProceduralSfxRecipe
        {
            DurationSeconds = 0.02f,
            PeakCeiling = 1e-10f,
            TargetRms = 0f,
            GlobalHighPassHz = 0f,
            Layers =
            [
                new ProceduralSfxLayer
                {
                    Waveform = ProceduralWaveform.Pluck,
                    StartFrequencyHz = 220f,
                    Gain = 1e-8f,
                },
            ],
        });
        Assert.That(tiny.Max(MathF.Abs), Is.LessThanOrEqualTo(1e-10f));

        Assert.Throws<InvalidOperationException>(() =>
            new ProceduralPcmSynth(24000).RenderSamples(new ProceduralSfxRecipe
            {
                DurationSeconds = 0.01f,
                Layers =
                [
                    new ProceduralSfxLayer
                    {
                        Waveform = ProceduralWaveform.Modal,
                        Gain = 2f,
                        ModalPartials = [new ModalPartial(440f, 3e38f, 0.02f)],
                    },
                ],
            }));
    }

    private static float[] RenderPluckWithAttack(float attackSeconds)
    {
        return new ProceduralPcmSynth(24000).RenderSamples(new ProceduralSfxRecipe
        {
            DurationSeconds = 0.14f,
            Seed = 42u,
            Layers =
            [
                new ProceduralSfxLayer
                {
                    Waveform = ProceduralWaveform.Pluck,
                    StartFrequencyHz = 200f,
                    AttackSeconds = attackSeconds,
                    Gain = 0.6f,
                },
            ],
        });
    }

    /// <summary>
    ///     验证 <see cref="ProceduralPcmSynth.RenderPcm16" /> 保留配方允许的 <c>0.98</c> 峰值天花板而不被旧版 <c>0.95</c> 限幅削顶。
    /// </summary>
    [Test]
    public void RenderPcm16_Should_PreserveHeadroomUpToRecipePeakCeiling()
    {
        var recipe = new ProceduralSfxRecipe
        {
            DurationSeconds = 0.08f,
            PeakCeiling = 0.98f,
            TargetRms = 0.85f,
            GlobalHighPassHz = 0f,
            Layers =
            [
                new ProceduralSfxLayer
                {
                    Waveform = ProceduralWaveform.Sine,
                    StartFrequencyHz = 440f,
                    Gain = 1.0f,
                    SustainLevel = 1.0f,
                    AttackSeconds = 0.002f,
                    ReleaseSeconds = 0.002f,
                },
            ],
        };

        var synth = new ProceduralPcmSynth(24000);
        var pcm = synth.RenderPcm16(recipe);
        short maxAbs = 0;
        for (var i = 0; i < pcm.Length; i += 2)
        {
            var sample = (short)(pcm[i] | (pcm[i + 1] << 8));
            var abs = sample == short.MinValue ? short.MaxValue : Math.Abs(sample);
            if (abs > maxAbs)
            {
                maxAbs = abs;
            }
        }

        Assert.That(maxAbs, Is.GreaterThan((short)(0.96f * short.MaxValue)));
    }

    private static ProceduralSfxRecipe CreateLayeredRecipe()
    {
        return new ProceduralSfxRecipe
        {
            DurationSeconds = 0.22f,
            Seed = 0x12345678u,
            PeakCeiling = 0.80f,
            TargetRms = 0.10f,
            Layers =
            [
                new ProceduralSfxLayer
                {
                    Waveform = ProceduralWaveform.Modal,
                    Gain = 0.7f,
                    ModalPartials =
                    [
                        new ModalPartial(920f, 1.0f, 0.045f, 80f),
                        new ModalPartial(1880f, 0.45f, 0.025f),
                    ],
                },
                new ProceduralSfxLayer
                {
                    Waveform = ProceduralWaveform.Fm,
                    StartFrequencyHz = 260f,
                    EndFrequencyHz = 110f,
                    ModulatorFrequencyHz = 520f,
                    ModulationIndex = 3.0f,
                    Gain = 0.5f,
                    FilterType = ProceduralFilterType.LowPass,
                    FilterFrequencyHz = 2400f,
                },
                new ProceduralSfxLayer
                {
                    Waveform = ProceduralWaveform.Pluck,
                    StartFrequencyHz = 180f,
                    DelaySeconds = 0.02f,
                    DurationSeconds = 0.14f,
                    Gain = 0.4f,
                },
                new ProceduralSfxLayer
                {
                    Waveform = ProceduralWaveform.Noise,
                    DurationSeconds = 0.05f,
                    Gain = 0.25f,
                    FilterType = ProceduralFilterType.BandPass,
                    FilterFrequencyHz = 1800f,
                    FilterQ = 1.4f,
                },
            ],
        };
    }
}
