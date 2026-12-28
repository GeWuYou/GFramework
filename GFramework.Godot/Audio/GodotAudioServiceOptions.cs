// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     配置 <see cref="GodotAudioService" /> 的声道组布局、音频总线名称、淡入淡出时长与音高随机种子。
/// </summary>
public sealed class GodotAudioServiceOptions
{
    /// <summary>
    ///     获取或设置音效声道组配置列表；默认包含 <see cref="AudioVoiceGroups.Combat" />(8)、
    ///     <see cref="AudioVoiceGroups.Interface" />(2) 与 <see cref="AudioVoiceGroups.Priority" />(2)。
    /// </summary>
    public IList<AudioVoiceGroupConfig> VoiceGroups { get; set; } = CreateDefaultVoiceGroups();

    /// <summary>
    ///     获取或设置主总线名称，默认 <c>"Master"</c>。
    /// </summary>
    public string MasterBusName { get; set; } = "Master";

    /// <summary>
    ///     获取或设置背景音乐总线名称，默认 <c>"Music"</c>。
    /// </summary>
    public string MusicBusName { get; set; } = "Music";

    /// <summary>
    ///     获取或设置环境音铺底总线名称，默认 <c>"Ambient"</c>。
    /// </summary>
    public string AmbientBusName { get; set; } = "Ambient";

    /// <summary>
    ///     获取或设置静音底噪分贝下限（dB），默认 <c>-72f</c>。
    /// </summary>
    public float SilentDb { get; set; } = -72f;

    /// <summary>
    ///     获取或设置双声道 BGM 默认交叉淡入淡出时长（秒），默认 <c>0.85f</c>。
    /// </summary>
    public float DefaultCrossfadeSeconds { get; set; } = 0.85f;

    /// <summary>
    ///     获取或设置 BGM 淡出至静音的默认时长（秒），默认 <c>0.25f</c>。
    /// </summary>
    public float DefaultStopFadeSeconds { get; set; } = 0.25f;

    /// <summary>
    ///     获取或设置环境音切轨时的淡出速率（每秒线性增益衰减量），默认 <c>2.2f</c>。
    /// </summary>
    public float AmbientFadeOutRate { get; set; } = 2.2f;

    /// <summary>
    ///     获取或设置环境音进入时的淡入速率（每秒线性增益增长量），默认 <c>1.4f</c>。
    /// </summary>
    public float AmbientFadeInRate { get; set; } = 1.4f;

    /// <summary>
    ///     获取或设置是否启用独立环境音铺底播放器，默认 <see langword="true" />。
    /// </summary>
    public bool EnableAmbientChannel { get; set; } = true;

    /// <summary>
    ///     获取或设置确定性音高抖动随机发生器的非零种子，默认 <c>0x13579BDFu</c>。
    /// </summary>
    public uint PitchRngSeed { get; set; } = 0x13579BDFu;

    /// <summary>
    ///     获取或设置是否启用 2D 立体声声像池（基于 <see cref="AudioStreamPlayer2D" />），开启后 <see cref="GodotAudioService.PlayCueAt(string, Vector2, Vector2, AudioSpatialOptions?, float)" /> 将在世界坐标处渲染左右声像。
    ///     默认为 <see langword="false" />。
    /// </summary>
    public bool EnableSpatial2DPool
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置 2D 空间音效池容量（默认 <c>8</c>）。
    /// </summary>
    public int Spatial2DPoolSize { get; set; } = 8;

    /// <summary>
    ///     获取或设置 2D 空间音效池默认路由总线（默认 <c>"SFX"</c>）。
    /// </summary>
    public string Spatial2DBusName { get; set; } = "SFX";

    /// <summary>
    ///     获取或设置 2D 空间音效池播放器的最大听距（像素，默认 <c>2000f</c>）。
    /// </summary>
    public float Spatial2DMaxDistance { get; set; } = 2000f;

    /// <summary>
    ///     获取或设置 2D 空间音效池播放器的立体声声像强度（默认 <c>1f</c>）。
    /// </summary>
    public float Spatial2DPanningStrength { get; set; } = 1f;

    /// <summary>
    ///     获取或设置活跃 BGM / 环境音流保活看门狗巡检周期（秒）；不大于 <c>0f</c> 时禁用自动巡检（默认 <c>0f</c>）。
    /// </summary>
    public float StreamLivenessWatchdogIntervalSeconds
    {
        get;
        set;
    }

    private static List<AudioVoiceGroupConfig> CreateDefaultVoiceGroups()
    {
        var priorityGroupName = AudioVoiceGroups.Priority;
        return
        [
            new AudioVoiceGroupConfig(AudioVoiceGroups.Combat, 8, "SFX"),
            new AudioVoiceGroupConfig(AudioVoiceGroups.Interface, 2, "UI"),
            new AudioVoiceGroupConfig(priorityGroupName, 2, "SFX"),
        ];
    }
}
