// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.InteropServices;
using GFramework.Game.Abstractions.Audio;

namespace GFramework.Godot.Audio;

/// <summary>
///     Godot 运行期全局音频服务节点：提供按组隔离的 SFX 声道池（含限流、优先级抢占、确定性音高抖动）、
///     清单驱动的多变体音效库、双声道等功率 BGM 交叉淡入淡出、可选环境音铺底、全局主总线静音与无头/冒烟抑制模式。
/// </summary>
/// <param name="options">音频声道组与淡入淡出配置。</param>
/// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree, AudioServer, and AudioStreamPlayer runtime.")]
public partial class GodotAudioService(GodotAudioServiceOptions options) : Node, IAudioCuePlayer, IAudioMusicVoiceSink, IAudioAmbientVoiceSink
{
    private readonly Dictionary<string, AudioStream> _sfxBank = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AudioStream[]> _sfxVariants = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AudioStream> _bgmBank = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AudioStream> _ambientBank = new(StringComparer.Ordinal);
    private readonly Dictionary<string, StringName> _busNameCache = new(StringComparer.Ordinal);
    private readonly AudioCueCatalog _catalog = new();
    private readonly AudioPlaybackTelemetry _telemetry = new();
    private readonly List<VoiceFadeEntry> _activeVoiceFades = [];
    private GodotAudioServiceOptions _options = options ?? throw new ArgumentNullException(nameof(options));
    private const string Spatial2DVoiceGroupName = "spatial2d";
    private const int MaxCachedBusNames = 64;
    private AudioStreamPlayer[] _sfxPool = [];
    private AudioStreamPlayer2D[] _spatial2DPool = [];
    private string?[] _spatial2DChannelGroups = [];
    private AudioVoicePool? _spatial2DVoicePool;
    private AudioStreamPlayer[] _musicPlayers = [];
    private AudioStreamPlayer? _ambientPlayer;
    private AudioVoicePool? _voicePool;
    private AudioDualVoiceCrossfader? _crossfader;
    private AudioAmbientFader? _ambientFader;
    private bool _initialized;

    /// <summary>
    ///     使用默认配置初始化 Godot 运行期音频服务节点。
    /// </summary>
    public GodotAudioService()
        : this(new GodotAudioServiceOptions())
    {
    }

    /// <summary>
    ///     获取或设置是否抑制硬件播放输出（无头/冒烟模式下仍运行限流、准入事件与混音状态机）。
    /// </summary>
    public bool IsPlaybackSuppressed
    {
        get;
        set;
    }

    /// <summary>
    ///     获取当前主总线是否处于静音状态。
    /// </summary>
    public bool IsMuted
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取累计通过限流与声道分配的音效播放次数。
    /// </summary>
    public int AdmittedCueCount
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取音效播放遥测计数器（准入/拒绝次数、按组统计与峰值并发声道数）。
    /// </summary>
    public AudioPlaybackTelemetry Telemetry => _telemetry;

    /// <summary>
    ///     获取最新请求的背景音乐音轨键。
    /// </summary>
    public string? RequestedBgm => _crossfader?.RequestedTrack;

    /// <summary>
    ///     获取最新请求的环境音轨键。
    /// </summary>
    public string? RequestedAmbient => _ambientFader?.RequestedTrack;

    /// <summary>
    ///     当全局静音状态变化时触发。
    /// </summary>
    public event EventHandler<AudioMuteChangedEventArgs>? MuteChanged;

    /// <summary>
    ///     当某条音效请求通过限流与声道分配时触发（包括抑制播放模式）。
    /// </summary>
    public event EventHandler<AudioCueAdmittedEventArgs>? CueAdmitted;

    /// <summary>
    ///     在节点进入场景树前替换音频服务配置。
    /// </summary>
    /// <param name="options">新的音频配置。</param>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="InvalidOperationException">节点已完成 <see cref="_Ready" /> 初始化后调用时抛出。</exception>
    public void ConfigureOptions(GodotAudioServiceOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (_initialized)
        {
            throw new InvalidOperationException("GodotAudioService options must be configured before _Ready.");
        }

        _options = options;
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        // 仅在调用方未显式配置暂停策略（保持默认 Inherit）时设为 Always，确保暂停界面仍可播放 UI 音效同时尊重显式配置。
        if (ProcessMode == ProcessModeEnum.Inherit)
        {
            ProcessMode = ProcessModeEnum.Always;
        }

        InitializePools();
        OnAudioReady();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        var dt = (float)delta;
        _crossfader?.Update(dt);
        _ambientFader?.Update(dt);
        UpdateVoiceFades(dt);
        OnAudioProcess(delta);
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        Shutdown();
    }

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
    ///     获取当前音频服务关联的音效清单目录（用于查询定义或注册多变体策略）。
    /// </summary>
    public AudioCueCatalog Catalog => _catalog;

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

    /// <summary>
    ///     切换全局主总线静音状态。
    /// </summary>
    public void ToggleMute() => SetMuted(!IsMuted);

    /// <summary>
    ///     设置全局主总线静音状态并在变化时触发 <see cref="MuteChanged" />。
    /// </summary>
    /// <param name="muted">是否静音。</param>
    public void SetMuted(bool muted)
    {
        if (IsMuted == muted)
        {
            return;
        }

        IsMuted = muted;
        var masterIdx = AudioServer.GetBusIndex(GetOrCreateBusStringName(_options.MasterBusName));
        if (masterIdx >= 0)
        {
            AudioServer.SetBusMute(masterIdx, muted);
        }

        MuteChanged?.Invoke(this, new AudioMuteChangedEventArgs(muted));
    }

    /// <summary>
    ///     通过完整请求对象在对应声道组中播放一条已注册音效（多变体音效自动无连续重复轮选）。
    /// </summary>
    /// <param name="request">音效播放请求参数。</param>
    /// <returns>通过限流与声道分配时返回 <see langword="true" />；未注册、被限流或被高优先级占满时返回 <see langword="false" />。</returns>
    public bool PlaySfx(AudioCuePlayRequest request)
    {
        if (_voicePool is null || string.IsNullOrEmpty(request.CueId) || !HasSfx(request.CueId))
        {
            _telemetry.RecordRejected();
            return false;
        }

        if (!_voicePool.TryAcquireChannel(request, out var channel, out var pitchScale, out var gainDbOffset))
        {
            _telemetry.RecordRejected();
            return false;
        }

        if (!TryResolveStream(request.CueId, out var stream))
        {
            _telemetry.RecordRejected();
            return false;
        }

        var baseGainDb = float.IsFinite(request.GainDb) ? request.GainDb : 0f;
        var effectiveGainDb = baseGainDb + gainDbOffset;
        var pan = float.IsFinite(request.Pan) ? Math.Clamp(request.Pan, -1f, 1f) : 0f;

        var suppressed = IsPlaybackSuppressed || IsMuted;
        if (!suppressed)
        {
            DispatchSfxVoice(channel, stream, request, effectiveGainDb, pitchScale, pan);
        }

        CancelVoiceFadeForChannel(channel);
        AdmittedCueCount++;
        _telemetry.RecordAdmitted(request.VoiceGroup, CountActiveSfxVoices());
        CueAdmitted?.Invoke(this, new AudioCueAdmittedEventArgs(
            request.CueId,
            request.VoiceGroup,
            channel,
            effectiveGainDb,
            pitchScale,
            suppressed,
            pan));
        return true;
    }

    /// <summary>
    ///     使用便捷参数在指定声道组中播放一条已注册音效。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="voiceGroup">目标声道组名称。</param>
    /// <param name="minIntervalMsec">最小限流间隔（毫秒）。</param>
    /// <param name="gainDb">附加分贝增益偏移（dB）。</param>
    /// <param name="pitchJitter">音高对称抖动幅度。</param>
    /// <param name="priority">抢占优先级。</param>
    /// <param name="busOverride">可选音频总线覆写。</param>
    /// <returns>成功准入时返回 <see langword="true" />。</returns>
    public bool PlaySfx(
        string cueId,
        string voiceGroup = AudioVoiceGroups.Interface,
        ulong minIntervalMsec = 0,
        float gainDb = 0f,
        float pitchJitter = 0f,
        int priority = 0,
        string? busOverride = null)
    {
        return PlaySfx(new AudioCuePlayRequest(
            cueId,
            voiceGroup,
            priority,
            minIntervalMsec,
            gainDb,
            pitchJitter,
            busOverride));
    }

    /// <inheritdoc />
    bool IAudioCuePlayer.PlaySfx(string cueId, AudioCueOptions? options) => PlayCue(cueId, options);

    /// <summary>
    ///     按音效清单目录中的默认策略播放音效，并合并可选单次覆写参数（不与旧版 <see cref="PlaySfx(string, string, ulong, float, float, int, string?)" /> 产生单参重载冲突）。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="options">可选单次覆写选项。</param>
    /// <returns>成功准入时返回 <see langword="true" />。</returns>
    public bool PlayCue(string cueId, AudioCueOptions? options = null)
    {
        var hasDef = _catalog.TryGetDefinition(cueId, out var def);
        var request = new AudioCuePlayRequest(
            cueId,
            options?.VoiceGroup ?? (hasDef ? def!.VoiceGroup : AudioVoiceGroups.Interface),
            options?.Priority ?? (hasDef ? def!.Priority : 0),
            options?.MinIntervalMsec ?? (hasDef ? def!.MinIntervalMsec : 0UL),
            (hasDef ? def!.GainDb : 0f) + (options?.GainDb ?? 0f),
            options?.PitchJitter ?? (hasDef ? def!.PitchJitter : 0f),
            options?.BusOverride ?? (hasDef ? def!.BusOverride : null))
        {
            VolumeJitterDb = options?.VolumeJitterDb ?? (hasDef ? def!.VolumeJitterDb : 0f),
            MaxConcurrentSameCue = options?.MaxConcurrentSameCue ?? (hasDef ? def!.MaxConcurrentSameCue : 0),
            Pan = options?.Pan ?? 0f,
        };
        return PlaySfx(request);
    }

    /// <summary>
    ///     使用清单默认策略播放指定标识音效，并显式传入附加增益偏移与可选限流/总线覆写。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="gainDbOffset">附加分贝增益偏移（dB）。</param>
    /// <param name="minIntervalOverride">可选最小限流间隔覆写（毫秒）。</param>
    /// <param name="busOverride">可选音频总线覆写。</param>
    /// <returns>成功准入时返回 <see langword="true" />。</returns>
    public bool PlayCue(
        string cueId,
        float gainDbOffset,
        ulong? minIntervalOverride = null,
        string? busOverride = null)
    {
        return PlayCue(cueId, new AudioCueOptions
        {
            GainDb = gainDbOffset,
            MinIntervalMsec = minIntervalOverride,
            BusOverride = busOverride,
        });
    }

    /// <summary>
    ///     基于 2D 声源与听者坐标计算距离衰减与声像，并合并可选 <see cref="AudioCueOptions" /> 后播放音效。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="worldPosition">声源世界坐标。</param>
    /// <param name="listenerPosition">听者世界坐标。</param>
    /// <param name="spatialOptions">可选空间衰减配置。</param>
    /// <param name="cueOptions">可选单次音效播放覆写选项。</param>
    /// <returns>未被空间剔除且成功准入时返回 <see langword="true" />。</returns>
    public bool PlayCueAt(
        string cueId,
        Vector2 worldPosition,
        Vector2 listenerPosition,
        AudioSpatialOptions? spatialOptions,
        AudioCueOptions? cueOptions)
    {
        var spatial = AudioSpatialCalculator.Compute(
            worldPosition.X,
            worldPosition.Y,
            listenerPosition.X,
            listenerPosition.Y,
            spatialOptions);
        if (spatial.IsCulled)
        {
            _telemetry.RecordRejected();
            return false;
        }

        var extraGainDb = cueOptions?.GainDb ?? 0f;
        if (_options.EnableSpatial2DPool && _spatial2DPool.Length > 0)
        {
            return PlayCueAtSpatial2D(
                cueId,
                worldPosition,
                listenerPosition,
                spatial,
                extraGainDb,
                cueOptions,
                spatialOptions);
        }

        var merged = new AudioCueOptions
        {
            VoiceGroup = cueOptions?.VoiceGroup,
            Priority = cueOptions?.Priority,
            MinIntervalMsec = cueOptions?.MinIntervalMsec,
            GainDb = extraGainDb + spatial.GainDbOffset,
            PitchJitter = cueOptions?.PitchJitter,
            VolumeJitterDb = cueOptions?.VolumeJitterDb,
            MaxConcurrentSameCue = cueOptions?.MaxConcurrentSameCue,
            BusOverride = cueOptions?.BusOverride,
            Pan = spatial.Pan,
        };
        return PlayCue(cueId, merged);
    }

    /// <summary>
    ///     平滑淡出并停止指定声道组中所有正在播放的音效通道（含匹配的 2D 空间音效声道，适用于切场或跳过过场时消除突兀截断）。
    /// </summary>
    /// <param name="voiceGroup">目标声道组名称（可传入逻辑声道组名或 <c>"spatial2d"</c>）。</param>
    /// <param name="fadeSeconds">淡出时长（秒，默认 <c>0.25f</c>；不大于 0 时立即停止）。</param>
    /// <returns>受到淡出或停止影响的活跃通道数量。</returns>
    public int FadeOutVoiceGroup(string voiceGroup, float fadeSeconds = 0.25f)
    {
        if (string.IsNullOrWhiteSpace(voiceGroup))
        {
            return 0;
        }

        var immediate = !float.IsFinite(fadeSeconds) || fadeSeconds <= 0.01f;
        var affected = FadeOutStandardVoiceGroup(voiceGroup, fadeSeconds, immediate);
        affected += FadeOutSpatial2DVoiceGroup(voiceGroup, fadeSeconds, immediate);
        return affected;
    }

    private int FadeOutStandardVoiceGroup(string voiceGroup, float fadeSeconds, bool immediate)
    {
        if (_voicePool is null || !_voicePool.TryGetGroupChannelRange(voiceGroup, out var start, out var count))
        {
            return 0;
        }

        var affected = 0;
        for (var i = 0; i < count; i++)
        {
            var channel = start + i;
            if ((uint)channel >= (uint)_sfxPool.Length)
            {
                continue;
            }

            var player = _sfxPool[channel];
            if (!GodotObject.IsInstanceValid(player) || !player.Playing)
            {
                continue;
            }

            affected++;
            CancelVoiceFadeForChannel(channel, isSpatial2D: false);
            if (immediate)
            {
                player.Stop();
            }
            else
            {
                _activeVoiceFades.Add(new VoiceFadeEntry(channel, player.VolumeDb, fadeSeconds, Elapsed: 0f, IsSpatial2D: false));
            }
        }

        return affected;
    }

    private int FadeOutSpatial2DVoiceGroup(string voiceGroup, float fadeSeconds, bool immediate)
    {
        if (_spatial2DPool.Length == 0)
        {
            return 0;
        }

        var matchAllSpatial = string.Equals(voiceGroup, Spatial2DVoiceGroupName, StringComparison.OrdinalIgnoreCase);
        var affected = 0;
        for (var channel = 0; channel < _spatial2DPool.Length; channel++)
        {
            var player = _spatial2DPool[channel];
            if (!GodotObject.IsInstanceValid(player) || !player.Playing)
            {
                continue;
            }

            var channelGroup = (uint)channel < (uint)_spatial2DChannelGroups.Length
                ? _spatial2DChannelGroups[channel]
                : null;
            if (!matchAllSpatial && !string.Equals(channelGroup, voiceGroup, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            affected++;
            CancelVoiceFadeForChannel(channel, isSpatial2D: true);
            if (immediate)
            {
                player.Stop();
            }
            else
            {
                _activeVoiceFades.Add(new VoiceFadeEntry(channel, player.VolumeDb, fadeSeconds, Elapsed: 0f, IsSpatial2D: true));
            }
        }

        return affected;
    }

    /// <summary>
    ///     基于 2D 声源与听者坐标计算距离衰减与声像后，按清单策略播放音效。
    ///     默认池化播放器将应用距离分贝衰减，同时把夹取后的立体声声像通过 <see cref="CueAdmitted" /> 与 <see cref="OnVoiceDispatched" /> 透传给自定义空间混音子类。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="worldPosition">声源世界坐标。</param>
    /// <param name="listenerPosition">听者世界坐标（如镜头中心）。</param>
    /// <param name="spatialOptions">可选空间衰减配置。</param>
    /// <param name="gainDbOffset">附加分贝增益偏移（dB）。</param>
    /// <returns>未被空间剔除且成功准入时返回 <see langword="true" />。</returns>
    public bool PlayCueAt(
        string cueId,
        Vector2 worldPosition,
        Vector2 listenerPosition,
        AudioSpatialOptions? spatialOptions = null,
        float gainDbOffset = 0f)
    {
        var spatial = AudioSpatialCalculator.Compute(
            worldPosition.X,
            worldPosition.Y,
            listenerPosition.X,
            listenerPosition.Y,
            spatialOptions);
        if (spatial.IsCulled)
        {
            _telemetry.RecordRejected();
            return false;
        }

        if (_options.EnableSpatial2DPool && _spatial2DPool.Length > 0)
        {
            return PlayCueAtSpatial2D(
                cueId,
                worldPosition,
                listenerPosition,
                spatial,
                gainDbOffset,
                cueOptions: null,
                spatialOptions);
        }

        return PlayCue(cueId, new AudioCueOptions
        {
            GainDb = gainDbOffset + spatial.GainDbOffset,
            Pan = spatial.Pan,
        });
    }

    private bool PlayCueAtSpatial2D(
        string cueId,
        Vector2 worldPosition,
        Vector2 listenerPosition,
        AudioSpatialResult spatial,
        float gainDbOffset,
        AudioCueOptions? cueOptions,
        AudioSpatialOptions? spatialOptions)
    {
        if (_spatial2DVoicePool is null || string.IsNullOrEmpty(cueId) || !HasSfx(cueId))
        {
            _telemetry.RecordRejected();
            return false;
        }

        var request = BuildSpatial2DPlayRequest(cueId, spatial, gainDbOffset, cueOptions, out var logicalVoiceGroup);
        if (!_spatial2DVoicePool.TryAcquireChannel(request, out var channel, out var pitchScale, out var gainDbJitter) ||
            !TryResolveStream(cueId, out var stream))
        {
            _telemetry.RecordRejected();
            return false;
        }

        var effectiveGainDb = (float.IsFinite(request.GainDb) ? request.GainDb : 0f) + gainDbJitter;
        var suppressed = IsPlaybackSuppressed || IsMuted;
        var maxDistance = ResolveSpatial2DMaxDistance(
            spatialOptions,
            _options.Spatial2DMaxDistance,
            worldPosition.DistanceTo(listenerPosition));
        if ((uint)channel < (uint)_spatial2DChannelGroups.Length)
        {
            _spatial2DChannelGroups[channel] = logicalVoiceGroup;
        }

        if (!suppressed)
        {
            DispatchSpatial2DVoice(channel, stream, worldPosition, request.BusOverride, effectiveGainDb, pitchScale, maxDistance);
        }

        CancelVoiceFadeForChannel(channel, isSpatial2D: true);
        AdmittedCueCount++;
        _telemetry.RecordAdmitted(logicalVoiceGroup, CountActiveSfxVoices());
        CueAdmitted?.Invoke(this, new AudioCueAdmittedEventArgs(
            request.CueId,
            logicalVoiceGroup,
            channel,
            effectiveGainDb,
            pitchScale,
            suppressed,
            spatial.Pan));
        return true;
    }

    private AudioCuePlayRequest BuildSpatial2DPlayRequest(
        string cueId,
        AudioSpatialResult spatial,
        float gainDbOffset,
        AudioCueOptions? cueOptions,
        out string logicalVoiceGroup)
    {
        var hasDef = _catalog.TryGetDefinition(cueId, out var def);
        logicalVoiceGroup = !string.IsNullOrWhiteSpace(cueOptions?.VoiceGroup)
            ? cueOptions!.VoiceGroup!
            : (hasDef ? def!.VoiceGroup : AudioVoiceGroups.Combat);
        return new AudioCuePlayRequest(
            cueId,
            Spatial2DVoiceGroupName,
            cueOptions?.Priority ?? (hasDef ? def!.Priority : 0),
            cueOptions?.MinIntervalMsec ?? (hasDef ? def!.MinIntervalMsec : 0UL),
            (hasDef ? def!.GainDb : 0f) + gainDbOffset + spatial.GainDbOffset,
            cueOptions?.PitchJitter ?? (hasDef ? def!.PitchJitter : 0f),
            cueOptions?.BusOverride ?? (hasDef ? def!.BusOverride : null))
        {
            VolumeJitterDb = cueOptions?.VolumeJitterDb ?? (hasDef ? def!.VolumeJitterDb : 0f),
            MaxConcurrentSameCue = cueOptions?.MaxConcurrentSameCue ?? (hasDef ? def!.MaxConcurrentSameCue : 0),
            Pan = spatial.Pan,
        };
    }

    /// <summary>
    ///     根据本次空间选项与池默认配置解析 <see cref="AudioStreamPlayer2D.MaxDistance" />，
    ///     确保原生 2D 播放器听距与 <see cref="AudioSpatialOptions" /> 保持同步且不会在未开启剔除时过早截断远距声音。
    /// </summary>
    /// <param name="spatialOptions">本次播放的空间衰减配置。</param>
    /// <param name="fallbackMaxDistance">音频服务配置的默认 2D 听距。</param>
    /// <param name="actualDistance">声源与听者的当前距离。</param>
    /// <returns>同步给 <see cref="AudioStreamPlayer2D.MaxDistance" /> 的正有限距离值。</returns>
    internal static float ResolveSpatial2DMaxDistance(
        AudioSpatialOptions? spatialOptions,
        float fallbackMaxDistance,
        float actualDistance)
    {
        var fallback = float.IsFinite(fallbackMaxDistance) && fallbackMaxDistance > 0f
            ? fallbackMaxDistance
            : 2000f;
        var resolved = spatialOptions is not null &&
                       float.IsFinite(spatialOptions.MaxDistance) &&
                       spatialOptions.MaxDistance > 0f
            ? spatialOptions.MaxDistance
            : fallback;

        if (spatialOptions is { CullBeyondMaxDistance: false } &&
            float.IsFinite(actualDistance) &&
            actualDistance >= resolved)
        {
            return actualDistance + 1f;
        }

        return resolved;
    }

    private void DispatchSpatial2DVoice(
        int channel,
        AudioStream stream,
        Vector2 worldPosition,
        string? busOverride,
        float volumeDb,
        float pitchScale,
        float maxDistance)
    {
        if ((uint)channel >= (uint)_spatial2DPool.Length)
        {
            return;
        }

        var player = _spatial2DPool[channel];
        if (!GodotObject.IsInstanceValid(player))
        {
            return;
        }

        if (player.Playing)
        {
            player.Stop();
        }

        player.GlobalPosition = worldPosition;
        player.MaxDistance = maxDistance;
        player.Stream = stream;
        player.Bus = ResolveBusName(string.IsNullOrWhiteSpace(busOverride) ? _options.Spatial2DBusName : busOverride);
        player.VolumeDb = volumeDb;
        player.PitchScale = pitchScale;
        player.Play();
    }

    /// <summary>
    ///     平滑交叉淡入淡出切换到目标背景音乐；传入 <see langword="null" /> 或未注册音轨将淡出至静音。
    /// </summary>
    /// <param name="trackId">目标音轨标识键。</param>
    /// <param name="targetGainDb">目标音轨稳态分贝增益（dB）。</param>
    /// <param name="fadeSeconds">可选自定义过渡时长（秒）。</param>
    public void SetBgm(string? trackId, float targetGainDb = 0f, float? fadeSeconds = null) =>
        SetBgm(trackId, targetGainDb, fadeSeconds, BgmTransitionMode.Crossfade, gapSeconds: 0f, fadeOutSeconds: null);

    /// <summary>
    ///     按指定过渡模式切换背景音乐（支持等功率交叉淡入或淡出-静默留白-淡入三拍式过渡）。
    /// </summary>
    /// <param name="trackId">目标音轨标识键；为空或未注册时淡出至静音。</param>
    /// <param name="targetGainDb">目标音轨稳态分贝增益（dB）。</param>
    /// <param name="fadeSeconds">淡入或交叉淡变时长（秒）。</param>
    /// <param name="mode">背景音乐切换模式。</param>
    /// <param name="gapSeconds">三拍式过渡的静默留白时长（秒）。</param>
    /// <param name="fadeOutSeconds">三拍式过渡的旧曲淡出时长（秒）；为空时使用默认停止淡出时长。</param>
    public void SetBgm(
        string? trackId,
        float targetGainDb,
        float? fadeSeconds,
        BgmTransitionMode mode,
        float gapSeconds = 0f,
        float? fadeOutSeconds = null)
    {
        var effectiveTrack = !string.IsNullOrWhiteSpace(trackId) && _bgmBank.ContainsKey(trackId)
            ? trackId
            : null;
        _crossfader?.RequestTrack(effectiveTrack, targetGainDb, fadeSeconds, mode, gapSeconds, fadeOutSeconds);
    }

    /// <summary>
    ///     平滑切换背景环境音铺底；传入 <see langword="null" /> 或未注册音轨将淡出至静音。
    /// </summary>
    /// <param name="trackId">目标环境音轨标识键。</param>
    /// <param name="targetGainDb">目标稳态分贝增益（dB）。</param>
    public void SetAmbient(string? trackId, float targetGainDb = 0f)
    {
        var effectiveTrack = !string.IsNullOrWhiteSpace(trackId) && _ambientBank.ContainsKey(trackId)
            ? trackId
            : null;
        _ambientFader?.SetTrack(effectiveTrack, targetGainDb);
    }

    /// <summary>
    ///     停止全部播放器并释放音频流引用，供宿主在优雅关闭前调用。
    /// </summary>
    public virtual void Shutdown()
    {
        _activeVoiceFades.Clear();
        _telemetry.Reset();
        _crossfader?.Reset();
        _ambientFader?.Reset();
        _voicePool?.Reset();
        _spatial2DVoicePool?.Reset();

        foreach (var player in _sfxPool)
        {
            if (!GodotObject.IsInstanceValid(player))
            {
                continue;
            }

            player.Stop();
            player.Stream = null;
        }

        foreach (var spatialPlayer in _spatial2DPool)
        {
            if (!GodotObject.IsInstanceValid(spatialPlayer))
            {
                continue;
            }

            spatialPlayer.Stop();
            spatialPlayer.Stream = null;
        }

        Array.Clear(_spatial2DChannelGroups);

        _sfxBank.Clear();
        _sfxVariants.Clear();
        _bgmBank.Clear();
        _ambientBank.Clear();
        _catalog.ResetSelectionState();
    }

    private bool TryResolveStream(string cueId, [NotNullWhen(true)] out AudioStream? stream)
    {
        if (_sfxVariants.TryGetValue(cueId, out var variants) && variants.Length > 0)
        {
            var idx = _catalog.SelectNextVariantIndex(cueId, variants.Length);
            stream = variants[idx];
            return true;
        }

        return _sfxBank.TryGetValue(cueId, out stream);
    }

    /// <inheritdoc />
    void IAudioMusicVoiceSink.StartVoice(int slot, string trackId, float initialVolumeDb)
    {
        if (slot < 0 || slot >= _musicPlayers.Length || !_bgmBank.TryGetValue(trackId, out var stream))
        {
            return;
        }

        var player = _musicPlayers[slot];
        if (!GodotObject.IsInstanceValid(player))
        {
            return;
        }

        player.Stream = stream;
        player.VolumeDb = initialVolumeDb;
        if (!IsPlaybackSuppressed)
        {
            player.Play();
        }
    }

    /// <inheritdoc />
    void IAudioMusicVoiceSink.SetVoiceVolumeDb(int slot, float volumeDb)
    {
        if (slot >= 0 && slot < _musicPlayers.Length && GodotObject.IsInstanceValid(_musicPlayers[slot]))
        {
            _musicPlayers[slot].VolumeDb = volumeDb;
        }
    }

    /// <inheritdoc />
    void IAudioMusicVoiceSink.StopVoice(int slot)
    {
        if (slot < 0 || slot >= _musicPlayers.Length || !GodotObject.IsInstanceValid(_musicPlayers[slot]))
        {
            return;
        }

        var player = _musicPlayers[slot];
        player.Stop();
        player.Stream = null;
        player.VolumeDb = _options.SilentDb;
    }

    /// <inheritdoc />
    void IAudioAmbientVoiceSink.StartAmbient(string trackId, float initialVolumeDb)
    {
        if (_ambientPlayer is null || !GodotObject.IsInstanceValid(_ambientPlayer) ||
            !_ambientBank.TryGetValue(trackId, out var stream))
        {
            return;
        }

        _ambientPlayer.Stream = stream;
        _ambientPlayer.VolumeDb = initialVolumeDb;
        if (!IsPlaybackSuppressed)
        {
            _ambientPlayer.Play();
        }
    }

    /// <inheritdoc />
    void IAudioAmbientVoiceSink.SetAmbientVolumeDb(float volumeDb)
    {
        if (_ambientPlayer is not null && GodotObject.IsInstanceValid(_ambientPlayer))
        {
            _ambientPlayer.VolumeDb = volumeDb;
        }
    }

    /// <inheritdoc />
    void IAudioAmbientVoiceSink.StopAmbient()
    {
        if (_ambientPlayer is null || !GodotObject.IsInstanceValid(_ambientPlayer))
        {
            return;
        }

        _ambientPlayer.Stop();
        _ambientPlayer.Stream = null;
        _ambientPlayer.VolumeDb = _options.SilentDb;
    }

    /// <summary>
    ///     子类可扩展钩子：在基础声道池创建完成后注册游戏专属音效库或配置总线效果。
    /// </summary>
    protected virtual void OnAudioReady()
    {
    }

    /// <summary>
    ///     子类可扩展钩子：在单条音效开始于池化播放器上播放后触发，可用于应用自定义立体声声像或空间总线路由。
    /// </summary>
    /// <param name="player">当前分配的 Godot 音频播放器节点。</param>
    /// <param name="request">夹取 <see cref="AudioCuePlayRequest.Pan" /> 后的本次播放请求。</param>
    protected virtual void OnVoiceDispatched(AudioStreamPlayer player, AudioCuePlayRequest request)
    {
    }

    /// <summary>
    ///     子类可扩展钩子：在基础 BGM 与环境音混音更新后执行自定义动态混音逻辑（例如战斗紧张度 EQ）。
    /// </summary>
    /// <param name="delta">当前帧增量时间（秒）。</param>
    protected virtual void OnAudioProcess(double delta)
    {
    }

    /// <summary>
    ///     将首选总线名称解析为当前 Godot 音频布局中存在的总线，不存在时回退至主总线。
    /// </summary>
    /// <param name="preferredBus">首选总线名称。</param>
    /// <returns>解析后的可用总线名称。</returns>
    protected string ResolveBus(string preferredBus)
    {
        return !string.IsNullOrWhiteSpace(preferredBus) &&
               AudioServer.GetBusIndex(GetOrCreateBusStringName(preferredBus)) >= 0
            ? preferredBus
            : _options.MasterBusName;
    }

    private StringName ResolveBusName(string preferredBus)
    {
        if (!string.IsNullOrWhiteSpace(preferredBus))
        {
            var candidate = GetOrCreateBusStringName(preferredBus);
            if (AudioServer.GetBusIndex(candidate) >= 0)
            {
                return candidate;
            }
        }

        return GetOrCreateBusStringName(_options.MasterBusName);
    }

    private StringName GetOrCreateBusStringName(string busName)
    {
        if (_busNameCache.TryGetValue(busName, out var cached))
        {
            return cached;
        }

        var created = new StringName(busName);
        if (_busNameCache.Count < MaxCachedBusNames)
        {
            _busNameCache[busName] = created;
        }

        return created;
    }

    private void InitializePools()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        var masterIdx = AudioServer.GetBusIndex(GetOrCreateBusStringName(_options.MasterBusName));
        if (masterIdx >= 0)
        {
            IsMuted = AudioServer.IsBusMute(masterIdx);
        }

        _voicePool = new AudioVoicePool(
            _options.VoiceGroups,
            Time.GetTicksMsec,
            index => GodotObject.IsInstanceValid(_sfxPool[index]) && _sfxPool[index].Playing,
            _options.PitchRngSeed);

        _sfxPool = new AudioStreamPlayer[_voicePool.TotalChannels];
        for (var i = 0; i < _sfxPool.Length; i++)
        {
            var player = new AudioStreamPlayer
            {
                Name = string.Create(CultureInfo.InvariantCulture, $"SfxVoice_{i}"),
                Bus = ResolveBusName(_voicePool.GetChannelDefaultBus(i)),
            };
            AddChild(player);
            _sfxPool[i] = player;
        }

        var musicBus = ResolveBusName(_options.MusicBusName);
        _musicPlayers = new AudioStreamPlayer[2];
        for (var i = 0; i < _musicPlayers.Length; i++)
        {
            var player = new AudioStreamPlayer
            {
                Name = string.Create(CultureInfo.InvariantCulture, $"BgmVoice_{i}"),
                Bus = musicBus,
                VolumeDb = _options.SilentDb,
            };
            AddChild(player);
            _musicPlayers[i] = player;
        }

        _crossfader = new AudioDualVoiceCrossfader(
            this,
            _options.SilentDb,
            _options.DefaultCrossfadeSeconds,
            _options.DefaultStopFadeSeconds);

        if (_options.EnableAmbientChannel)
        {
            InitializeAmbientChannel();
        }

        if (_options.EnableSpatial2DPool)
        {
            InitializeSpatial2DPool();
        }
    }

    private void InitializeSpatial2DPool()
    {
        var size = Math.Max(1, _options.Spatial2DPoolSize);
        var bus = ResolveBus(_options.Spatial2DBusName);
        var busName = ResolveBusName(_options.Spatial2DBusName);
        var maxDist = float.IsFinite(_options.Spatial2DMaxDistance) && _options.Spatial2DMaxDistance > 0f
            ? _options.Spatial2DMaxDistance
            : 2000f;
        var panStrength = float.IsFinite(_options.Spatial2DPanningStrength) && _options.Spatial2DPanningStrength >= 0f
            ? _options.Spatial2DPanningStrength
            : 1f;

        _spatial2DPool = new AudioStreamPlayer2D[size];
        _spatial2DChannelGroups = new string?[size];
        for (var i = 0; i < size; i++)
        {
            var player = new AudioStreamPlayer2D
            {
                Name = string.Create(CultureInfo.InvariantCulture, $"SfxSpatial2D_{i}"),
                Bus = busName,
                MaxDistance = maxDist,
                Attenuation = 0f,
                PanningStrength = panStrength,
            };
            AddChild(player);
            _spatial2DPool[i] = player;
        }

        _spatial2DVoicePool = new AudioVoicePool(
            [new AudioVoiceGroupConfig(Spatial2DVoiceGroupName, size, bus)],
            Time.GetTicksMsec,
            index => GodotObject.IsInstanceValid(_spatial2DPool[index]) && _spatial2DPool[index].Playing,
            _options.PitchRngSeed);
    }

    private void InitializeAmbientChannel()
    {
        _ambientPlayer = new AudioStreamPlayer
        {
            Name = "AmbientVoice",
            Bus = ResolveBusName(_options.AmbientBusName),
            VolumeDb = _options.SilentDb,
        };
        AddChild(_ambientPlayer);
        _ambientFader = new AudioAmbientFader(
            this,
            _options.SilentDb,
            _options.AmbientFadeOutRate,
            _options.AmbientFadeInRate);
    }

    private int CountActiveSfxVoices()
    {
        var active = 0;
        for (var i = 0; i < _sfxPool.Length; i++)
        {
            if (GodotObject.IsInstanceValid(_sfxPool[i]) && _sfxPool[i].Playing)
            {
                active++;
            }
        }

        for (var i = 0; i < _spatial2DPool.Length; i++)
        {
            if (GodotObject.IsInstanceValid(_spatial2DPool[i]) && _spatial2DPool[i].Playing)
            {
                active++;
            }
        }

        return active;
    }

    private void CancelVoiceFadeForChannel(int channel, bool isSpatial2D = false)
    {
        for (var i = _activeVoiceFades.Count - 1; i >= 0; i--)
        {
            if (_activeVoiceFades[i].Channel == channel && _activeVoiceFades[i].IsSpatial2D == isSpatial2D)
            {
                _activeVoiceFades.RemoveAt(i);
            }
        }
    }

    private void UpdateVoiceFades(float dt)
    {
        if (_activeVoiceFades.Count == 0 || !float.IsFinite(dt) || dt <= 0f)
        {
            return;
        }

        for (var i = _activeVoiceFades.Count - 1; i >= 0; i--)
        {
            var entry = _activeVoiceFades[i];
            if (entry.IsSpatial2D)
            {
                UpdateSpatial2DVoiceFade(i, entry, dt);
            }
            else
            {
                UpdateStandardVoiceFade(i, entry, dt);
            }
        }
    }

    private void UpdateStandardVoiceFade(int index, VoiceFadeEntry entry, float dt)
    {
        if ((uint)entry.Channel >= (uint)_sfxPool.Length ||
            !GodotObject.IsInstanceValid(_sfxPool[entry.Channel]) ||
            !_sfxPool[entry.Channel].Playing)
        {
            _activeVoiceFades.RemoveAt(index);
            return;
        }

        var elapsed = entry.Elapsed + dt;
        var t = Math.Clamp(elapsed / entry.Duration, 0f, 1f);
        var player = _sfxPool[entry.Channel];
        if (t >= 1f)
        {
            player.Stop();
            player.VolumeDb = entry.StartDb;
            _activeVoiceFades.RemoveAt(index);
        }
        else
        {
            player.VolumeDb = Mathf.Lerp(entry.StartDb, _options.SilentDb, t);
            _activeVoiceFades[index] = entry with
            {
                Elapsed = elapsed,
            };
        }
    }

    private void UpdateSpatial2DVoiceFade(int index, VoiceFadeEntry entry, float dt)
    {
        if ((uint)entry.Channel >= (uint)_spatial2DPool.Length ||
            !GodotObject.IsInstanceValid(_spatial2DPool[entry.Channel]) ||
            !_spatial2DPool[entry.Channel].Playing)
        {
            _activeVoiceFades.RemoveAt(index);
            return;
        }

        var elapsed = entry.Elapsed + dt;
        var t = Math.Clamp(elapsed / entry.Duration, 0f, 1f);
        var player = _spatial2DPool[entry.Channel];
        if (t >= 1f)
        {
            player.Stop();
            player.VolumeDb = entry.StartDb;
            _activeVoiceFades.RemoveAt(index);
        }
        else
        {
            player.VolumeDb = Mathf.Lerp(entry.StartDb, _options.SilentDb, t);
            _activeVoiceFades[index] = entry with
            {
                Elapsed = elapsed,
            };
        }
    }

    private void DispatchSfxVoice(
        int channel,
        AudioStream stream,
        AudioCuePlayRequest request,
        float effectiveGainDb,
        float pitchScale,
        float pan)
    {
        var player = _sfxPool[channel];
        if (!GodotObject.IsInstanceValid(player))
        {
            return;
        }

        if (player.Playing)
        {
            player.Stop();
        }

        var preferredBus = string.IsNullOrWhiteSpace(request.BusOverride)
            ? _voicePool!.GetChannelDefaultBus(channel)
            : request.BusOverride;
        player.Stream = stream;
        player.Bus = ResolveBusName(preferredBus);
        player.VolumeDb = effectiveGainDb;
        player.PitchScale = pitchScale;
        player.Play();
        OnVoiceDispatched(player, request with
        {
            Pan = pan,
        });
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct VoiceFadeEntry(int Channel, float StartDb, float Duration, float Elapsed, bool IsSpatial2D);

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
