// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Audio;

namespace GFramework.Godot.Setting.Data;

/// <summary>
///     音频总线映射设置，统一声明游戏中主总线、音乐、音效、界面音效与环境音的 Godot 总线路由、基准增益偏移与静音阈值。
/// </summary>
/// <remarks>
///     当 <see cref="BgmTargets" />、<see cref="SfxTargets" />、<see cref="UiTargets" /> 或 <see cref="AmbientTargets" /> 非空时，
///     对应滑块将同步驱动该集合中的所有总线及各自 <see cref="AudioBusTarget.BaseDb" />；
///     否则回退到对应的单一总线名称与基准增益偏移。通过 <see cref="ToAudioServiceOptions" /> 或
///     <see cref="GodotAudioServiceOptions.FromBusMap(AudioBusMap)" /> 可直接复用同一份声明式路由配置驱动 <see cref="GodotAudioService" />。
/// </remarks>
public class AudioBusMap
{
    /// <summary>默认主音频总线名称（<c>"Master"</c>）。</summary>
    public const string DefaultMasterBus = "Master";

    /// <summary>默认背景音乐音频总线名称（<c>"Music"</c>）。</summary>
    public const string DefaultBgmBus = "Music";

    /// <summary>默认音效音频总线名称（<c>"SFX"</c>）。</summary>
    public const string DefaultSfxBus = "SFX";

    /// <summary>默认界面交互音效总线名称（<c>"UI"</c>）。</summary>
    public const string DefaultUiBus = "UI";

    /// <summary>默认环境底噪总线名称（<c>"Ambient"</c>）。</summary>
    public const string DefaultAmbientBus = "Ambient";

    /// <summary>
    ///     默认静音底噪分贝下限（dB），统一为 <c>-72f</c>（与 <see cref="GodotAudioServiceOptions.SilentDb" /> 保持一致）。
    /// </summary>
    public const float DefaultSilentDb = -72f;

    /// <summary>默认静音判定线性音量阈值（<c>0.0001f</c>）。</summary>
    public const float DefaultSilenceLinearThreshold = 0.0001f;

    /// <summary>
    ///     主音频总线名称，默认值为 <see cref="DefaultMasterBus" />（<c>"Master"</c>）。
    /// </summary>
    public string Master { get; set; } = DefaultMasterBus;

    /// <summary>
    ///     主音频总线在满音量时的基准分贝偏移（dB），默认值为 <c>0f</c>。
    /// </summary>
    public float MasterBaseDb
    {
        get;
        set;
    }

    /// <summary>
    ///     背景音乐总线名称，默认值为 <see cref="DefaultBgmBus" />（<c>"Music"</c>）。
    /// </summary>
    public string Bgm { get; set; } = DefaultBgmBus;

    /// <summary>
    ///     背景音乐总线在满音量时的基准分贝偏移（dB），默认值为 <c>0f</c>。
    /// </summary>
    public float BgmBaseDb
    {
        get;
        set;
    }

    /// <summary>
    ///     默认单一音效总线名称，默认值为 <see cref="DefaultSfxBus" />（<c>"SFX"</c>，当 <see cref="SfxTargets" /> 为空时生效）。
    /// </summary>
    public string Sfx { get; set; } = DefaultSfxBus;

    /// <summary>
    ///     默认单一音效总线在满音量时的基准分贝偏移（dB），默认值为 <c>0f</c>。
    /// </summary>
    public float SfxBaseDb
    {
        get;
        set;
    }

    /// <summary>
    ///     可选的独立界面交互音效总线名称，默认值为 <see cref="DefaultUiBus" />（<c>"UI"</c>）；
    ///     若总线未在 Godot 音频布局中配置或已包含于 <see cref="SfxTargets" /> / <see cref="BgmTargets" />，应用时会自动跳过。
    /// </summary>
    public string Ui { get; set; } = DefaultUiBus;

    /// <summary>
    ///     独立界面交互音效总线在满音量时的基准分贝偏移（dB），默认值为 <c>0f</c>。
    /// </summary>
    public float UiBaseDb
    {
        get;
        set;
    }

    /// <summary>
    ///     可选的独立环境底噪总线名称，默认值为 <see cref="DefaultAmbientBus" />（<c>"Ambient"</c>）；
    ///     若总线未在 Godot 音频布局中配置或已包含于 <see cref="BgmTargets" /> / <see cref="SfxTargets" /> / <see cref="UiTargets" />，应用时会自动跳过。
    /// </summary>
    public string Ambient { get; set; } = DefaultAmbientBus;

    /// <summary>
    ///     独立环境底噪总线在满音量时的基准分贝偏移（dB），默认值为 <c>0f</c>。
    /// </summary>
    public float AmbientBaseDb
    {
        get;
        set;
    }

    /// <summary>
    ///     指示音频设置应用器是否接管 <see cref="Ambient" /> / <see cref="AmbientTargets" /> 总线音量，默认值为 <see langword="true" />。
    ///     设为 <see langword="false" /> 时将静默跳过环境总线更新，不报错也不影响其他总线。
    /// </summary>
    public bool ManageAmbientBus { get; set; } = true;

    /// <summary>
    ///     当目标总线线性音量低于或等于 <see cref="SilenceLinearThreshold" /> 时，是否同步设置总线静音标志，
    ///     默认值为 <see langword="false" />（仅应用静音底噪分贝，保留游戏外部独立静音开关语义）。
    /// </summary>
    public bool MuteBusWhenSilent
    {
        get;
        set;
    }

    /// <summary>
    ///     多音效总线目标列表（例如同时驱动 <c>UI</c>、<c>Weapons</c>、<c>Ambient</c> 等总线）。
    ///     为空时自动回退到单一总线 <see cref="Sfx" /> 与 <see cref="SfxBaseDb" />。
    /// </summary>
    public IList<AudioBusTarget> SfxTargets { get; set; } = [];

    /// <summary>
    ///     多音乐总线目标列表；非空时替代单个 <see cref="Bgm" /> 总线，可同步驱动多条音乐或分层音轨总线。
    /// </summary>
    public IList<AudioBusTarget> BgmTargets { get; set; } = [];

    /// <summary>
    ///     多界面音效总线目标列表；非空时替代单个 <see cref="Ui" /> 总线。
    /// </summary>
    public IList<AudioBusTarget> UiTargets { get; set; } = [];

    /// <summary>
    ///     多环境音总线目标列表；在 <see cref="ManageAmbientBus" /> 为 <see langword="true" /> 且列表非空时替代单个 <see cref="Ambient" /> 总线。
    /// </summary>
    public IList<AudioBusTarget> AmbientTargets { get; set; } = [];

    /// <summary>
    ///     静音底噪分贝下限（dB），默认值为 <see cref="DefaultSilentDb" />（<c>-72f</c>）。
    /// </summary>
    public float SilentDb { get; set; } = DefaultSilentDb;

    /// <summary>
    ///     判定为静音的线性音量阈值，低于或等于该值时直接钳制到 <see cref="SilentDb" />，默认值为 <see cref="DefaultSilenceLinearThreshold" />（<c>0.0001f</c>）。
    /// </summary>
    public float SilenceLinearThreshold { get; set; } = DefaultSilenceLinearThreshold;

    /// <summary>获取本次应用的主音频总线目标。</summary>
    /// <returns>主音频总线目标。</returns>
    public AudioBusTarget GetEffectiveMasterTarget() => new(Master, MasterBaseDb);

    /// <summary>获取本次应用的音乐总线目标只读快照。</summary>
    /// <returns>自定义目标快照或单个默认音乐总线。</returns>
    public IReadOnlyList<AudioBusTarget> GetEffectiveBgmTargets() =>
        BgmTargets is { Count: > 0 } ? [.. BgmTargets] : [new AudioBusTarget(Bgm, BgmBaseDb)];

    /// <summary>
    ///     获取当前生效的音效总线目标只读快照。
    /// </summary>
    /// <returns>
    ///     当 <see cref="SfxTargets" /> 非空时返回其副本，否则返回仅包含 <see cref="Sfx" /> 与 <see cref="SfxBaseDb" /> 的单元素集合。
    /// </returns>
    public IReadOnlyList<AudioBusTarget> GetEffectiveSfxTargets() =>
        SfxTargets is { Count: > 0 } ? [.. SfxTargets] : [new AudioBusTarget(Sfx, SfxBaseDb)];

    /// <summary>
    ///     获取当前生效的界面音效总线目标只读快照。
    /// </summary>
    /// <returns>当 <see cref="UiTargets" /> 非空时返回其副本；否则在 <see cref="Ui" /> 非空白时返回单元素集合，空白时返回空集合。</returns>
    public IReadOnlyList<AudioBusTarget> GetEffectiveUiTargets()
    {
        if (UiTargets is { Count: > 0 })
        {
            return [.. UiTargets];
        }

        return string.IsNullOrWhiteSpace(Ui) ? [] : [new AudioBusTarget(Ui, UiBaseDb)];
    }

    /// <summary>
    ///     获取当前生效的环境音总线目标只读快照；当 <see cref="ManageAmbientBus" /> 为 <see langword="false" /> 时返回空集合。
    /// </summary>
    /// <returns>受管环境音总线目标快照。</returns>
    public IReadOnlyList<AudioBusTarget> GetEffectiveAmbientTargets()
    {
        if (!ManageAmbientBus)
        {
            return [];
        }

        if (AmbientTargets is { Count: > 0 })
        {
            return [.. AmbientTargets];
        }

        return string.IsNullOrWhiteSpace(Ambient) ? [] : [new AudioBusTarget(Ambient, AmbientBaseDb)];
    }

    /// <summary>解析主总线的首选非空白名称（空白时回退到 <see cref="DefaultMasterBus" />）。</summary>
    /// <returns>主总线名称。</returns>
    public string GetPrimaryMasterBusName() =>
        string.IsNullOrWhiteSpace(Master) ? DefaultMasterBus : Master;

    /// <summary>解析音乐声道的首选非空白总线名称（优先取 <see cref="BgmTargets" /> 首项，其次 <see cref="Bgm" />，最后回退到 <see cref="DefaultBgmBus" />）。</summary>
    /// <returns>音乐总线名称。</returns>
    public string GetPrimaryBgmBusName() => ResolvePrimaryBusName(BgmTargets, Bgm, DefaultBgmBus);

    /// <summary>解析音效声道的首选非空白总线名称（优先取 <see cref="SfxTargets" /> 首项，其次 <see cref="Sfx" />，最后回退到 <see cref="DefaultSfxBus" />）。</summary>
    /// <returns>音效总线名称。</returns>
    public string GetPrimarySfxBusName() => ResolvePrimaryBusName(SfxTargets, Sfx, DefaultSfxBus);

    /// <summary>解析界面音效声道的首选非空白总线名称（优先取 <see cref="UiTargets" /> 首项，其次 <see cref="Ui" />，空白时回退到主音效总线）。</summary>
    /// <returns>界面音效总线名称。</returns>
    public string GetPrimaryUiBusName() => ResolvePrimaryBusName(UiTargets, Ui, GetPrimarySfxBusName());

    /// <summary>解析环境音声道的首选非空白总线名称（优先取 <see cref="AmbientTargets" /> 首项，其次 <see cref="Ambient" />，最后回退到 <see cref="DefaultAmbientBus" />）。</summary>
    /// <returns>环境音总线名称。</returns>
    public string GetPrimaryAmbientBusName() => ResolvePrimaryBusName(AmbientTargets, Ambient, DefaultAmbientBus);

    /// <summary>
    ///     基于当前总线路由与静音下限构造与之对齐的 <see cref="GodotAudioServiceOptions" /> 实例。
    /// </summary>
    /// <returns>总线名称、静音下限、环境通道开关与默认声道组路由均与当前映射对齐的服务选项。</returns>
    public GodotAudioServiceOptions ToAudioServiceOptions() => GodotAudioServiceOptions.FromBusMap(this);

    /// <summary>
    ///     重置所有音频总线映射设置为默认值。
    /// </summary>
    public void Reset()
    {
        Master = DefaultMasterBus;
        MasterBaseDb = 0f;
        Bgm = DefaultBgmBus;
        BgmBaseDb = 0f;
        Sfx = DefaultSfxBus;
        SfxBaseDb = 0f;
        Ui = DefaultUiBus;
        UiBaseDb = 0f;
        Ambient = DefaultAmbientBus;
        AmbientBaseDb = 0f;
        ManageAmbientBus = true;
        MuteBusWhenSilent = false;
        BgmTargets = [];
        SfxTargets = [];
        UiTargets = [];
        AmbientTargets = [];
        SilentDb = DefaultSilentDb;
        SilenceLinearThreshold = DefaultSilenceLinearThreshold;
    }

    private static string ResolvePrimaryBusName(IList<AudioBusTarget>? targets, string singleBus, string fallbackBus)
    {
        if (targets is not null)
        {
            for (var i = 0; i < targets.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(targets[i].Name))
                {
                    return targets[i].Name;
                }
            }
        }

        return string.IsNullOrWhiteSpace(singleBus) ? fallbackBus : singleBus;
    }
}
