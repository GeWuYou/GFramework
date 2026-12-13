// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace GFramework.Godot.Audio;

/// <summary>
///     Godot 运行期全局音频服务节点：提供按组隔离的 SFX 声道池（含限流、优先级抢占、确定性音高抖动）、
///     双声道等功率 BGM 交叉淡入淡出、可选环境音铺底、全局主总线静音与无头/冒烟抑制模式。
/// </summary>
/// <param name="options">音频声道组与淡入淡出配置。</param>
/// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree, AudioServer, and AudioStreamPlayer runtime.")]
public partial class GodotAudioService(GodotAudioServiceOptions options) : Node, IAudioMusicVoiceSink, IAudioAmbientVoiceSink
{
    private readonly Dictionary<string, AudioStream> _sfxBank = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AudioStream> _bgmBank = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AudioStream> _ambientBank = new(StringComparer.Ordinal);
    private GodotAudioServiceOptions _options = options ?? throw new ArgumentNullException(nameof(options));
    private AudioStreamPlayer[] _sfxPool = [];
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
        InitializePools();
        OnAudioReady();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        var dt = (float)delta;
        _crossfader?.Update(dt);
        _ambientFader?.Update(dt);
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
    ///     向音效库注册一条已加载或程序化生成的音效流。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="stream">音频流实例。</param>
    public void RegisterSfx(string cueId, AudioStream stream)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cueId);
        ArgumentNullException.ThrowIfNull(stream);
        _sfxBank[cueId] = stream;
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
    public bool HasSfx(string cueId) => !string.IsNullOrEmpty(cueId) && _sfxBank.ContainsKey(cueId);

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
        var masterIdx = AudioServer.GetBusIndex(_options.MasterBusName);
        if (masterIdx >= 0)
        {
            AudioServer.SetBusMute(masterIdx, muted);
        }

        MuteChanged?.Invoke(this, new AudioMuteChangedEventArgs(muted));
    }

    /// <summary>
    ///     通过完整请求对象在对应声道组中播放一条已注册音效。
    /// </summary>
    /// <param name="request">音效播放请求参数。</param>
    /// <returns>通过限流与声道分配时返回 <see langword="true" />；未注册、被限流或被高优先级占满时返回 <see langword="false" />。</returns>
    public bool PlaySfx(AudioCuePlayRequest request)
    {
        if (_voicePool is null || string.IsNullOrEmpty(request.CueId) || !_sfxBank.TryGetValue(request.CueId, out var stream))
        {
            return false;
        }

        if (!_voicePool.TryAcquireChannel(request, out var channel, out var pitchScale, out var gainDbOffset))
        {
            return false;
        }

        var baseGainDb = float.IsFinite(request.GainDb) ? request.GainDb : 0f;
        var effectiveGainDb = baseGainDb + gainDbOffset;

        var suppressed = IsPlaybackSuppressed || IsMuted;
        if (!suppressed)
        {
            var player = _sfxPool[channel];
            if (GodotObject.IsInstanceValid(player))
            {
                if (player.Playing)
                {
                    player.Stop();
                }

                var preferredBus = string.IsNullOrWhiteSpace(request.BusOverride)
                    ? _voicePool.GetChannelDefaultBus(channel)
                    : request.BusOverride;
                player.Stream = stream;
                player.Bus = ResolveBus(preferredBus);
                player.VolumeDb = effectiveGainDb;
                player.PitchScale = pitchScale;
                player.Play();
            }
        }

        AdmittedCueCount++;
        CueAdmitted?.Invoke(this, new AudioCueAdmittedEventArgs(
            request.CueId,
            request.VoiceGroup,
            channel,
            effectiveGainDb,
            pitchScale,
            suppressed));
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

    /// <summary>
    ///     平滑交叉淡入淡出切换到目标背景音乐；传入 <see langword="null" /> 或未注册音轨将淡出至静音。
    /// </summary>
    /// <param name="trackId">目标音轨标识键。</param>
    /// <param name="targetGainDb">目标音轨稳态分贝增益（dB）。</param>
    /// <param name="fadeSeconds">可选自定义过渡时长（秒）。</param>
    public void SetBgm(string? trackId, float targetGainDb = 0f, float? fadeSeconds = null)
    {
        var effectiveTrack = !string.IsNullOrWhiteSpace(trackId) && _bgmBank.ContainsKey(trackId)
            ? trackId
            : null;
        _crossfader?.RequestTrack(effectiveTrack, targetGainDb, fadeSeconds);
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
        _crossfader?.Reset();
        _ambientFader?.Reset();
        _voicePool?.Reset();

        foreach (var player in _sfxPool)
        {
            if (!GodotObject.IsInstanceValid(player))
            {
                continue;
            }

            player.Stop();
            player.Stream = null;
        }

        _sfxBank.Clear();
        _bgmBank.Clear();
        _ambientBank.Clear();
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
        return !string.IsNullOrWhiteSpace(preferredBus) && AudioServer.GetBusIndex(preferredBus) >= 0
            ? preferredBus
            : _options.MasterBusName;
    }

    private void InitializePools()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        var masterIdx = AudioServer.GetBusIndex(_options.MasterBusName);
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
                Bus = ResolveBus(_voicePool.GetChannelDefaultBus(i)),
            };
            AddChild(player);
            _sfxPool[i] = player;
        }

        var musicBus = ResolveBus(_options.MusicBusName);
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
    }

    private void InitializeAmbientChannel()
    {
        _ambientPlayer = new AudioStreamPlayer
        {
            Name = "AmbientVoice",
            Bus = ResolveBus(_options.AmbientBusName),
            VolumeDb = _options.SilentDb,
        };
        AddChild(_ambientPlayer);
        _ambientFader = new AudioAmbientFader(
            this,
            _options.SilentDb,
            _options.AmbientFadeOutRate,
            _options.AmbientFadeInRate);
    }

    private static void EnableLoopIfSupported(AudioStream stream)
    {
        if (stream is AudioStreamOggVorbis ogg)
        {
            ogg.Loop = true;
        }
        else if (stream is AudioStreamWav wav && wav.LoopMode == AudioStreamWav.LoopModeEnum.Disabled)
        {
            wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        }
    }
}
