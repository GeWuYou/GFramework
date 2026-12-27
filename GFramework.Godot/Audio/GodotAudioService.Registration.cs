// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     承载 <see cref="GodotAudioService" /> 的音效、背景音乐、环境音注册、清单加载与查询逻辑。
/// </summary>
public partial class GodotAudioService
{
    /// <summary>优先注册可选外部音效，缺失时才创建回退流。</summary>
    /// <param name="cueId">音效键。</param>
    /// <param name="path">可选的原生资源路径。</param>
    /// <param name="fallback">仅在资源缺失时调用的流工厂。</param>
    /// <returns>是否成功使用外部资源。</returns>
    /// <exception cref="ArgumentNullException">键、回退工厂或工厂返回的音频流为空引用。</exception>
    /// <exception cref="ArgumentException">音效键为空白。</exception>
    /// <remarks>在 Godot 线程调用。缺失外部资源时同步执行回退工厂，重复键更新当前映射。</remarks>
    public bool RegisterSfxWithFallback(string cueId, string? path, Func<AudioStream> fallback) =>
        RegisterSfxWithFallback(cueId, path, fallback, out _);

    /// <summary>返回实际登记的音频流；返回值指示是否使用外部资源。</summary>
    /// <param name="cueId">音效键。</param>
    /// <param name="path">可选的原生资源路径。</param>
    /// <param name="fallback">仅在资源缺失时调用的流工厂。</param>
    /// <param name="selected">最终注册的流。</param>
    /// <returns>是否成功使用外部资源。</returns>
    /// <exception cref="ArgumentNullException">键、回退工厂或工厂返回的音频流为空引用。</exception>
    /// <exception cref="ArgumentException">音效键为空白。</exception>
    /// <remarks>在 Godot 线程调用。缺失外部资源时同步执行回退工厂，重复键更新当前映射。</remarks>
    public bool RegisterSfxWithFallback(string cueId, string? path, Func<AudioStream> fallback, out AudioStream selected)
    {
        ArgumentNullException.ThrowIfNull(fallback);
        var stream = !string.IsNullOrWhiteSpace(path) && ResourceLoader.Exists(path)
            ? ResourceLoader.Load<AudioStream>(path) : null;
        selected = stream ?? fallback();
        RegisterSfx(cueId, selected);
        return stream is not null;
    }

    /// <summary>
    ///     向音效库注册一条已加载或程序化生成的音效流。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="stream">音频流实例。</param>
    public void RegisterSfx(string cueId, AudioStream stream)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cueId);
        ArgumentNullException.ThrowIfNull(stream);
        _sfxBank[cueId] = stream;
        _sfxVariants.Remove(cueId);
    }

    /// <summary>
    ///     向音效库注册同一标识的多个音频变体，播放时自动按确定性无连续重复策略轮选。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="streams">非空的音频流变体列表。</param>
    /// <exception cref="ArgumentException">标识空白或列表为空时抛出。</exception>
    /// <exception cref="ArgumentNullException">列表或任一变体为空引用时抛出。</exception>
    public void RegisterSfxVariants(string cueId, IReadOnlyList<AudioStream> streams)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cueId);
        ArgumentNullException.ThrowIfNull(streams);
        if (streams.Count == 0)
        {
            throw new ArgumentException("At least one audio stream variant is required.", nameof(streams));
        }

        var copy = new AudioStream[streams.Count];
        for (var i = 0; i < streams.Count; i++)
        {
            copy[i] = streams[i] ?? throw new ArgumentNullException(nameof(streams), "Audio variant entry cannot be null.");
        }

        _sfxVariants[cueId] = copy;
        _sfxBank[cueId] = copy[0];
    }

    /// <summary>
    ///     注册单条清单音效定义并尝试加载其变体资源；全部资源缺失时按需使用 <see cref="AudioCueDefinition.FallbackRecipe" /> 合成回退流。
    /// </summary>
    /// <param name="definition">音效定义。</param>
    /// <param name="streamLoader">可选自定义流加载委托；为空时使用 <see cref="ResourceLoader" />。</param>
    /// <param name="fallbackSampleRate">程序化回退合成采样率（Hz），默认 <c>24000</c>。</param>
    /// <returns>成功注册至少一条可用音频流时返回 <see langword="true" />。</returns>
    public bool RegisterCueDefinition(
        AudioCueDefinition definition,
        Func<string, AudioStream?>? streamLoader = null,
        int fallbackSampleRate = 24000)
    {
        ArgumentNullException.ThrowIfNull(definition);
        _catalog.Register(definition);

        var loaded = new List<AudioStream>(definition.VariantPaths.Count);
        foreach (var path in definition.VariantPaths)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                continue;
            }

            var stream = streamLoader is not null
                ? streamLoader(path)
                : (ResourceLoader.Exists(path) ? ResourceLoader.Load<AudioStream>(path) : null);
            if (stream is null)
            {
                continue;
            }

            if (definition.Loop)
            {
                EnableLoopIfSupported(stream);
            }

            loaded.Add(stream);
        }

        if (loaded.Count > 0)
        {
            if (definition.Loop && string.Equals(definition.Category, "ambient", StringComparison.OrdinalIgnoreCase))
            {
                RegisterAmbient(definition.CueId, loaded[0]);
            }

            RegisterSfxVariants(definition.CueId, loaded);
            return true;
        }

        if (definition.FallbackRecipe is not null)
        {
            var synth = new ProceduralAudio(fallbackSampleRate);
            var fallbackStream = synth.SynthesizeRecipe(definition.FallbackRecipe);
            if (definition.Loop)
            {
                EnableLoopIfSupported(fallbackStream);
                if (string.Equals(definition.Category, "ambient", StringComparison.OrdinalIgnoreCase))
                {
                    RegisterAmbient(definition.CueId, fallbackStream);
                }
            }

            RegisterSfx(definition.CueId, fallbackStream);
            return true;
        }

        return false;
    }

    /// <summary>
    ///     从指定 Godot 资源路径（如 <c>res://audio/audio_manifest.json</c>）读取清单文本并批量注册音效定义。
    /// </summary>
    /// <param name="manifestPath">清单文件路径。</param>
    /// <param name="streamLoader">可选自定义流加载委托。</param>
    /// <returns>成功注册的音效条目数；文件缺失或读取失败返回 <c>0</c>。</returns>
    public int LoadAudioManifestFromPath(string manifestPath, Func<string, AudioStream?>? streamLoader = null)
    {
        if (string.IsNullOrWhiteSpace(manifestPath) || !FileAccess.FileExists(manifestPath))
        {
            return 0;
        }

        using var file = FileAccess.Open(manifestPath, FileAccess.ModeFlags.Read);
        if (file is null)
        {
            return 0;
        }

        var json = file.GetAsText();
        return string.IsNullOrWhiteSpace(json) ? 0 : LoadAudioManifest(json, streamLoader);
    }

    /// <summary>
    ///     从 <c>audio_manifest.json</c> 文本批量注册本次清单中的多变体音效与默认播放策略（不重复加载先前已合并的清单条目）。
    /// </summary>
    /// <param name="json">清单 JSON 文本。</param>
    /// <param name="streamLoader">可选自定义流加载委托；为空时使用 <see cref="ResourceLoader" />。</param>
    /// <returns>本次清单中成功注册至少一条音频流的音效条目数量。</returns>
    public int LoadAudioManifest(string json, Func<string, AudioStream?>? streamLoader = null)
    {
        var added = _catalog.MergeJson(json);
        var rate = _catalog.SampleRate > 0 ? _catalog.SampleRate : 24000;
        var registered = 0;
        foreach (var def in added)
        {
            if (RegisterCueDefinition(def, streamLoader, rate))
            {
                registered++;
            }
        }

        return registered;
    }

    /// <summary>
    ///     向背景音乐库注册一条音频流。
    /// </summary>
    /// <param name="trackId">音轨标识键。</param>
    /// <param name="stream">音频流实例。</param>
    public void RegisterBgm(string trackId, AudioStream stream)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(trackId);
        ArgumentNullException.ThrowIfNull(stream);
        _bgmBank[trackId] = stream;
    }

    /// <summary>
    ///     向环境音库注册一条音频流。
    /// </summary>
    /// <param name="trackId">环境音轨标识键。</param>
    /// <param name="stream">音频流实例。</param>
    public void RegisterAmbient(string trackId, AudioStream stream)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(trackId);
        ArgumentNullException.ThrowIfNull(stream);
        _ambientBank[trackId] = stream;
    }

    /// <summary>
    ///     按顺序尝试从候选资源路径加载一条背景音乐流并注册到音轨库（可选自动开启 OGG/WAV 循环）。
    /// </summary>
    /// <param name="trackId">音轨标识键。</param>
    /// <param name="enableLoop">是否对加载的 OGG/WAV 流开启循环播放。</param>
    /// <param name="candidatePaths">按优先级排列的候选资源路径。</param>
    /// <returns>成功加载并注册时返回 <see langword="true" />。</returns>
    public bool TryLoadBgm(string trackId, bool enableLoop = true, params string[] candidatePaths)
    {
        return TryLoadTrack(_bgmBank, trackId, enableLoop, candidatePaths);
    }

    /// <summary>
    ///     按顺序尝试从候选资源路径加载一条环境底噪音轨并注册到环境音库（可选自动开启 OGG/WAV 循环）。
    /// </summary>
    /// <param name="trackId">环境音轨标识键。</param>
    /// <param name="enableLoop">是否对加载的 OGG/WAV 流开启循环播放。</param>
    /// <param name="candidatePaths">按优先级排列的候选资源路径。</param>
    /// <returns>成功加载并注册时返回 <see langword="true" />。</returns>
    public bool TryLoadAmbient(string trackId, bool enableLoop = true, params string[] candidatePaths)
    {
        return TryLoadTrack(_ambientBank, trackId, enableLoop, candidatePaths);
    }

    private static bool TryLoadTrack(
        Dictionary<string, AudioStream> bank,
        string trackId,
        bool enableLoop,
        string[] candidatePaths)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(trackId);
        ArgumentNullException.ThrowIfNull(candidatePaths);

        foreach (var path in candidatePaths)
        {
            if (string.IsNullOrWhiteSpace(path) || !ResourceLoader.Exists(path))
            {
                continue;
            }

            if (ResourceLoader.Load<AudioStream>(path) is not { } stream)
            {
                continue;
            }

            if (enableLoop)
            {
                EnableLoopIfSupported(stream);
            }

            bank[trackId] = stream;
            return true;
        }

        return false;
    }

    /// <summary>检查音效库是否已注册指定音效键。</summary>
    /// <param name="cueId">音效标识键。</param>
    /// <returns>已注册时返回 <see langword="true" />。</returns>
    public bool HasSfx(string cueId) =>
        !string.IsNullOrEmpty(cueId) && (_sfxVariants.ContainsKey(cueId) || _sfxBank.ContainsKey(cueId));

    /// <summary>检查背景音乐库是否已注册指定音轨键。</summary>
    /// <param name="trackId">音轨标识键。</param>
    /// <returns>已注册时返回 <see langword="true" />。</returns>
    public bool HasBgm(string trackId) => !string.IsNullOrEmpty(trackId) && _bgmBank.ContainsKey(trackId);

    /// <summary>检查环境音库是否已注册指定音轨键。</summary>
    /// <param name="trackId">环境音轨标识键。</param>
    /// <returns>已注册时返回 <see langword="true" />。</returns>
    public bool HasAmbient(string trackId) => !string.IsNullOrEmpty(trackId) && _ambientBank.ContainsKey(trackId);

    private static void EnableLoopIfSupported(AudioStream stream)
    {
        if (stream is AudioStreamOggVorbis ogg)
        {
            ogg.Loop = true;
        }
        else if (stream is AudioStreamWav wav && wav.LoopMode == AudioStreamWav.LoopModeEnum.Disabled)
        {
            wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            if (wav.LoopEnd <= wav.LoopBegin)
            {
                var bytesPerSample = wav.Format switch
                {
                    AudioStreamWav.FormatEnum.Format8Bits => 1,
                    AudioStreamWav.FormatEnum.Format16Bits => 2,
                    _ => 0,
                };
                if (bytesPerSample > 0 && wav.Data is { Length: > 0 } data)
                {
                    var channels = wav.Stereo ? 2 : 1;
                    var sampleFrames = data.Length / (bytesPerSample * channels);
                    if (sampleFrames > 0)
                    {
                        wav.LoopBegin = 0;
                        wav.LoopEnd = sampleFrames;
                    }
                }
            }
        }
    }
}
