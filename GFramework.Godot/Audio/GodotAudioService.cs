// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using GFramework.Game.Abstractions.Audio;

namespace GFramework.Godot.Audio;

/// <summary>
///     Godot 运行期全局音频服务节点：提供按组隔离的 SFX 声道池（含限流、优先级抢占、统一立体声声像与确定性音高抖动/偏移）、
///     清单驱动的多变体音效与 BGM/环境音库、双声道等功率 BGM 交叉淡入淡出、可选环境音铺底、全局主总线静音与无头/冒烟抑制模式。
/// </summary>
/// <param name="options">音频声道组与淡入淡出配置。</param>
/// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree, AudioServer, and AudioStreamPlayer runtime.")]
public partial class GodotAudioService(GodotAudioServiceOptions options) : Node, IAudioCuePlayer, IAudioMusicVoiceSink, IAudioAmbientVoiceSink
{
    private const string Spatial2DVoiceGroupName = "spatial2d";
    private const int MaxCachedBusNames = 64;
    private const float PanDeadzone = 0.001f;
    private const float DefaultVirtualPanSpanPixels = 960f;
    private const float MaxUnscaledProcessDeltaSeconds = 0.25f;

    private readonly Dictionary<string, AudioStream> _sfxBank = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AudioStream[]> _sfxVariants = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AudioStream> _bgmBank = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AudioStream> _ambientBank = new(StringComparer.Ordinal);
    private readonly Dictionary<string, StringName> _busNameCache = new(StringComparer.Ordinal);
    private readonly AudioCueCatalog _catalog = new();
    private readonly AudioPlaybackTelemetry _telemetry = new();
    private readonly AudioVoiceFadeTracker _voiceFadeTracker = new();
    private readonly AudioBusEffectsLifecycleRegistry _busEffectsRegistry = new();
    private readonly AudioCueFrameDeduplicator _frameDeduplicator = new();
    private readonly AudioPlaybackHistoryBuffer _playbackHistory = new(options?.PlaybackHistoryCapacity ?? 0);
    private readonly Dictionary<string, AudioStreamPlayer> _namedAmbientPlayers = new(StringComparer.Ordinal);
    private readonly HashSet<AudioStreamPlayer> _suspendedPlayers = [];
    private readonly HashSet<AudioStreamPlayer2D> _suspendedSpatialPlayers = [];
    private GodotAudioServiceOptions _options = options ?? throw new ArgumentNullException(nameof(options));
    private AudioStreamPlayer[] _sfxPool = [];
    private AudioStreamPlayer2D?[] _spatial2DPool = [];
    private string?[] _spatial2DChannelGroups = [];
    private AudioStreamPlayer[] _musicPlayers = [];
    private AudioStreamPlayer? _ambientPlayer;
    private AudioVoicePool? _voicePool;
    private AudioDualVoiceCrossfader? _crossfader;
    private AudioAmbientFader? _ambientFader;
    private AudioAmbientChannelManager? _namedAmbientChannels;
    private float _livenessWatchdogElapsed;
    private long _lastProcessTimestamp;
    private bool _isMuted;
    private bool _lastNotifiedMuted;
    private bool _hasExplicitMuteRequest;
    private bool _warnedDisabledSpatialPan;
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
    ///     获取当前是否处于窗口失焦/挂起暂停状态（通过 <see cref="SetPlaybackSuspended" /> 切换全部活跃播放器的 <c>StreamPaused</c>）。
    /// </summary>
    public bool IsPlaybackSuspended
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取底层环境音铺底播放器实例（供派生子类进行频谱探测、自定义总线或混音钩子扩展）。
    /// </summary>
    protected AudioStreamPlayer? AmbientPlayer => _ambientPlayer;

    /// <summary>
    ///     获取底层双声道背景音乐播放器只读列表（供派生子类同步播放进度、状态或自定义混音）。
    /// </summary>
    protected IReadOnlyList<AudioStreamPlayer> BgmPlayers => _musicPlayers;

    /// <summary>
    ///     获取当前主总线是否处于静音状态；节点初始化完成后实时对齐 <see cref="AudioServer.IsBusMute" />，
    ///     避免外部设置应用器直接修改主总线静音状态后读取到过期缓存。
    /// </summary>
    public bool IsMuted
    {
        get
        {
            if (!_initialized)
            {
                return _isMuted;
            }

            var masterIdx = AudioServer.GetBusIndex(GetOrCreateBusStringName(_options.MasterBusName));
            var hasLiveBus = masterIdx >= 0;
            var liveMuted = hasLiveBus && AudioServer.IsBusMute(masterIdx);
            // 仅返回实时主总线状态，绝不覆盖 _lastNotifiedMuted，避免在 _Process 之前读取 IsMuted 时吞掉 MuteChanged 事件。
            return ReadEffectiveMuteState(_isMuted, hasLiveBus, liveMuted);
        }
        private set => _isMuted = value;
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
    ///     获取可选有界音频播放历史环形缓冲区（仅在 <see cref="GodotAudioServiceOptions.PlaybackHistoryCapacity" /> 大于 0 时记录条目）。
    /// </summary>
    public AudioPlaybackHistoryBuffer PlaybackHistory => _playbackHistory;

    /// <summary>
    ///     获取单帧最大优先级音效去重器。
    /// </summary>
    public AudioCueFrameDeduplicator FrameDeduplicator => _frameDeduplicator;

    /// <summary>
    ///     获取当前已创建的命名环境音通道名称只读列表。
    /// </summary>
    public IReadOnlyList<string> NamedAmbientChannels => _namedAmbientChannels?.ChannelNames ?? [];

    /// <summary>
    ///     获取最近保留的有界音频播放历史记录副本；未启用历史缓冲时返回空数组。
    /// </summary>
    /// <returns>按时间升序排列的播放记录数组。</returns>
    public AudioPlaybackRecord[] GetRecentPlaybackRecords() => _playbackHistory.Snapshot();

    /// <summary>
    ///     获取最新请求的背景音乐音轨键。
    /// </summary>
    public string? RequestedBgm => _crossfader?.RequestedTrack;

    /// <summary>
    ///     获取最新请求的环境音轨键。
    /// </summary>
    public string? RequestedAmbient => _ambientFader?.RequestedTrack;

    /// <summary>
    ///     获取当前音频服务关联的音效清单目录（用于查询定义或注册多变体策略）。
    /// </summary>
    public AudioCueCatalog Catalog => _catalog;

    /// <summary>
    ///     当全局静音状态变化时触发。
    /// </summary>
    public event EventHandler<AudioMuteChangedEventArgs>? MuteChanged;

    /// <summary>
    ///     当某条音效请求通过限流与声道分配时触发（包括抑制播放模式）。
    /// </summary>
    public event EventHandler<AudioCueAdmittedEventArgs>? CueAdmitted;

    /// <summary>
    ///     当标准声道或 2D 空间声道完成底层播放器派发并开始播放时统一触发。
    /// </summary>
    public event EventHandler<AudioVoiceDispatchedEventArgs>? VoiceDispatched;

    /// <summary>
    ///     注册一个由当前音频服务托管生命周期的总线效果控制器；在 <see cref="Shutdown" /> 或 <see cref="_ExitTree" /> 时将自动安全释放。
    /// </summary>
    /// <param name="controller">待受生命周期托管的总线效果控制器。</param>
    /// <exception cref="ArgumentNullException"><paramref name="controller" /> 为空引用时抛出。</exception>
    public void RegisterBusEffectsController(GodotAudioBusEffectsController controller)
    {
        _ = _busEffectsRegistry.Register(controller);
    }

    /// <summary>
    ///     从当前音频服务的自动清理列表中注销指定总线效果控制器（不立即释放该控制器）。
    /// </summary>
    /// <param name="controller">待注销的总线效果控制器。</param>
    /// <returns>成功注销返回 <see langword="true" />。</returns>
    public bool UnregisterBusEffectsController(GodotAudioBusEffectsController? controller)
    {
        return _busEffectsRegistry.Unregister(controller);
    }

    /// <summary>
    ///     开启单帧最大优先级音效去重批处理作用域；在对应的 <see cref="EndFrame" /> 调用前，
    ///     同标识音效请求将按最高优先级（其次更高分贝增益）折叠为一条胜出请求。
    /// </summary>
    public void BeginFrame() => _frameDeduplicator.BeginFrame();

    /// <summary>
    ///     结束当前去重批处理作用域并在最外层关闭时按优先级降序冲刷派发所有去重后的胜出音效。
    /// </summary>
    /// <returns>本次冲刷提交调度的去重胜出条目数量。</returns>
    public int EndFrame()
    {
        return _frameDeduplicator.EndFrame(
            request => _ = PlaySfxImmediate(request),
            DispatchDeferredSpatialFrameCue);
    }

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
        _playbackHistory.Resize(_options.PlaybackHistoryCapacity);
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
        var nowTicks = Stopwatch.GetTimestamp();
        var dt = ComputeUnscaledDeltaSeconds(_lastProcessTimestamp, nowTicks, Stopwatch.Frequency, delta);
        _lastProcessTimestamp = nowTicks;
        SyncMuteStateFromAudioServer();

        if (!IsPlaybackSuspended)
        {
            _crossfader?.Update(dt);
            _ambientFader?.Update(dt);
            _namedAmbientChannels?.Update(dt);
            UpdateVoiceFades(dt);
            UpdateStreamLivenessWatchdog(dt);
        }

        OnAudioProcess(delta);
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        Shutdown();
    }

    /// <summary>
    ///     切换全局主总线静音状态。
    /// </summary>
    public void ToggleMute() => SetMuted(!IsMuted);

    /// <summary>
    ///     设置全局主总线静音状态并在变化时触发 <see cref="MuteChanged" />；
    ///     写入前先核对 <see cref="AudioServer.IsBusMute" /> 实时状态，确保外部修改主总线静音后仍可准确覆盖。
    /// </summary>
    /// <param name="muted">是否静音。</param>
    public void SetMuted(bool muted)
    {
        _hasExplicitMuteRequest = true;
        var masterIdx = _initialized
            ? AudioServer.GetBusIndex(GetOrCreateBusStringName(_options.MasterBusName))
            : -1;
        var hasLiveBus = masterIdx >= 0;
        var liveBusMuted = hasLiveBus && AudioServer.IsBusMute(masterIdx);
        var (shouldWriteBus, shouldRaiseEvent) = EvaluateSetMutedTransition(_lastNotifiedMuted, hasLiveBus, liveBusMuted, muted);
        _isMuted = muted;
        if (!shouldWriteBus && !shouldRaiseEvent)
        {
            return;
        }

        if (shouldWriteBus)
        {
            AudioServer.SetBusMute(masterIdx, muted);
        }

        if (shouldRaiseEvent)
        {
            _lastNotifiedMuted = muted;
            MuteChanged?.Invoke(this, new AudioMuteChangedEventArgs(muted));
        }
    }

    /// <summary>
    ///     切换全部池化音频播放器的 <see cref="AudioStreamPlayer.StreamPaused" /> 挂起状态（适用于应用失焦/后台挂起与恢复），
    ///     保留音轨播放位置与淡入淡出状态机而不强制停止音频流。
    /// </summary>
    /// <param name="suspended">为 <see langword="true" /> 时挂起播放，为 <see langword="false" /> 时恢复播放。</param>
    public void SetPlaybackSuspended(bool suspended)
    {
        if (IsPlaybackSuspended == suspended)
        {
            return;
        }

        IsPlaybackSuspended = suspended;
        if (suspended)
        {
            SuspendActivePlayers(_musicPlayers);
            SuspendActivePlayers(_sfxPool);
            SuspendActiveSpatialPlayers(_spatial2DPool);
            if (_ambientPlayer is not null && GodotObject.IsInstanceValid(_ambientPlayer) &&
                _ambientPlayer.Playing && !_ambientPlayer.StreamPaused)
            {
                _ambientPlayer.StreamPaused = true;
                _suspendedPlayers.Add(_ambientPlayer);
            }

            foreach (var player in _namedAmbientPlayers.Values)
            {
                if (GodotObject.IsInstanceValid(player) && player.Playing && !player.StreamPaused)
                {
                    player.StreamPaused = true;
                    _suspendedPlayers.Add(player);
                }
            }
        }
        else
        {
            _lastProcessTimestamp = Stopwatch.GetTimestamp();
            ResumeSuspendedPlayers();
        }
    }

    /// <summary>
    ///     检查当前期望处于播放状态的背景音乐与环境音播放器；若因音频设备切换或驱动中断意外停止，
    ///     则在非抑制、非挂起且音轨配置为循环播放时自动拉起对应音频流。
    /// </summary>
    public void EnsureActiveStreamsAlive()
    {
        var hasRequestedBgm = _crossfader is not null && !string.IsNullOrWhiteSpace(_crossfader.RequestedTrack);
        for (var i = 0; i < _musicPlayers.Length; i++)
        {
            var player = _musicPlayers[i];
            if (!GodotObject.IsInstanceValid(player))
            {
                continue;
            }

            if (ShouldReviveStream(
                    hasRequestedBgm,
                    player.Stream is not null,
                    player.Playing,
                    player.StreamPaused,
                    IsPlaybackSuppressed,
                    IsPlaybackSuspended,
                    player.VolumeDb,
                    _options.SilentDb,
                    IsStreamLooping(player.Stream)))
            {
                player.Play();
            }
        }

        var hasRequestedAmbient = _ambientFader is not null && !string.IsNullOrWhiteSpace(_ambientFader.RequestedTrack);
        if (_ambientPlayer is not null &&
            GodotObject.IsInstanceValid(_ambientPlayer) &&
            ShouldReviveStream(
                hasRequestedAmbient,
                _ambientPlayer.Stream is not null,
                _ambientPlayer.Playing,
                _ambientPlayer.StreamPaused,
                IsPlaybackSuppressed,
                IsPlaybackSuspended,
                _ambientPlayer.VolumeDb,
                _options.SilentDb,
                IsStreamLooping(_ambientPlayer.Stream)))
        {
            _ambientPlayer.Play();
        }

        ReviveNamedAmbientChannels();
    }

    private void ReviveNamedAmbientChannels()
    {
        if (_namedAmbientChannels is null || _namedAmbientPlayers.Count == 0)
        {
            return;
        }

        foreach (var pair in _namedAmbientPlayers)
        {
            var player = pair.Value;
            if (!GodotObject.IsInstanceValid(player))
            {
                continue;
            }

            var hasRequested = !string.IsNullOrWhiteSpace(_namedAmbientChannels.GetRequestedTrack(pair.Key));
            if (ShouldReviveStream(
                    hasRequested,
                    player.Stream is not null,
                    player.Playing,
                    player.StreamPaused,
                    IsPlaybackSuppressed,
                    IsPlaybackSuspended,
                    player.VolumeDb,
                    _options.SilentDb,
                    IsStreamLooping(player.Stream)))
            {
                player.Play();
            }
        }
    }

    /// <summary>
    ///     判断单个音轨播放器是否应被保活看门狗重新拉起（纯托管静态判定方法，便于单元测试）。
    /// </summary>
    /// <param name="hasRequestedTrack">状态机当前是否存在期望播放的音轨。</param>
    /// <param name="hasStream">播放器当前是否已绑定有效音频流。</param>
    /// <param name="isPlaying">播放器当前是否处于播放中。</param>
    /// <param name="isStreamPaused">播放器当前是否处于主动暂停态。</param>
    /// <param name="isSuppressed">全局是否处于抑制播放模式。</param>
    /// <param name="isSuspended">全局是否处于失焦挂起模式。</param>
    /// <param name="volumeDb">播放器当前音量分贝。</param>
    /// <param name="silentDb">静音底噪分贝阈值。</param>
    /// <param name="isLooping">当前绑定的音频流是否配置为循环播放（非循环音轨自然结束后不应被重新拉起）。</param>
    /// <returns>应当重新拉起播放返回 <see langword="true" />。</returns>
    internal static bool ShouldReviveStream(
        bool hasRequestedTrack,
        bool hasStream,
        bool isPlaying,
        bool isStreamPaused,
        bool isSuppressed,
        bool isSuspended,
        float volumeDb,
        float silentDb,
        bool isLooping = true)
    {
        return hasRequestedTrack &&
               hasStream &&
               isLooping &&
               !isPlaying &&
               !isStreamPaused &&
               !isSuppressed &&
               !isSuspended &&
               float.IsFinite(volumeDb) &&
               volumeDb > silentDb + 0.5f;
    }

    /// <summary>
    ///     根据高精度计时器前后刻度计算不受 <c>Engine.TimeScale</c> 影响的音频更新增量（秒，纯托管静态计算），
    ///     确保时间暂停或慢动作期间 BGM 交叉淡变、环境音淡入淡出与声道淡出仍按真实时钟推进，同时限制卡顿尖峰。
    /// </summary>
    /// <param name="previousTicks">上一帧高精度计时器刻度（不大于 0 表示首帧或复位后首帧）。</param>
    /// <param name="currentTicks">当前帧高精度计时器刻度。</param>
    /// <param name="frequency">计时器频率（每秒刻度数）。</param>
    /// <param name="fallbackDeltaSeconds">首帧尚无上一帧刻度时的兜底帧时间（秒）。</param>
    /// <param name="maxDeltaSeconds">单帧最大夹取上限（秒，默认 <c>0.25f</c>）。</param>
    /// <returns>落于 <c>[0, maxDeltaSeconds]</c> 内的非缩放增量秒数。</returns>
    internal static float ComputeUnscaledDeltaSeconds(
        long previousTicks,
        long currentTicks,
        long frequency,
        double fallbackDeltaSeconds = 0d,
        float maxDeltaSeconds = MaxUnscaledProcessDeltaSeconds)
    {
        var safeCap = float.IsFinite(maxDeltaSeconds) && maxDeltaSeconds > 0f
            ? maxDeltaSeconds
            : MaxUnscaledProcessDeltaSeconds;
        if (previousTicks <= 0 || frequency <= 0)
        {
            if (double.IsFinite(fallbackDeltaSeconds) && fallbackDeltaSeconds > 0d)
            {
                return (float)Math.Min(fallbackDeltaSeconds, safeCap);
            }

            return 0f;
        }

        if (currentTicks <= previousTicks)
        {
            return 0f;
        }

        var elapsedSeconds = (double)(currentTicks - previousTicks) / frequency;
        return double.IsFinite(elapsedSeconds) && elapsedSeconds > 0d
            ? (float)Math.Min(elapsedSeconds, safeCap)
            : 0f;
    }

    /// <summary>
    ///     在 <see cref="InitializePools" /> 阶段解析初始静音状态（纯托管静态判定方法）：
    ///     若节点入树前已显式调用过 <see cref="SetMuted" />，保留调用方的启动静音请求并指示将其写回主总线；
    ///     否则继承主总线当前静音状态。
    /// </summary>
    /// <param name="hasExplicitMuteRequest">入树初始化前是否曾显式调用过 <see cref="SetMuted" />。</param>
    /// <param name="requestedMuted">启动前显式请求的目标静音状态。</param>
    /// <param name="liveBusMuted">主总线当前的实时静音状态。</param>
    /// <param name="shouldWriteBus">输出是否需要将解析后的静音状态写入 <see cref="AudioServer" />。</param>
    /// <returns>初始化后生效的静音状态。</returns>
    internal static bool ResolveInitialMuteState(
        bool hasExplicitMuteRequest,
        bool requestedMuted,
        bool liveBusMuted,
        out bool shouldWriteBus)
    {
        if (hasExplicitMuteRequest)
        {
            shouldWriteBus = liveBusMuted != requestedMuted;
            return requestedMuted;
        }

        shouldWriteBus = false;
        return liveBusMuted;
    }

    /// <summary>
    ///     读取当前有效静音状态而不修改已通知基线（纯托管静态判定方法）。
    /// </summary>
    /// <param name="cachedMuted">当前服务缓存的静音状态。</param>
    /// <param name="hasLiveBus">主总线索引是否有效。</param>
    /// <param name="liveBusMuted">主总线当前的实时静音状态。</param>
    /// <returns>主总线有效时返回实时状态，否则返回缓存状态。</returns>
    internal static bool ReadEffectiveMuteState(bool cachedMuted, bool hasLiveBus, bool liveBusMuted) =>
        hasLiveBus ? liveBusMuted : cachedMuted;

    /// <summary>
    ///     将缓存静音状态与上次已广播基线对齐至 <see cref="AudioServer" /> 实时主总线静音状态（纯托管静态判定方法）。
    ///     由于属性读取不会改写 <paramref name="lastNotifiedMuted" />，外部修改主总线后即使先读取了 <see cref="IsMuted" />，
    ///     本方法仍能准确识别状态变更并触发 <see cref="MuteChanged" />。
    /// </summary>
    /// <param name="lastNotifiedMuted">最近一次对外广播（或初始化基线）的静音状态引用。</param>
    /// <param name="cachedMuted">服务内部缓存的静音状态引用。</param>
    /// <param name="hasLiveBus">主总线索引是否有效。</param>
    /// <param name="liveBusMuted">主总线当前的实时静音状态。</param>
    /// <returns>实时状态偏离上次已广播基线、应当触发 <see cref="MuteChanged" /> 时返回 <see langword="true" />。</returns>
    internal static bool ReconcileExternalMuteState(
        ref bool lastNotifiedMuted,
        ref bool cachedMuted,
        bool hasLiveBus,
        bool liveBusMuted)
    {
        if (!hasLiveBus)
        {
            return false;
        }

        cachedMuted = liveBusMuted;
        if (lastNotifiedMuted == liveBusMuted)
        {
            return false;
        }

        lastNotifiedMuted = liveBusMuted;
        return true;
    }

    /// <summary>
    ///     评估调用 <see cref="SetMuted" /> 时是否需要写入主总线并触发 <see cref="MuteChanged" /> 事件（纯托管静态判定方法），
    ///     防止外部直接操作 <see cref="AudioServer.SetBusMute" /> 后因缓存未变而错误跳过恢复或静音写入。
    /// </summary>
    /// <param name="lastNotifiedMuted">服务最近一次对外广播的静音状态。</param>
    /// <param name="hasLiveBus">主总线索引是否有效。</param>
    /// <param name="liveBusMuted">主总线当前的实时静音状态。</param>
    /// <param name="targetMuted">调用方期望设置的目标静音状态。</param>
    /// <returns>是否应写入实时总线以及是否应触发静音变化事件。</returns>
    internal static (bool ShouldWriteBus, bool ShouldRaiseEvent) EvaluateSetMutedTransition(
        bool lastNotifiedMuted,
        bool hasLiveBus,
        bool liveBusMuted,
        bool targetMuted)
    {
        var effectiveCurrent = hasLiveBus ? liveBusMuted : lastNotifiedMuted;
        var shouldWriteBus = hasLiveBus && (liveBusMuted != targetMuted || lastNotifiedMuted != targetMuted);
        var shouldRaiseEvent = effectiveCurrent != targetMuted || lastNotifiedMuted != targetMuted;
        return (shouldWriteBus, shouldRaiseEvent);
    }

    /// <summary>
    ///     判断是否应发出“请求了非零声像但未启用 2D 空间池”的一次性诊断警告（纯托管静态判定方法）。
    /// </summary>
    /// <param name="pan">夹取至 <c>[-1, +1]</c> 的声像偏移。</param>
    /// <param name="enableSpatial2DPool">是否已启用 2D 空间/声像伴随池。</param>
    /// <param name="alreadyWarned">一次性警告去重标记引用。</param>
    /// <returns>首次命中未启用空间池的非零声像请求时返回 <see langword="true" /> 并将 <paramref name="alreadyWarned" /> 置为 <see langword="true" />。</returns>
    internal static bool ShouldWarnDisabledSpatialPan(float pan, bool enableSpatial2DPool, ref bool alreadyWarned) =>
        ShouldWarnDisabledSpatialPan(
            pan,
            enableSpatial2DPool ? Spatial2DPoolMode.Eager : Spatial2DPoolMode.Disabled,
            ref alreadyWarned);

    /// <summary>
    ///     判断是否应发出“请求了非零声像但 2D 空间池处于禁用模式”的一次性诊断警告（纯托管静态判定方法）。
    /// </summary>
    /// <param name="pan">夹取至 <c>[-1, +1]</c> 的声像偏移。</param>
    /// <param name="poolMode">当前 2D 空间池分配模式。</param>
    /// <param name="alreadyWarned">一次性警告去重标记引用。</param>
    /// <returns>首次命中禁用态非零声像请求时返回 <see langword="true" />。</returns>
    internal static bool ShouldWarnDisabledSpatialPan(float pan, Spatial2DPoolMode poolMode, ref bool alreadyWarned)
    {
        if (alreadyWarned || poolMode != Spatial2DPoolMode.Disabled || !float.IsFinite(pan) || MathF.Abs(pan) <= PanDeadzone)
        {
            return false;
        }

        alreadyWarned = true;
        return true;
    }

    private void SyncMuteStateFromAudioServer()
    {
        if (!_initialized)
        {
            return;
        }

        var masterIdx = AudioServer.GetBusIndex(GetOrCreateBusStringName(_options.MasterBusName));
        if (masterIdx < 0)
        {
            return;
        }

        if (ReconcileExternalMuteState(
                ref _lastNotifiedMuted,
                ref _isMuted,
                hasLiveBus: true,
                AudioServer.IsBusMute(masterIdx)))
        {
            MuteChanged?.Invoke(this, new AudioMuteChangedEventArgs(_lastNotifiedMuted));
        }
    }

    /// <summary>
    ///     判断给定声像值与 2D 空间池开关下是否应通过通道伴随 <see cref="AudioStreamPlayer2D" /> 渲染立体声声像（纯托管静态判定方法）。
    /// </summary>
    /// <param name="pan">夹取至 <c>[-1, +1]</c> 的声像偏移。</param>
    /// <param name="enableSpatial2DPool">是否启用了 2D 空间/声像伴随池。</param>
    /// <returns>应路由至 2D 空间声像播放器时返回 <see langword="true" />。</returns>
    internal static bool ShouldUseSpatialPanning(float pan, bool enableSpatial2DPool) =>
        ShouldUseSpatialPanning(pan, enableSpatial2DPool ? Spatial2DPoolMode.Eager : Spatial2DPoolMode.Disabled);

    /// <summary>
    ///     判断给定声像值与 2D 空间池模式下是否应通过通道伴随 <see cref="AudioStreamPlayer2D" /> 渲染立体声声像（纯托管静态判定方法）。
    /// </summary>
    /// <param name="pan">夹取至 <c>[-1, +1]</c> 的声像偏移。</param>
    /// <param name="poolMode">当前 2D 空间池分配模式。</param>
    /// <returns>应路由至 2D 空间声像播放器时返回 <see langword="true" />。</returns>
    internal static bool ShouldUseSpatialPanning(float pan, Spatial2DPoolMode poolMode) =>
        poolMode != Spatial2DPoolMode.Disabled && float.IsFinite(pan) && MathF.Abs(pan) > PanDeadzone;

    /// <summary>
    ///     判断是否应在服务初始化阶段急加载全部 2D 空间播放器节点（纯托管静态判定方法）。
    /// </summary>
    /// <param name="poolMode">2D 空间池分配模式。</param>
    /// <returns>仅在 <see cref="Spatial2DPoolMode.Eager" /> 时返回 <see langword="true" />。</returns>
    internal static bool ShouldAllocateSpatial2DEagerly(Spatial2DPoolMode poolMode) =>
        poolMode == Spatial2DPoolMode.Eager;

    /// <summary>
    ///     判断是否应在首次访问指定 2D 声道时按需懒创建 <see cref="AudioStreamPlayer2D" /> 节点（纯托管静态判定方法）。
    /// </summary>
    /// <param name="poolMode">2D 空间池分配模式。</param>
    /// <param name="hasExistingValidPlayer">该声道是否已持有有效播放器实例。</param>
    /// <returns>模式已启用且目标槽尚无有效播放器时返回 <see langword="true" />。</returns>
    internal static bool ShouldLazyCreateSpatial2DPlayer(Spatial2DPoolMode poolMode, bool hasExistingValidPlayer) =>
        poolMode != Spatial2DPoolMode.Disabled && !hasExistingValidPlayer;

    /// <summary>
    ///     将归一化立体声声像 <c>[-1, +1]</c> 映射为相对听者的水平像素偏移（纯托管静态计算，便于单元测试）。
    /// </summary>
    /// <param name="pan">归一化声像（<c>-1</c> 最左，<c>0</c> 居中，<c>+1</c> 最右）。</param>
    /// <param name="panSpanPixels">满声像对应的半宽跨度（像素，非正时回退至默认值）。</param>
    /// <returns>相对听者的水平偏移像素值。</returns>
    internal static float ComputePanOffsetX(float pan, float panSpanPixels = DefaultVirtualPanSpanPixels)
    {
        var safePan = float.IsFinite(pan) ? Math.Clamp(pan, -1f, 1f) : 0f;
        var safeSpan = float.IsFinite(panSpanPixels) && panSpanPixels > 0f ? panSpanPixels : DefaultVirtualPanSpanPixels;
        return safePan * safeSpan;
    }

    private static bool IsStreamLooping(AudioStream? stream)
    {
        return stream switch
        {
            AudioStreamOggVorbis ogg => ogg.Loop,
            AudioStreamWav wav => wav.LoopMode != AudioStreamWav.LoopModeEnum.Disabled,
            AudioStreamMP3 mp3 => mp3.Loop,
            AudioStreamGenerator => true,
            _ => false,
        };
    }

    private void UpdateStreamLivenessWatchdog(float dt)
    {
        var interval = _options.StreamLivenessWatchdogIntervalSeconds;
        if (!float.IsFinite(interval) || interval <= 0f || !float.IsFinite(dt) || dt <= 0f)
        {
            return;
        }

        _livenessWatchdogElapsed += dt;
        if (_livenessWatchdogElapsed >= interval)
        {
            _livenessWatchdogElapsed %= interval;
            EnsureActiveStreamsAlive();
        }
    }

    private void SuspendActivePlayers(AudioStreamPlayer[] players)
    {
        for (var i = 0; i < players.Length; i++)
        {
            var player = players[i];
            if (GodotObject.IsInstanceValid(player) && player.Playing && !player.StreamPaused)
            {
                player.StreamPaused = true;
                _suspendedPlayers.Add(player);
            }
        }
    }

    private void SuspendActiveSpatialPlayers(AudioStreamPlayer2D?[] players)
    {
        for (var i = 0; i < players.Length; i++)
        {
            var player = players[i];
            if (player is not null && GodotObject.IsInstanceValid(player) && player.Playing && !player.StreamPaused)
            {
                player.StreamPaused = true;
                _suspendedSpatialPlayers.Add(player);
            }
        }
    }

    private void ResumeSuspendedPlayers()
    {
        foreach (var player in _suspendedPlayers)
        {
            if (GodotObject.IsInstanceValid(player))
            {
                player.StreamPaused = false;
            }
        }

        _suspendedPlayers.Clear();

        foreach (var player in _suspendedSpatialPlayers)
        {
            if (GodotObject.IsInstanceValid(player))
            {
                player.StreamPaused = false;
            }
        }

        _suspendedSpatialPlayers.Clear();
    }

    private void ApplyInitialSuspensionState(AudioStreamPlayer player)
    {
        if (IsPlaybackSuspended)
        {
            player.StreamPaused = true;
            _suspendedPlayers.Add(player);
        }
        else
        {
            player.StreamPaused = false;
            _suspendedPlayers.Remove(player);
        }
    }

    private void ApplyInitialSuspensionState(AudioStreamPlayer2D player)
    {
        if (IsPlaybackSuspended)
        {
            player.StreamPaused = true;
            _suspendedSpatialPlayers.Add(player);
        }
        else
        {
            player.StreamPaused = false;
            _suspendedSpatialPlayers.Remove(player);
        }
    }

    /// <summary>
    ///     停止全部播放器并释放音频流引用，供宿主在优雅关闭前调用。
    /// </summary>
    public virtual void Shutdown()
    {
        IsPlaybackSuspended = false;
        _suspendedPlayers.Clear();
        _suspendedSpatialPlayers.Clear();
        _livenessWatchdogElapsed = 0f;
        _lastProcessTimestamp = 0;
        _hasExplicitMuteRequest = false;
        _warnedDisabledSpatialPan = false;
        _voiceFadeTracker.Clear();
        _frameDeduplicator.Reset();
        _playbackHistory.Clear();
        _ = _busEffectsRegistry.DisposeAll();
        _telemetry.Reset();
        _crossfader?.Reset();
        _ambientFader?.Reset();
        _namedAmbientChannels?.ResetAll();
        _voicePool?.Reset();

        StopAndClearPlayers(_sfxPool);
        StopAndClearPlayers(_musicPlayers);

        if (_ambientPlayer is not null && GodotObject.IsInstanceValid(_ambientPlayer))
        {
            _ambientPlayer.Stop();
            _ambientPlayer.StreamPaused = false;
            _ambientPlayer.Stream = null;
            _ambientPlayer.VolumeDb = _options.SilentDb;
        }

        StopAndClearNamedAmbientPlayers();
        StopAndClearSpatialPlayers();

        Array.Clear(_spatial2DChannelGroups);

        _sfxBank.Clear();
        _sfxVariants.Clear();
        _bgmBank.Clear();
        _ambientBank.Clear();
        _busNameCache.Clear();
        _previewLastPlayedMsec.Clear();
        _activePlaybackTag = null;
        _catalog.ResetSelectionState();
    }

    private static void StopAndClearPlayers(AudioStreamPlayer[] players)
    {
        foreach (var player in players)
        {
            if (!GodotObject.IsInstanceValid(player))
            {
                continue;
            }

            player.Stop();
            player.StreamPaused = false;
            player.Stream = null;
        }
    }

    private void InitializeMasterMuteState()
    {
        var masterIdx = AudioServer.GetBusIndex(GetOrCreateBusStringName(_options.MasterBusName));
        if (masterIdx < 0)
        {
            return;
        }

        var liveMuted = AudioServer.IsBusMute(masterIdx);
        var initialMuted = ResolveInitialMuteState(_hasExplicitMuteRequest, _isMuted, liveMuted, out var shouldWriteBus);
        _isMuted = initialMuted;
        _lastNotifiedMuted = initialMuted;
        if (shouldWriteBus)
        {
            AudioServer.SetBusMute(masterIdx, initialMuted);
        }
    }

    private void InitializePools()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        InitializeMasterMuteState();

        _voicePool = new AudioVoicePool(
            _options.VoiceGroups,
            Time.GetTicksMsec,
            IsUnifiedChannelPlaying,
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

        EnsureSpatial2DPoolSlots(_voicePool.TotalChannels);
        if (ShouldAllocateSpatial2DEagerly(_options.Spatial2DPoolMode))
        {
            InitializeSpatial2DPool(_voicePool.TotalChannels);
        }
    }

    private void StopAndClearNamedAmbientPlayers()
    {
        foreach (var player in _namedAmbientPlayers.Values)
        {
            if (!GodotObject.IsInstanceValid(player))
            {
                continue;
            }

            player.Stop();
            player.StreamPaused = false;
            player.Stream = null;
            player.VolumeDb = _options.SilentDb;
        }
    }

    private void StopAndClearSpatialPlayers()
    {
        foreach (var spatialPlayer in _spatial2DPool)
        {
            if (spatialPlayer is null || !GodotObject.IsInstanceValid(spatialPlayer))
            {
                continue;
            }

            spatialPlayer.Stop();
            spatialPlayer.StreamPaused = false;
            spatialPlayer.Stream = null;
        }
    }

    private bool IsUnifiedChannelPlaying(int channel)
    {
        var standardPlaying = (uint)channel < (uint)_sfxPool.Length &&
                              GodotObject.IsInstanceValid(_sfxPool[channel]) &&
                              _sfxPool[channel].Playing;
        if (standardPlaying)
        {
            return true;
        }

        return (uint)channel < (uint)_spatial2DPool.Length &&
               _spatial2DPool[channel] is { } spatialPlayer &&
               GodotObject.IsInstanceValid(spatialPlayer) &&
               spatialPlayer.Playing;
    }

    private void EnsureSpatial2DPoolSlots(int unifiedChannelCount)
    {
        if (_options.Spatial2DPoolMode == Spatial2DPoolMode.Disabled)
        {
            return;
        }

        var size = Math.Max(unifiedChannelCount, Math.Max(1, _options.Spatial2DPoolSize));
        if (_spatial2DPool.Length < size)
        {
            Array.Resize(ref _spatial2DPool, size);
            Array.Resize(ref _spatial2DChannelGroups, size);
        }
    }

    private void InitializeSpatial2DPool(int unifiedChannelCount)
    {
        EnsureSpatial2DPoolSlots(unifiedChannelCount);
        for (var i = 0; i < _spatial2DPool.Length; i++)
        {
            _ = EnsureSpatial2DPlayerForChannel(i);
        }
    }

    private AudioStreamPlayer2D? EnsureSpatial2DPlayerForChannel(int channel)
    {
        if (_options.Spatial2DPoolMode == Spatial2DPoolMode.Disabled || channel < 0)
        {
            return null;
        }

        var targetSize = Math.Max(channel + 1, _voicePool?.TotalChannels ?? 0);
        EnsureSpatial2DPoolSlots(targetSize);
        if ((uint)channel >= (uint)_spatial2DPool.Length)
        {
            return null;
        }

        var existing = _spatial2DPool[channel];
        if (!ShouldLazyCreateSpatial2DPlayer(_options.Spatial2DPoolMode, existing is not null && GodotObject.IsInstanceValid(existing)))
        {
            return existing;
        }

        var maxDist = float.IsFinite(_options.Spatial2DMaxDistance) && _options.Spatial2DMaxDistance > 0f
            ? _options.Spatial2DMaxDistance
            : 2000f;
        var panStrength = float.IsFinite(_options.Spatial2DPanningStrength) && _options.Spatial2DPanningStrength >= 0f
            ? _options.Spatial2DPanningStrength
            : 1f;
        var player = new AudioStreamPlayer2D
        {
            Name = string.Create(CultureInfo.InvariantCulture, $"SfxSpatial2D_{channel}"),
            Bus = ResolveBusName(_options.Spatial2DBusName),
            MaxDistance = maxDist,
            Attenuation = 0f,
            PanningStrength = panStrength,
        };
        AddChild(player);
        _spatial2DPool[channel] = player;
        return player;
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
        _namedAmbientChannels = new AudioAmbientChannelManager(
            CreateNamedAmbientChannelSink,
            _options.SilentDb,
            _options.AmbientFadeOutRate,
            _options.AmbientFadeInRate);
    }

    private NamedAmbientChannelSink CreateNamedAmbientChannelSink(string channelName)
    {
        if (!_namedAmbientPlayers.TryGetValue(channelName, out var player) || !GodotObject.IsInstanceValid(player))
        {
            player = new AudioStreamPlayer
            {
                Name = $"AmbientVoice_{channelName}",
                Bus = ResolveBusName(_options.AmbientBusName),
                VolumeDb = _options.SilentDb,
            };
            AddChild(player);
            _namedAmbientPlayers[channelName] = player;
        }

        return new NamedAmbientChannelSink(this, player);
    }

    private int CountActiveSfxVoices()
    {
        var active = 0;
        var channels = Math.Max(_sfxPool.Length, _spatial2DPool.Length);
        for (var i = 0; i < channels; i++)
        {
            if (IsUnifiedChannelPlaying(i))
            {
                active++;
            }
        }

        return active;
    }

    private void CancelVoiceFadeForChannel(int channel) =>
        _voiceFadeTracker.CancelAllForChannel(channel);

    private void UpdateVoiceFades(float dt)
    {
        _voiceFadeTracker.Update(
            dt,
            _options.SilentDb,
            IsFadeChannelPlaying,
            ApplyFadeChannelVolume,
            StopFadeChannel);
    }

    private bool IsFadeChannelPlaying(int channel, bool isSpatial2D)
    {
        if (isSpatial2D)
        {
            return (uint)channel < (uint)_spatial2DPool.Length &&
                   _spatial2DPool[channel] is { } spatialPlayer &&
                   GodotObject.IsInstanceValid(spatialPlayer) &&
                   spatialPlayer.Playing;
        }

        return (uint)channel < (uint)_sfxPool.Length &&
               GodotObject.IsInstanceValid(_sfxPool[channel]) &&
               _sfxPool[channel].Playing;
    }

    private void ApplyFadeChannelVolume(int channel, bool isSpatial2D, float volumeDb)
    {
        if (isSpatial2D)
        {
            if ((uint)channel < (uint)_spatial2DPool.Length &&
                _spatial2DPool[channel] is { } spatialPlayer &&
                GodotObject.IsInstanceValid(spatialPlayer))
            {
                spatialPlayer.VolumeDb = volumeDb;
            }
        }
        else
        {
            _sfxPool[channel].VolumeDb = volumeDb;
        }
    }

    private void StopFadeChannel(int channel, bool isSpatial2D, float restoredStartDb)
    {
        if (isSpatial2D)
        {
            if ((uint)channel >= (uint)_spatial2DPool.Length ||
                _spatial2DPool[channel] is not { } player ||
                !GodotObject.IsInstanceValid(player))
            {
                return;
            }

            player.Stop();
            player.StreamPaused = false;
            player.VolumeDb = restoredStartDb;
            _suspendedSpatialPlayers.Remove(player);
        }
        else
        {
            var player = _sfxPool[channel];
            player.Stop();
            player.StreamPaused = false;
            player.VolumeDb = restoredStartDb;
            _suspendedPlayers.Remove(player);
        }
    }

    private sealed class NamedAmbientChannelSink(GodotAudioService owner, AudioStreamPlayer player) : IAudioAmbientVoiceSink
    {
        public void StartAmbient(string trackId, float initialVolumeDb) =>
            owner.StartAmbientOnPlayer(player, trackId, initialVolumeDb);

        public void SetAmbientVolumeDb(float volumeDb)
        {
            if (GodotObject.IsInstanceValid(player))
            {
                player.VolumeDb = volumeDb;
            }
        }

        public void StopAmbient() => owner.StopAmbientPlayer(player);
    }
}
