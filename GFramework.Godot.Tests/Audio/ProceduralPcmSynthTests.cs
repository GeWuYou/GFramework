// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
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

        Assert.Multiple(() =>
        {
            Assert.That(a.Length, Is.EqualTo(5280));
            Assert.That(a, Is.EqualTo(b));
            Assert.That(pcm.Length, Is.EqualTo(a.Length * 2));
            Assert.That(a.All(float.IsFinite), Is.True);
            Assert.That(a.Max(MathF.Abs), Is.GreaterThan(0.05f));
            Assert.That(a.Max(MathF.Abs), Is.LessThanOrEqualTo(0.801f));
        });
    }

    /// <summary>
    ///     验证非法采样率、非正时长或超界峰值上限会被拒绝。
    /// </summary>
    [Test]
    public void Synth_Should_RejectInvalidParameters()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = new ProceduralPcmSynth(0));
        var synth = new ProceduralPcmSynth(24000);
        Assert.Throws<ArgumentNullException>(() => synth.RenderSamples(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => synth.RenderSamples(new ProceduralSfxRecipe { DurationSeconds = 0f }));
        Assert.Throws<ArgumentOutOfRangeException>(() => synth.RenderSamples(new ProceduralSfxRecipe { PeakCeiling = 1.2f }));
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
