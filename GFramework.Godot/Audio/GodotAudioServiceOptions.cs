// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Setting.Data;

namespace GFramework.Godot.Audio;

/// <summary>
///     配置 <see cref="GodotAudioService" /> 的声道组布局、音频总线名称、淡入淡出时长与音高随机种子。
/// </summary>
public sealed class GodotAudioServiceOptions
{
    /// <summary>默认双声道 BGM 交叉淡入淡出时长（秒）。</summary>
    public const float DefaultCrossfadeDurationSeconds = 0.85f;

    /// <summary>默认 BGM 淡出至静音时长（秒）。</summary>
    public const float DefaultStopFadeDurationSeconds = 0.25f;

    /// <summary>默认环境音淡出速率（每秒线性增益衰减量）。</summary>
    public const float DefaultAmbientFadeOutRate = 2.2f;

    /// <summary>默认环境音淡入速率（每秒线性增益增长量）。</summary>
    public const float DefaultAmbientFadeInRate = 1.4f;

    /// <summary>默认确定性音高抖动随机发生器种子。</summary>
    public const uint DefaultPitchRngSeed = 0x13579BDFu;

    /// <summary>默认 2D 空间音效池容量。</summary>
    public const int DefaultSpatial2DPoolSize = 8;

    /// <summary>默认 2D 空间音效最大听距（像素）。</summary>
    public const float DefaultSpatial2DMaxDistance = 2000f;

    /// <summary>默认 2D 空间音效立体声声像强度。</summary>
    public const float DefaultSpatial2DPanningStrength = 1f;

    /// <summary>
    ///     使用与默认 <see cref="AudioBusMap" /> 对齐的参数初始化 <see cref="GodotAudioServiceOptions" />。
    /// </summary>
    public GodotAudioServiceOptions()
    {
    }

    /// <summary>
    ///     基于指定的声明式 <see cref="AudioBusMap" /> 初始化 <see cref="GodotAudioServiceOptions" />，
    ///     自动对齐总线名称、静音底噪下限（默认 <c>-72f</c>）、环境音通道开关及默认声道组目标总线。
    /// </summary>
    /// <param name="busMap">声明式音频总线映射。</param>
    /// <exception cref="ArgumentNullException"><paramref name="busMap" /> 为 <see langword="null" /> 时抛出。</exception>
    public GodotAudioServiceOptions(AudioBusMap busMap)
    {
        ApplyBusMap(busMap);
    }

    /// <summary>
    ///     获取或设置音效声道组配置列表；默认包含 <see cref="AudioVoiceGroups.Combat" />(8)、
    ///     <see cref="AudioVoiceGroups.Interface" />(2) 与 <see cref="AudioVoiceGroups.Priority" />(2)。
    /// </summary>
    public IList<AudioVoiceGroupConfig> VoiceGroups { get; set; } = CreateDefaultVoiceGroups(AudioBusMap.DefaultSfxBus, AudioBusMap.DefaultUiBus);

    /// <summary>
    ///     获取或设置主总线名称，默认 <see cref="AudioBusMap.DefaultMasterBus" />（<c>"Master"</c>）。
    /// </summary>
    public string MasterBusName { get; set; } = AudioBusMap.DefaultMasterBus;

    /// <summary>
    ///     获取或设置背景音乐总线名称，默认 <see cref="AudioBusMap.DefaultBgmBus" />（<c>"Music"</c>）。
    /// </summary>
    public string MusicBusName { get; set; } = AudioBusMap.DefaultBgmBus;

    /// <summary>
    ///     获取或设置环境音铺底总线名称，默认 <see cref="AudioBusMap.DefaultAmbientBus" />（<c>"Ambient"</c>）。
    /// </summary>
    public string AmbientBusName { get; set; } = AudioBusMap.DefaultAmbientBus;

    /// <summary>
    ///     获取或设置静音底噪分贝下限（dB），默认 <see cref="AudioBusMap.DefaultSilentDb" />（<c>-72f</c>）。
    /// </summary>
    public float SilentDb { get; set; } = AudioBusMap.DefaultSilentDb;

    /// <summary>
    ///     获取或设置双声道 BGM 默认交叉淡入淡出时长（秒），默认 <c>0.85f</c>。
    /// </summary>
    public float DefaultCrossfadeSeconds { get; set; } = DefaultCrossfadeDurationSeconds;

    /// <summary>
    ///     获取或设置 BGM 淡出至静音的默认时长（秒），默认 <c>0.25f</c>。
    /// </summary>
    public float DefaultStopFadeSeconds { get; set; } = DefaultStopFadeDurationSeconds;

    /// <summary>
    ///     获取或设置环境音切轨时的淡出速率（每秒线性增益衰减量），默认 <c>2.2f</c>。
    /// </summary>
    public float AmbientFadeOutRate { get; set; } = DefaultAmbientFadeOutRate;

    /// <summary>
    ///     获取或设置环境音进入时的淡入速率（每秒线性增益增长量），默认 <c>1.4f</c>。
    /// </summary>
    public float AmbientFadeInRate { get; set; } = DefaultAmbientFadeInRate;

    /// <summary>
    ///     获取或设置是否启用独立环境音铺底播放器，默认 <see langword="true" />。
    /// </summary>
    public bool EnableAmbientChannel { get; set; } = true;

    /// <summary>
    ///     获取或设置确定性音高抖动随机发生器的非零种子，默认 <c>0x13579BDFu</c>。
    /// </summary>
    public uint PitchRngSeed { get; set; } = DefaultPitchRngSeed;

    private Spatial2DPoolMode _spatial2DPoolMode = Spatial2DPoolMode.Disabled;
    private int _playbackHistoryCapacity;

    /// <summary>
    ///     获取或设置 2D 空间与立体声声像（<see cref="AudioStreamPlayer2D" />）声道池分配模式；
    ///     默认 <see cref="Spatial2DPoolMode.Disabled" />，与 <see cref="EnableSpatial2DPool" /> 保持双向同步。
    /// </summary>
    public Spatial2DPoolMode Spatial2DPoolMode
    {
        get => _spatial2DPoolMode;
        set => _spatial2DPoolMode = value;
    }

    /// <summary>
    ///     获取或设置是否启用 2D 立体声声像池（基于 <see cref="AudioStreamPlayer2D" />），开启后 <see cref="GodotAudioService.PlayCueAt(string, Vector2, Vector2, AudioSpatialOptions?, float)" /> 将在世界坐标处渲染左右声像。
    ///     默认为 <see langword="false" />；设为 <see langword="true" /> 时若当前为 <see cref="Spatial2DPoolMode.Disabled" /> 将切换为 <see cref="Spatial2DPoolMode.Eager" />，
    ///     若已配置为 <see cref="Spatial2DPoolMode.LazyOnDemand" /> 则保持按需懒加载模式。
    /// </summary>
    public bool EnableSpatial2DPool
    {
        get => _spatial2DPoolMode != Spatial2DPoolMode.Disabled;
        set
        {
            if (!value)
            {
                _spatial2DPoolMode = Spatial2DPoolMode.Disabled;
            }
            else if (_spatial2DPoolMode == Spatial2DPoolMode.Disabled)
            {
                _spatial2DPoolMode = Spatial2DPoolMode.Eager;
            }
        }
    }

    /// <summary>
    ///     获取或设置可选有界音频播放历史环形缓冲区容量（默认 <c>0</c> 表示禁用以保持零额外开销）。
    /// </summary>
    public int PlaybackHistoryCapacity
    {
        get => _playbackHistoryCapacity;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _playbackHistoryCapacity = value;
        }
    }

    /// <summary>
    ///     获取或设置可选同音效滑动去重窗口时长（毫秒，默认 <c>0</c> 表示禁用）；
    ///     非零时在窗口期内仅允许严格更高优先级的同标识音效打断放行。
    /// </summary>
    public ulong PerFrameCueDedupWindowMsec
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置 2D 空间音效池容量（默认 <c>8</c>）。
    /// </summary>
    public int Spatial2DPoolSize { get; set; } = DefaultSpatial2DPoolSize;

    /// <summary>
    ///     获取或设置 2D 空间音效池默认路由总线（默认 <see cref="AudioBusMap.DefaultSfxBus" />，即 <c>"SFX"</c>）。
    /// </summary>
    public string Spatial2DBusName { get; set; } = AudioBusMap.DefaultSfxBus;

    /// <summary>
    ///     获取或设置 2D 空间音效池播放器的最大听距（像素，默认 <c>2000f</c>）。
    /// </summary>
    public float Spatial2DMaxDistance { get; set; } = DefaultSpatial2DMaxDistance;

    /// <summary>
    ///     获取或设置 2D 空间音效池播放器的立体声声像强度（默认 <c>1f</c>）。
    /// </summary>
    public float Spatial2DPanningStrength { get; set; } = DefaultSpatial2DPanningStrength;

    /// <summary>
    ///     获取或设置活跃 BGM / 环境音流保活看门狗巡检周期（秒）；不大于 <c>0f</c> 时禁用自动巡检（默认 <c>0f</c>）。
    /// </summary>
    public float StreamLivenessWatchdogIntervalSeconds
    {
        get;
        set;
    }

    /// <summary>
    ///     基于指定 <see cref="AudioBusMap" /> 构造一份总线与静音阈值完全对齐的 <see cref="GodotAudioServiceOptions" /> 实例。
    /// </summary>
    /// <param name="busMap">声明式音频总线映射。</param>
    /// <returns>配置完成的服务选项实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="busMap" /> 为 <see langword="null" /> 时抛出。</exception>
    public static GodotAudioServiceOptions FromBusMap(AudioBusMap busMap)
    {
        ArgumentNullException.ThrowIfNull(busMap);
        return new GodotAudioServiceOptions(busMap);
    }

    /// <summary>
    ///     将指定 <see cref="AudioBusMap" /> 中的主总线、音乐、音效、界面音效、环境音总线名称、静音底噪与环境管理开关同步应用到当前选项。
    /// </summary>
    /// <param name="busMap">声明式音频总线映射。</param>
    /// <returns>当前选项实例，便于链式配置。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="busMap" /> 为 <see langword="null" /> 时抛出。</exception>
    public GodotAudioServiceOptions ApplyBusMap(AudioBusMap busMap)
    {
        ArgumentNullException.ThrowIfNull(busMap);
        var sfxBus = busMap.GetPrimarySfxBusName();
        var uiBus = busMap.GetPrimaryUiBusName();

        MasterBusName = busMap.GetPrimaryMasterBusName();
        MusicBusName = busMap.GetPrimaryBgmBusName();
        AmbientBusName = busMap.GetPrimaryAmbientBusName();
        Spatial2DBusName = sfxBus;
        SilentDb = busMap.SilentDb;
        EnableAmbientChannel = busMap.ManageAmbientBus;
        VoiceGroups = CreateDefaultVoiceGroups(sfxBus, uiBus);
        return this;
    }

    /// <summary>
    ///     将所有音频服务选项重置为框架默认值。
    /// </summary>
    public void Reset()
    {
        VoiceGroups = CreateDefaultVoiceGroups(AudioBusMap.DefaultSfxBus, AudioBusMap.DefaultUiBus);
        MasterBusName = AudioBusMap.DefaultMasterBus;
        MusicBusName = AudioBusMap.DefaultBgmBus;
        AmbientBusName = AudioBusMap.DefaultAmbientBus;
        SilentDb = AudioBusMap.DefaultSilentDb;
        DefaultCrossfadeSeconds = DefaultCrossfadeDurationSeconds;
        DefaultStopFadeSeconds = DefaultStopFadeDurationSeconds;
        AmbientFadeOutRate = DefaultAmbientFadeOutRate;
        AmbientFadeInRate = DefaultAmbientFadeInRate;
        EnableAmbientChannel = true;
        PitchRngSeed = DefaultPitchRngSeed;
        EnableSpatial2DPool = false;
        Spatial2DPoolMode = Spatial2DPoolMode.Disabled;
        PlaybackHistoryCapacity = 0;
        PerFrameCueDedupWindowMsec = 0UL;
        Spatial2DPoolSize = DefaultSpatial2DPoolSize;
        Spatial2DBusName = AudioBusMap.DefaultSfxBus;
        Spatial2DMaxDistance = DefaultSpatial2DMaxDistance;
        Spatial2DPanningStrength = DefaultSpatial2DPanningStrength;
        StreamLivenessWatchdogIntervalSeconds = 0f;
    }

    private static List<AudioVoiceGroupConfig> CreateDefaultVoiceGroups(string sfxBusName, string uiBusName)
    {
        var priorityGroupName = AudioVoiceGroups.Priority;
        return
        [
            new AudioVoiceGroupConfig(AudioVoiceGroups.Combat, 8, sfxBusName),
            new AudioVoiceGroupConfig(AudioVoiceGroups.Interface, 2, uiBusName),
            new AudioVoiceGroupConfig(priorityGroupName, 2, sfxBusName),
        ];
    }
}
