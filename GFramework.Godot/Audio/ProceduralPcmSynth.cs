// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Audio;

/// <summary>
///     纯托管、确定性的分层程序化 PCM 音频合成器：支持 PolyBLEP 振荡器、FM、带滤波噪声、
///     模态共振体与 Karplus-Strong 拨弦叠加，不依赖 Godot 原生运行时，可直接用于单元测试或离线烘焙。
/// </summary>
public sealed class ProceduralPcmSynth
{
    private const float TwoPi = MathF.PI * 2f;

    /// <summary>
    ///     以指定采样率初始化纯托管合成器。
    /// </summary>
    /// <param name="sampleRate">采样率（Hz），必须为正数。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="sampleRate" /> 非正数时抛出。</exception>
    public ProceduralPcmSynth(int sampleRate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        SampleRate = sampleRate;
    }

    /// <summary>
    ///     获取合成器采样率（Hz）。
    /// </summary>
    public int SampleRate
    {
        get;
    }

    /// <summary>
    ///     判断配方中是否存在配置了非零立体声声像（<see cref="ProceduralSfxLayer.Pan" />）的声学层。
    /// </summary>
    /// <param name="recipe">分层音效配方。</param>
    /// <returns>需要立体声渲染时返回 <see langword="true" />。</returns>
    public static bool RequiresStereo(ProceduralSfxRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        for (var i = 0; i < recipe.Layers.Count; i++)
        {
            var layer = recipe.Layers[i];
            if (layer is not null && float.IsFinite(layer.Pan) && MathF.Abs(layer.Pan) > 1e-4f)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     按给定配方确定性渲染归一化浮点单声道采样缓冲区。
    /// </summary>
    /// <param name="recipe">分层音效配方。</param>
    /// <returns>归一化单声道浮点采样数组。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="recipe" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">配方时长、峰值上限或采样容量非法时抛出。</exception>
    public float[] RenderSamples(ProceduralSfxRecipe recipe)
    {
        var totalSamples = ValidateRecipeAndComputeSampleCount(recipe, bytesPerFrame: 2);
        var mix = new float[totalSamples];
        var rngState = recipe.Seed == 0u ? 0x9E3779B9u : recipe.Seed;
        var firstActiveSample = totalSamples;

        foreach (var layer in recipe.Layers)
        {
            if (layer is null)
            {
                continue;
            }

            MixLayer(mix, layer, recipe.DurationSeconds, ref rngState, ref firstActiveSample);
        }

        FinalizeMix(mix, recipe, firstActiveSample);
        return mix;
    }

    /// <summary>
    ///     按给定配方确定性渲染交错排列的归一化浮点立体声采样缓冲区（<c>[L0, R0, L1, R1, ...]</c>），
    ///     并按等功率声像律将每层的 <see cref="ProceduralSfxLayer.Pan" /> 分配至左右声道。
    /// </summary>
    /// <param name="recipe">分层音效配方。</param>
    /// <returns>长度为 <c>帧数 * 2</c> 的交错立体声浮点采样数组。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="recipe" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">配方时长、峰值上限或采样容量非法时抛出。</exception>
    public float[] RenderStereoSamples(ProceduralSfxRecipe recipe)
    {
        var totalFrames = ValidateRecipeAndComputeSampleCount(recipe, bytesPerFrame: 4);
        var left = new float[totalFrames];
        var right = new float[totalFrames];
        var rngState = recipe.Seed == 0u ? 0x9E3779B9u : recipe.Seed;
        var firstActiveSample = totalFrames;

        foreach (var layer in recipe.Layers)
        {
            if (layer is null)
            {
                continue;
            }

            MixStereoLayer(left, right, layer, recipe.DurationSeconds, ref rngState, ref firstActiveSample);
        }

        FinalizeStereoMix(left, right, recipe, firstActiveSample);
        var interleaved = new float[totalFrames * 2];
        for (var i = 0; i < totalFrames; i++)
        {
            interleaved[i * 2] = left[i];
            interleaved[(i * 2) + 1] = right[i];
        }

        return interleaved;
    }

    /// <summary>
    ///     按给定配方确定性渲染并编码为小端单声道 PCM16 字节数组（保留配方 <see cref="ProceduralSfxRecipe.PeakCeiling" /> 内的完整动态范围）。
    /// </summary>
    /// <param name="recipe">分层音效配方。</param>
    /// <returns>小端 PCM16 字节序列。</returns>
    public byte[] RenderPcm16(ProceduralSfxRecipe recipe)
    {
        var samples = RenderSamples(recipe);
        var bytes = new byte[samples.Length * 2];
        for (var i = 0; i < samples.Length; i++)
        {
            ProceduralAudio.WriteSample(bytes, i, Math.Clamp(samples[i], -1f, 1f));
        }

        return bytes;
    }

    /// <summary>
    ///     按给定配方确定性渲染并编码为交错小端立体声 PCM16 字节数组（每帧 4 字节：左声道 16 位 + 右声道 16 位）。
    /// </summary>
    /// <param name="recipe">分层音效配方。</param>
    /// <returns>交错小端立体声 PCM16 字节序列。</returns>
    public byte[] RenderStereoPcm16(ProceduralSfxRecipe recipe)
    {
        var samples = RenderStereoSamples(recipe);
        var bytes = new byte[samples.Length * 2];
        for (var i = 0; i < samples.Length; i++)
        {
            ProceduralAudio.WriteSample(bytes, i, Math.Clamp(samples[i], -1f, 1f));
        }

        return bytes;
    }

    private int ValidateRecipeAndComputeSampleCount(ProceduralSfxRecipe recipe, int bytesPerFrame)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        if (!float.IsFinite(recipe.DurationSeconds) || recipe.DurationSeconds <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(recipe), "Recipe duration must be a finite positive number.");
        }

        if (!float.IsFinite(recipe.PeakCeiling) || recipe.PeakCeiling <= 0f || recipe.PeakCeiling > 0.98f)
        {
            throw new ArgumentOutOfRangeException(nameof(recipe), "PeakCeiling must be within (0, 0.98].");
        }

        var expectedSamples = (double)SampleRate * recipe.DurationSeconds;
        if (expectedSamples > Array.MaxLength / bytesPerFrame)
        {
            throw new ArgumentOutOfRangeException(nameof(recipe), "Recipe sample buffer exceeds PCM16 capacity.");
        }

        return Math.Max(1, (int)Math.Round(expectedSamples, MidpointRounding.AwayFromZero));
    }

    private void MixLayer(
        float[] mix,
        ProceduralSfxLayer layer,
        float totalDurationSec,
        ref uint rngState,
        ref int firstActiveSample)
    {
        var rendered = RenderLayerBuffer(mix.Length, layer, totalDurationSec, ref rngState, ref firstActiveSample, out var startIndex);
        if (rendered is null)
        {
            return;
        }

        for (var i = 0; i < rendered.Length; i++)
        {
            mix[startIndex + i] += rendered[i];
        }
    }

    private void MixStereoLayer(
        float[] left,
        float[] right,
        ProceduralSfxLayer layer,
        float totalDurationSec,
        ref uint rngState,
        ref int firstActiveSample)
    {
        var rendered = RenderLayerBuffer(left.Length, layer, totalDurationSec, ref rngState, ref firstActiveSample, out var startIndex);
        if (rendered is null)
        {
            return;
        }

        // 等功率立体声声像律：pan = -1 全左 (1, 0)，pan = 0 居中 (sqrt(2)/2, sqrt(2)/2)，pan = +1 全右 (0, 1)。
        var pan = float.IsFinite(layer.Pan) ? Math.Clamp(layer.Pan, -1f, 1f) : 0f;
        var angle = (pan + 1f) * (MathF.PI * 0.25f);
        var leftGain = MathF.Cos(angle);
        var rightGain = MathF.Sin(angle);

        for (var i = 0; i < rendered.Length; i++)
        {
            var sample = rendered[i];
            left[startIndex + i] += sample * leftGain;
            right[startIndex + i] += sample * rightGain;
        }
    }

    private float[]? RenderLayerBuffer(
        int mixLength,
        ProceduralSfxLayer layer,
        float totalDurationSec,
        ref uint rngState,
        ref int firstActiveSample,
        out int startIndex)
    {
        var delaySec = float.IsFinite(layer.DelaySeconds) && layer.DelaySeconds > 0f ? layer.DelaySeconds : 0f;
        startIndex = (int)(delaySec * SampleRate);
        if (startIndex >= mixLength)
        {
            return null;
        }

        if (startIndex < firstActiveSample)
        {
            firstActiveSample = startIndex;
        }

        var requestedDur = float.IsFinite(layer.DurationSeconds) && layer.DurationSeconds > 0f
            ? layer.DurationSeconds
            : MathF.Max(0.005f, totalDurationSec - delaySec);
        var layerCount = Math.Min(mixLength - startIndex, Math.Max(1, (int)(requestedDur * SampleRate)));
        var layerBuf = new float[layerCount];

        switch (layer.Waveform)
        {
            case ProceduralWaveform.Modal:
                RenderModalLayer(layerBuf, layer);
                break;
            case ProceduralWaveform.Pluck:
                RenderPluckLayer(layerBuf, layer, ref rngState);
                break;
            case ProceduralWaveform.Fm:
                RenderFmLayer(layerBuf, layer);
                break;
            default:
                RenderOscOrNoiseLayer(layerBuf, layer, ref rngState);
                break;
        }

        if (layer.FilterType != ProceduralFilterType.None)
        {
            ApplyBiquad(layerBuf, layer.FilterType, layer.FilterFrequencyHz, layer.FilterQ);
        }

        return layerBuf;
    }

    private void RenderOscOrNoiseLayer(float[] buffer, ProceduralSfxLayer layer, ref uint rngState)
    {
        var startHz = MathF.Max(1f, layer.StartFrequencyHz);
        var endHz = layer.EndFrequencyHz > 0f ? layer.EndFrequencyHz : startHz;
        var durSec = buffer.Length / (float)SampleRate;
        var phase = 0d;

        for (var i = 0; i < buffer.Length; i++)
        {
            var u = buffer.Length > 1 ? i / (float)(buffer.Length - 1) : 0f;
            var freq = startHz + ((endHz - startHz) * u);
            var dt = MathF.Max(0f, freq / SampleRate);
            phase = (phase + dt) % 1d;
            var p = (float)phase;

            var sample = layer.Waveform switch
            {
                ProceduralWaveform.Square => (p < 0.5f ? 1f : -1f) + PolyBlep(p, dt) - PolyBlep((p + 0.5f) % 1f, dt),
                ProceduralWaveform.Saw => (2f * p - 1f) - PolyBlep(p, dt),
                ProceduralWaveform.Triangle => 4f * MathF.Abs(p - 0.5f) - 1f,
                ProceduralWaveform.Noise => ProceduralAudio.NextNoise(ref rngState),
                _ => MathF.Sin(TwoPi * p),
            };

            buffer[i] = sample * EvaluateEnvelope(i / (float)SampleRate, durSec, layer) * layer.Gain;
        }
    }

    private void RenderFmLayer(float[] buffer, ProceduralSfxLayer layer)
    {
        var startHz = MathF.Max(1f, layer.StartFrequencyHz);
        var endHz = layer.EndFrequencyHz > 0f ? layer.EndFrequencyHz : startHz;
        var modHz = layer.ModulatorFrequencyHz > 0f ? layer.ModulatorFrequencyHz : startHz * 1.5f;
        var durSec = buffer.Length / (float)SampleRate;
        var modDecay = MathF.Max(0.005f, layer.DecaySeconds);
        var carrierPhase = 0d;
        var modPhase = 0d;

        for (var i = 0; i < buffer.Length; i++)
        {
            var tSec = i / (float)SampleRate;
            var u = buffer.Length > 1 ? i / (float)(buffer.Length - 1) : 0f;
            var cFreq = startHz + ((endHz - startHz) * u);
            carrierPhase += TwoPi * cFreq / SampleRate;
            modPhase += TwoPi * modHz / SampleRate;
            var modAmount = layer.ModulationIndex * MathF.Exp(-tSec / modDecay);
            var sample = MathF.Sin((float)carrierPhase + (modAmount * MathF.Sin((float)modPhase)));
            buffer[i] = sample * EvaluateEnvelope(tSec, durSec, layer) * layer.Gain;
        }
    }

    private void RenderModalLayer(float[] buffer, ProceduralSfxLayer layer)
    {
        var attackSec = MathF.Max(0.0005f, layer.AttackSeconds);
        foreach (var partial in layer.ModalPartials)
        {
            if (!float.IsFinite(partial.FrequencyHz) || partial.FrequencyHz <= 0f || partial.DecaySeconds <= 0f)
            {
                continue;
            }

            var decaySec = MathF.Max(0.003f, partial.DecaySeconds);
            var scaledGain = partial.Gain * layer.Gain;
            for (var i = 0; i < buffer.Length; i++)
            {
                var tSec = i / (float)SampleRate;
                var phase = TwoPi * ((partial.FrequencyHz * tSec) + (partial.PitchDropHz * 0.022f * (1f - MathF.Exp(-tSec / 0.022f))));
                var env = MathF.Min(1f, tSec / attackSec) * MathF.Exp(-tSec / decaySec);
                buffer[i] += MathF.Sin(phase) * scaledGain * env;
            }
        }
    }

    private void RenderPluckLayer(float[] buffer, ProceduralSfxLayer layer, ref uint rngState)
    {
        var freq = MathF.Max(30f, layer.StartFrequencyHz);
        var damping = Math.Clamp(layer.PluckDamping, 0.85f, 0.999f);
        var period = Math.Max(2, (int)MathF.Round(SampleRate / freq, MidpointRounding.AwayFromZero));
        var durSec = buffer.Length / (float)SampleRate;
        var ring = new float[period];
        for (var i = 0; i < period; i++)
        {
            ring[i] = ProceduralAudio.NextNoise(ref rngState);
        }

        for (var i = 0; i < buffer.Length; i++)
        {
            var idx = i % period;
            var next = (idx + 1) % period;
            var value = ring[idx];
            var env = EvaluateEnvelope(i / (float)SampleRate, durSec, layer);
            buffer[i] = value * env * layer.Gain;
            ring[idx] = damping * 0.5f * (value + ring[next]);
        }
    }

    private void FinalizeMix(float[] mix, ProceduralSfxRecipe recipe, int firstActiveSample)
    {
        EnsureFiniteSamples(mix);
        if (recipe.GlobalHighPassHz > 0f)
        {
            ApplyBiquad(mix, ProceduralFilterType.HighPass, recipe.GlobalHighPassHz, 0.707f);
            EnsureFiniteSamples(mix);
        }

        RemoveDcAndFade(mix, firstActiveSample);
        NormalizeAndSoftClip(mix, recipe);
    }

    private void FinalizeStereoMix(float[] left, float[] right, ProceduralSfxRecipe recipe, int firstActiveSample)
    {
        EnsureFiniteSamples(left);
        EnsureFiniteSamples(right);
        if (recipe.GlobalHighPassHz > 0f)
        {
            ApplyBiquad(left, ProceduralFilterType.HighPass, recipe.GlobalHighPassHz, 0.707f);
            ApplyBiquad(right, ProceduralFilterType.HighPass, recipe.GlobalHighPassHz, 0.707f);
            EnsureFiniteSamples(left);
            EnsureFiniteSamples(right);
        }

        RemoveDcAndFade(left, firstActiveSample);
        RemoveDcAndFade(right, firstActiveSample);
        NormalizeAndSoftClipStereo(left, right, recipe);
    }

    private static void NormalizeAndSoftClipStereo(float[] left, float[] right, ProceduralSfxRecipe recipe)
    {
        var peak = 0f;
        var sqSum = 0d;
        for (var i = 0; i < left.Length; i++)
        {
            var ls = left[i];
            var rs = right[i];
            if (!float.IsFinite(ls) || !float.IsFinite(rs))
            {
                throw new InvalidOperationException("Procedural audio synthesis produced a non-finite sample.");
            }

            peak = MathF.Max(peak, MathF.Max(MathF.Abs(ls), MathF.Abs(rs)));
            sqSum += ((double)ls * ls) + ((double)rs * rs);
        }

        if (peak <= 0f || (peak <= 1e-7f && peak <= recipe.PeakCeiling))
        {
            return;
        }

        // 左右声道共用同一缩放因子，确保立体声声像平衡不被独立归一化破坏。
        var scale = ComputeTargetScale(left.Length * 2, sqSum, peak, recipe);
        var tanhNorm = MathF.Tanh(1.05f);
        for (var i = 0; i < left.Length; i++)
        {
            left[i] = Math.Clamp(MathF.Tanh(left[i] * scale * 1.05f) / tanhNorm, -recipe.PeakCeiling, recipe.PeakCeiling);
            right[i] = Math.Clamp(MathF.Tanh(right[i] * scale * 1.05f) / tanhNorm, -recipe.PeakCeiling, recipe.PeakCeiling);
        }
    }

    private static void EnsureFiniteSamples(float[] samples)
    {
        for (var i = 0; i < samples.Length; i++)
        {
            if (!float.IsFinite(samples[i]))
            {
                throw new InvalidOperationException("Procedural audio synthesis produced a non-finite sample.");
            }
        }
    }

    private void RemoveDcAndFade(float[] mix, int firstActiveSample)
    {
        if (firstActiveSample >= mix.Length)
        {
            return;
        }

        var activeLength = mix.Length - firstActiveSample;
        var sum = 0d;
        for (var i = firstActiveSample; i < mix.Length; i++)
        {
            sum += mix[i];
        }

        var dc = (float)(sum / activeLength);
        for (var i = firstActiveSample; i < mix.Length; i++)
        {
            mix[i] -= dc;
        }

        var fadeIn = Math.Min(activeLength / 8, Math.Max(4, SampleRate / 500));
        var fadeOut = Math.Min(activeLength / 4, Math.Max(8, SampleRate / 100));
        for (var i = 0; i < fadeIn; i++)
        {
            mix[firstActiveSample + i] *= i / (float)fadeIn;
        }

        for (var i = 0; i < fadeOut; i++)
        {
            var u = i / (float)fadeOut;
            mix[mix.Length - 1 - i] *= u * u;
        }
    }

    private static void NormalizeAndSoftClip(float[] mix, ProceduralSfxRecipe recipe)
    {
        var peak = 0f;
        var sqSum = 0d;
        for (var i = 0; i < mix.Length; i++)
        {
            var sample = mix[i];
            if (!float.IsFinite(sample))
            {
                throw new InvalidOperationException("Procedural audio synthesis produced a non-finite sample.");
            }

            var av = MathF.Abs(sample);
            if (av > peak)
            {
                peak = av;
            }

            sqSum += (double)sample * sample;
        }

        if (peak <= 0f || (peak <= 1e-7f && peak <= recipe.PeakCeiling))
        {
            return;
        }

        var scale = ComputeTargetScale(mix.Length, sqSum, peak, recipe);
        var tanhNorm = MathF.Tanh(1.05f);
        for (var i = 0; i < mix.Length; i++)
        {
            var scaled = mix[i] * scale;
            mix[i] = Math.Clamp(MathF.Tanh(scaled * 1.05f) / tanhNorm, -recipe.PeakCeiling, recipe.PeakCeiling);
        }
    }

    private static float ComputeTargetScale(int length, double sqSum, float peak, ProceduralSfxRecipe recipe)
    {
        if (float.IsFinite(recipe.TargetRms) && recipe.TargetRms > 0f)
        {
            var rms = MathF.Sqrt((float)(sqSum / length));
            if (rms > 1e-7f)
            {
                return MathF.Min(recipe.TargetRms / rms, recipe.PeakCeiling / peak);
            }
        }

        return peak > recipe.PeakCeiling ? recipe.PeakCeiling / peak : 1f;
    }

    private void ApplyBiquad(float[] samples, ProceduralFilterType type, float frequencyHz, float q)
    {
        var maxCutoff = SampleRate * 0.45f;
        var minCutoff = MathF.Min(10f, maxCutoff);
        var clampedFreq = Math.Clamp(frequencyHz, minCutoff, maxCutoff);
        var clampedQ = MathF.Max(0.1f, q);
        var w0 = TwoPi * clampedFreq / SampleRate;
        var cosW0 = MathF.Cos(w0);
        var alpha = MathF.Sin(w0) / (2f * clampedQ);

        float b0;
        float b1;
        float b2;
        switch (type)
        {
            case ProceduralFilterType.LowPass:
                b0 = (1f - cosW0) * 0.5f;
                b1 = 1f - cosW0;
                b2 = b0;
                break;
            case ProceduralFilterType.HighPass:
                b0 = (1f + cosW0) * 0.5f;
                b1 = -(1f + cosW0);
                b2 = b0;
                break;
            case ProceduralFilterType.BandPass:
                b0 = alpha;
                b1 = 0f;
                b2 = -alpha;
                break;
            default:
                return;
        }

        var a0 = 1f + alpha;
        var nb0 = b0 / a0;
        var nb1 = b1 / a0;
        var nb2 = b2 / a0;
        var na1 = (-2f * cosW0) / a0;
        var na2 = (1f - alpha) / a0;

        float x1 = 0f, x2 = 0f, y1 = 0f, y2 = 0f;
        for (var i = 0; i < samples.Length; i++)
        {
            var x0 = samples[i];
            var y0 = (nb0 * x0) + (nb1 * x1) + (nb2 * x2) - (na1 * y1) - (na2 * y2);
            samples[i] = y0;
            x2 = x1;
            x1 = x0;
            y2 = y1;
            y1 = y0;
        }
    }

    private static float EvaluateEnvelope(float tSec, float durSec, ProceduralSfxLayer layer)
    {
        var attack = MathF.Max(0.0005f, layer.AttackSeconds);
        var decay = MathF.Max(0.002f, layer.DecaySeconds);
        var sustain = Math.Clamp(layer.SustainLevel, 0f, 1f);
        var release = MathF.Max(0.002f, layer.ReleaseSeconds);

        float env;
        if (sustain <= 0f)
        {
            var att = MathF.Min(1f, tSec / attack);
            env = att * MathF.Exp(-MathF.Max(0f, tSec - (attack * 0.25f)) / decay);
        }
        else if (tSec < attack)
        {
            env = tSec / attack;
        }
        else if (tSec < attack + decay)
        {
            env = 1f - ((1f - sustain) * ((tSec - attack) / decay));
        }
        else
        {
            env = sustain;
        }

        var releaseStart = MathF.Max(attack, durSec - release);
        if (tSec > releaseStart)
        {
            var frac = MathF.Max(0f, (durSec - tSec) / MathF.Max(0.0005f, durSec - releaseStart));
            env *= frac;
        }

        return env;
    }

    private static float PolyBlep(float phase, float dt)
    {
        if (dt <= 0f)
        {
            return 0f;
        }

        if (phase < dt)
        {
            var x = phase / dt;
            return x + x - (x * x) - 1f;
        }

        if (phase > 1f - dt)
        {
            var x = (phase - 1f) / dt;
            return (x * x) + x + x + 1f;
        }

        return 0f;
    }
}
