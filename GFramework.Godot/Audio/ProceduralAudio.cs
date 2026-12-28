// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>按给定采样率构造单声道 PCM16，原生音频流须在 Godot 中创建。</summary>
public sealed class ProceduralAudio
{
    /// <summary>初始化采样率（Hz）。</summary>
    /// <param name="sampleRate">每秒采样数（Hz）。</param>
    /// <exception cref="ArgumentOutOfRangeException">采样率非正数。</exception>
    public ProceduralAudio(int sampleRate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        SampleRate = sampleRate;
    }

    /// <summary>每秒采样数。</summary>
    public int SampleRate
    {
        get;
    }

    private int SampleCount(float duration, int minimum)
    {
        // 保持单精度配方的采样边界，先在 float 域相乘，再转为整数。
        var samples = SampleRate * duration;
        if (!float.IsFinite(samples) || duration <= 0 || (double)samples > Array.MaxLength / 2)
        {
            throw new ArgumentOutOfRangeException(nameof(duration));
        }

        return Math.Max(minimum, (int)samples);
    }

    private int SampleCount(double duration, int minimum)
    {
        if (!double.IsFinite(duration) || duration <= 0 || SampleRate * duration > Array.MaxLength / 2)
        {
            throw new ArgumentOutOfRangeException(nameof(duration));
        }

        return Math.Max(minimum, (int)(SampleRate * duration));
    }

    /// <summary>按序合成音符，可混入方波。</summary>
    /// <param name="totalDuration">输出总时长（秒），必须为有限正数，至少生成一个采样且不能超过单个 PCM16 数组容量。</param>
    /// <param name="notes">
    /// 顺序音符数组。Freq 为有限频率（Hz），非正值表示休止。Dur 为有限正时长（秒）。
    /// Gain 为有限线性振幅倍率，0 为静音，1 为单位增益，负数反相。空数组输出静音。
    /// </param>
    /// <param name="squareMix">方波的有限混合权重，范围 [0, 1]。0 为纯正弦波，1 为纯方波。</param>
    /// <returns>新建的小端单声道 PCM16 流，采样率由构造函数指定。调用方负责释放不再使用的流。</returns>
    /// <exception cref="ArgumentOutOfRangeException">总时长、采样容量或方波混合权重超出允许范围。</exception>
    /// <exception cref="ArgumentException">音符含非有限值或持续时间非正。</exception>
    /// <exception cref="ArgumentNullException">音符数组为空引用。</exception>
    /// <example>
    /// <code>
    /// var synth = new ProceduralAudio(8000);
    /// using var tone = synth.CreateToneSequence(0.125f, [(440f, 0.125f, 0.25f)], squareMix: 0f);
    /// </code>
    /// </example>
    /// <remarks>在 Godot 主线程创建流。每个音符最少占一个采样，超出总时长时截断，剩余时长补静音。混合权重不自动归一化，编码时限制峰值为 ±0.95。</remarks>
    public AudioStreamWav CreateToneSequence(float totalDuration, (float Freq, float Dur, float Gain)[] notes, float squareMix)
    {
        ArgumentNullException.ThrowIfNull(notes);
        if (!float.IsFinite(squareMix) || squareMix is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(squareMix));
        }

        foreach (var (frequency, duration, amplitude) in notes)
        {
            if (!float.IsFinite(frequency) || !float.IsFinite(duration) || duration <= 0 || !float.IsFinite(amplitude))
            {
                throw new ArgumentException("Notes require finite values and a positive duration.", nameof(notes));
            }
        }

        var count = SampleCount(totalDuration, 1);
        var samples = new float[count];
        var cursor = 0;
        var phase = 0d;

        foreach (var (freq, dur, gain) in notes)
        {
            var noteSamples = Math.Min(count - cursor, Math.Max(1, (int)(SampleRate * dur)));
            for (var i = 0; i < noteSamples; i++)
            {
                var t = i / (float)noteSamples;
                var env = MathF.Sin(MathF.Min(1f, t * 8f) * MathF.PI * 0.5f) * (1f - t * 0.85f);
                if (freq > 0f)
                {
                    phase = (phase + (double)freq / SampleRate) % 1d;
                    var sine = MathF.Sin((float)phase * MathF.Tau);
                    var sq = sine >= 0f ? 1f : -1f;
                    samples[cursor + i] = ((1f - squareMix) * sine + squareMix * sq) * gain * env;
                }
            }
            cursor += noteSamples;
            if (cursor >= count)
                break;
        }
        return EncodeWav(samples);
    }

    /// <summary>合成线性扫频和噪声。</summary>
    /// <param name="duration">正的有限秒数。</param>
    /// <param name="startFreq">起始频率（Hz）。</param>
    /// <param name="endFreq">结束频率（Hz）。</param>
    /// <param name="gain">有限的线性振幅系数，通常在 0 到 1 之间。</param>
    /// <param name="noiseMix">噪声的线性权重，调用者传入 [0, 1]，0 为纯音，1 为纯噪声。</param>
    /// <param name="squareMix">方波在线性混合中的权重，调用者传入 [0, 1]，0 为正弦波，1 为方波。</param>
    /// <returns>在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。</returns>
    /// <exception cref="ArgumentOutOfRangeException">时长非法或采样容量超限。</exception>
    public AudioStreamWav CreateSweep(float duration, float startFreq, float endFreq, float gain, float noiseMix, float squareMix)
    {
        var count = SampleCount(duration, 1);
        var samples = new float[count];
        var phase = 0d;
        uint rng = 0x9E3779B9u;

        for (var i = 0; i < count; i++)
        {
            var t = i / (float)count;
            var freq = Mathf.Lerp(startFreq, endFreq, t);
            phase = (phase + (double)freq / SampleRate) % 1d;
            var sine = MathF.Sin((float)phase * MathF.Tau);
            var sq = sine >= 0f ? 1f : -1f;
            var wave = (1f - squareMix) * sine + squareMix * sq;
            var noise = NextNoise(ref rng);
            var env = MathF.Min(1f, t * 14f) * (1f - t);
            samples[i] = ((1f - noiseMix) * wave + noiseMix * noise) * gain * env;
        }
        return EncodeWav(samples);
    }

    /// <summary>合成指数衰减的短音。</summary>
    /// <param name="duration">正的有限秒数。</param>
    /// <param name="startFreq">起始频率（Hz）。</param>
    /// <param name="endFreq">结束频率（Hz）。</param>
    /// <param name="gain">有限的线性振幅系数，通常在 0 到 1 之间。</param>
    /// <param name="noiseMix">噪声的线性权重，调用者传入 [0, 1]，0 为纯音，1 为纯噪声。</param>
    /// <returns>在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。</returns>
    /// <exception cref="ArgumentOutOfRangeException">时长非法或采样容量超限。</exception>
    public AudioStreamWav CreateBurst(float duration, float startFreq, float endFreq, float gain, float noiseMix)
    {
        var count = SampleCount(duration, 1);
        var samples = new float[count];
        var phase = 0d;
        uint rng = 0xA5A5F00Du;

        for (var i = 0; i < count; i++)
        {
            var t = i / (float)count;
            var freq = Mathf.Lerp(startFreq, endFreq, MathF.Sqrt(t));
            phase = (phase + (double)freq / SampleRate) % 1d;
            var tone = MathF.Sin((float)phase * MathF.Tau);
            var noise = NextNoise(ref rng);
            var env = MathF.Exp(-t * 5.2f);
            samples[i] = ((1f - noiseMix) * tone + noiseMix * noise) * gain * env;
        }
        return EncodeWav(samples);
    }

    /// <summary>生成确定性的有符号噪声。</summary>
    /// <param name="state">可变的非零随机种子。</param>
    /// <returns>范围为 [-1,1) 的噪声采样。</returns>
    public static float NextNoise(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return (state & 0xFFFF) / 32768f - 1f;
    }

    /// <summary>限制峰值并编码为单声道音频。</summary>
    /// <param name="samples">归一化采样，峰值限制在 ±0.95。</param>
    /// <returns>小端 PCM16 字节。</returns>
    /// <exception cref="ArgumentOutOfRangeException">编码结果超过数组容量。</exception>
    /// <exception cref="ArgumentNullException">采样数组为空引用。</exception>
    public static byte[] EncodePcm(float[] samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        if (samples.Length > Array.MaxLength / 2)
        {
            throw new ArgumentOutOfRangeException(nameof(samples));
        }

        var bytes = new byte[samples.Length * 2];
        for (var i = 0; i < samples.Length; i++)
        {
            var clamped = Math.Clamp(samples[i], -0.95f, 0.95f);
            var pcm = (short)(clamped * short.MaxValue);
            bytes[i * 2] = (byte)(pcm & 0xFF);
            bytes[i * 2 + 1] = (byte)((pcm >> 8) & 0xFF);
        }

        return bytes;
    }

    /// <summary>编码为单声道音频。</summary>
    /// <param name="samples">归一化采样，峰值限制在 ±0.95。</param>
    /// <returns>在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。</returns>
    /// <exception cref="ArgumentOutOfRangeException">编码结果超过数组容量。</exception>
    /// <exception cref="ArgumentNullException">采样数组为空引用。</exception>
    public AudioStreamWav EncodeWav(float[] samples) => EncodeWav(samples, loop: false);

    /// <summary>编码为单声道音频并按需配置前向循环播放边界。</summary>
    /// <param name="samples">归一化采样，峰值限制在 ±0.95。</param>
    /// <param name="loop">为 <see langword="true" /> 时配置 <see cref="AudioStreamWav.LoopModeEnum.Forward" /> 循环模式。</param>
    /// <returns>在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。</returns>
    /// <exception cref="ArgumentOutOfRangeException">编码结果超过数组容量。</exception>
    /// <exception cref="ArgumentNullException">采样数组为空引用。</exception>
    public AudioStreamWav EncodeWav(float[] samples, bool loop) => PackWav(EncodePcm(samples), stereo: false, loop);

    /// <summary>合成带包络的正弦音。</summary>
    /// <param name="duration">正的有限秒数。</param>
    /// <param name="fStart">起始频率（Hz）。</param>
    /// <param name="fEnd">结束频率（Hz）。</param>
    /// <param name="gain">有限的线性振幅系数，通常在 0 到 1 之间。</param>
    /// <param name="noiseMix">噪声的线性权重，调用者传入 [0, 1]，0 为纯音，1 为纯噪声。</param>
    /// <returns>在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。</returns>
    /// <exception cref="ArgumentOutOfRangeException">时长非法或采样容量超限。</exception>
    public AudioStreamWav SynthesizeTone(double duration, double fStart, double fEnd, double gain, double noiseMix)
    {
        var count = SampleCount(duration, 64);
        var bytes = new byte[count * 2];
        var rng = new Random((int)(fStart * 31) + count);
        var phase = 0.0;
        for (var i = 0; i < count; i++)
        {
            var t = (double)i / count;
            var freq = fStart + ((fEnd - fStart) * t);
            phase += (Math.PI * 2.0 * freq) / SampleRate;
            var env = Math.Sin(Math.Min(1.0, t * 14.0) * Math.PI * 0.5) * Math.Pow(1.0 - t, 1.8);
            var noise = (rng.NextDouble() * 2.0) - 1.0;
            var sample = ((Math.Sin(phase) * (1.0 - noiseMix)) + (noise * noiseMix)) * env * gain;
            WriteSample(bytes, i, sample);
        }

        return PackWav(bytes);
    }

    /// <summary>合成逐音延迟的和弦。</summary>
    /// <param name="duration">正的有限秒数。</param>
    /// <param name="freqs">各声部频率（Hz）。</param>
    /// <param name="gain">有限的线性振幅系数，通常在 0 到 1 之间。</param>
    /// <returns>在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。</returns>
    /// <exception cref="ArgumentOutOfRangeException">时长非法或采样容量超限。</exception>
    /// <exception cref="ArgumentNullException">频率数组为空引用。</exception>
    /// <remarks>频率须为有限值。各声部按 32 毫秒的间隔进入，空数组生成静音。</remarks>
    public AudioStreamWav SynthesizeChord(double duration, double[] freqs, double gain)
    {
        ArgumentNullException.ThrowIfNull(freqs);
        var count = SampleCount(duration, 64);
        var bytes = new byte[count * 2];
        var norm = 1.0 / Math.Max(1, freqs.Length);
        for (var i = 0; i < count; i++)
        {
            var t = (double)i / count;
            var sec = (double)i / SampleRate;
            var env = Math.Sin(Math.Min(1.0, t * 18.0) * Math.PI * 0.5) * Math.Pow(1.0 - t, 1.45);
            var sum = 0.0;
            for (var k = 0; k < freqs.Length; k++)
            {
                var delay = k * 0.032;
                if (sec >= delay)
                {
                    sum += Math.Sin(2.0 * Math.PI * freqs[k] * (sec - delay));
                }
            }

            WriteSample(bytes, i, sum * norm * env * gain);
        }

        return PackWav(bytes);
    }

    /// <summary>合成带通噪声。</summary>
    /// <param name="duration">正的有限秒数。</param>
    /// <param name="gain">有限的线性振幅系数，通常在 0 到 1 之间。</param>
    /// <param name="cutoff">低通滤波系数（0 到 1）。</param>
    /// <returns>在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。</returns>
    /// <exception cref="ArgumentOutOfRangeException">时长非法或采样容量超限。</exception>
    public AudioStreamWav SynthesizeRustle(double duration, double gain, double cutoff)
    {
        var count = SampleCount(duration, 64);
        var bytes = new byte[count * 2];
        var rng = new Random(90421 + count + (int)(cutoff * 100));
        var low = 0.0;
        var prevLow = 0.0;
        for (var i = 0; i < count; i++)
        {
            var t = (double)i / count;
            var white = (rng.NextDouble() * 2.0) - 1.0;
            low += cutoff * (white - low);
            var band = low - (0.72 * prevLow);
            prevLow = low;
            var swishA = Math.Exp(-Math.Pow((t - 0.24) / 0.16, 2.0));
            var swishB = 0.72 * Math.Exp(-Math.Pow((t - 0.62) / 0.22, 2.0));
            var env = Math.Sin(Math.Min(1.0, t * 12.0) * Math.PI * 0.5) * (swishA + swishB) * Math.Pow(1.0 - t, 0.6);
            WriteSample(bytes, i, band * env * gain * 1.4);
        }

        return PackWav(bytes);
    }

    /// <summary>将单个采样编码为小端 PCM16。</summary>
    /// <param name="bytes">目标 PCM 缓冲区。</param>
    /// <param name="index">采样下标，每个采样占两字节。</param>
    /// <param name="value">归一化振幅，越界时饱和。</param>
    /// <exception cref="ArgumentOutOfRangeException">下标越界。</exception>
    /// <exception cref="ArgumentNullException">目标缓冲区为空引用。</exception>
    public static void WriteSample(byte[] bytes, int index, double value)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if ((uint)index >= (uint)(bytes.Length / 2))
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        var clamped = (short)Math.Clamp(Math.Round(value * short.MaxValue, MidpointRounding.ToEven), short.MinValue, short.MaxValue);
        bytes[index * 2] = (byte)(clamped & 0xFF);
        bytes[(index * 2) + 1] = (byte)((clamped >> 8) & 0xFF);
    }

    /// <summary>按分层配方在纯托管合成器中生成 PCM16 音频流（含非零声像层时自动输出立体声）。</summary>
    /// <param name="recipe">分层程序化音效配方。</param>
    /// <returns>在 Godot 主线程创建的 PCM16 流。调用方须在播放结束且不再使用后释放。</returns>
    /// <exception cref="ArgumentNullException">配方为空引用。</exception>
    /// <exception cref="ArgumentOutOfRangeException">配方时长、峰值上限或采样容量非法。</exception>
    public AudioStreamWav SynthesizeRecipe(ProceduralSfxRecipe recipe) => SynthesizeRecipe(recipe, loop: false);

    /// <summary>按分层配方在纯托管合成器中生成 PCM16 音频流，支持按需启用循环播放（含非零声像层时自动输出立体声）。</summary>
    /// <param name="recipe">分层程序化音效配方。</param>
    /// <param name="loop">为 <see langword="true" /> 时配置前向循环播放模式与完整采样帧边界。</param>
    /// <returns>在 Godot 主线程创建的 PCM16 流。调用方须在播放结束且不再使用后释放。</returns>
    /// <exception cref="ArgumentNullException">配方为空引用。</exception>
    /// <exception cref="ArgumentOutOfRangeException">配方时长、峰值上限或采样容量非法。</exception>
    public AudioStreamWav SynthesizeRecipe(ProceduralSfxRecipe recipe, bool loop)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        var synth = new ProceduralPcmSynth(SampleRate);
        if (ProceduralPcmSynth.RequiresStereo(recipe))
        {
            return PackWav(synth.RenderStereoPcm16(recipe), stereo: true, loop);
        }

        return PackWav(synth.RenderPcm16(recipe), stereo: false, loop);
    }

    /// <summary>封装小端单声道 PCM16 数据。</summary>
    /// <param name="pcm">小端单声道 PCM16 字节序列。</param>
    /// <returns>在 Godot 主线程以当前采样率封装的流。播放结束且不再使用后由调用方释放。</returns>
    /// <exception cref="ArgumentNullException">PCM 数据为空引用。</exception>
    /// <exception cref="ArgumentException">字节数为奇数，最后一个 16 位采样不完整。</exception>
    public AudioStreamWav PackWav(byte[] pcm) => PackWav(pcm, stereo: false, loop: false);

    /// <summary>封装小端单声道或立体声 PCM16 数据，并按需配置前向循环模式。</summary>
    /// <param name="pcm">小端 PCM16 字节序列（单声道每帧 2 字节，立体声每帧 4 字节）。</param>
    /// <param name="stereo">是否为交错立体声数据。</param>
    /// <param name="loop">为 <see langword="true" /> 时配置前向循环播放边界。</param>
    /// <returns>在 Godot 主线程以当前采样率封装的流。播放结束且不再使用后由调用方释放。</returns>
    /// <exception cref="ArgumentNullException">PCM 数据为空引用。</exception>
    /// <exception cref="ArgumentException">字节数不是完整采样帧的整数倍时抛出。</exception>
    public AudioStreamWav PackWav(byte[] pcm, bool stereo, bool loop = false)
    {
        ArgumentNullException.ThrowIfNull(pcm);
        var bytesPerFrame = stereo ? 4 : 2;
        if (pcm.Length % bytesPerFrame != 0)
        {
            throw new ArgumentException(
                stereo ? "Stereo PCM16 requires complete 4-byte sample frames." : "PCM16 requires complete sample pairs.",
                nameof(pcm));
        }

        var wav = new AudioStreamWav
        {
            Data = pcm,
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = SampleRate,
            Stereo = stereo,
        };
        if (loop)
        {
            wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            wav.LoopBegin = 0;
            wav.LoopEnd = pcm.Length / bytesPerFrame;
        }

        return wav;
    }
}
