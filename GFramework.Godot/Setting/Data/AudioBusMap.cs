// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Setting.Data;

/// <summary>
///     音频总线映射设置，定义了游戏中不同音频类型的 Godot 总线名称、基准增益偏移与静音阈值。
/// </summary>
/// <remarks>
///     当 <see cref="SfxTargets" /> 非空时，音效滑块将同步驱动该集合中的所有总线及各自 <see cref="AudioBusTarget.BaseDb" />；
///     否则回退到单一总线 <see cref="Sfx" /> 与 <see cref="SfxBaseDb" />，保持与旧版配置完全兼容。
/// </remarks>
public class AudioBusMap
{
    /// <summary>
    ///     主音频总线名称，默认值为 <c>"Master"</c>。
    /// </summary>
    public string Master { get; set; } = "Master";

    /// <summary>
    ///     主音频总线在满音量时的基准分贝偏移（dB），默认值为 <c>0f</c>。
    /// </summary>
    public float MasterBaseDb
    {
        get;
        set;
    }

    /// <summary>
    ///     背景音乐总线名称，默认值为 <c>"Music"</c>（与 <c>GodotAudioServiceOptions.MusicBusName</c> 对齐）。
    /// </summary>
    public string Bgm { get; set; } = "Music";

    /// <summary>
    ///     背景音乐总线在满音量时的基准分贝偏移（dB），默认值为 <c>0f</c>。
    /// </summary>
    public float BgmBaseDb
    {
        get;
        set;
    }

    /// <summary>
    ///     默认单一音效总线名称，默认值为 <c>"SFX"</c>（当 <see cref="SfxTargets" /> 为空时生效）。
    /// </summary>
    public string Sfx { get; set; } = "SFX";

    /// <summary>
    ///     默认单一音效总线在满音量时的基准分贝偏移（dB），默认值为 <c>0f</c>。
    /// </summary>
    public float SfxBaseDb
    {
        get;
        set;
    }

    /// <summary>
    ///     可选的独立界面交互音效总线名称，默认值为 <c>"UI"</c>；若总线未在 Godot 音频布局中配置或已包含于 <see cref="SfxTargets" />，应用时会自动跳过。
    /// </summary>
    public string Ui { get; set; } = "UI";

    /// <summary>
    ///     独立界面交互音效总线在满音量时的基准分贝偏移（dB），默认值为 <c>0f</c>。
    /// </summary>
    public float UiBaseDb
    {
        get;
        set;
    }

    /// <summary>
    ///     可选的独立环境底噪总线名称，默认值为 <c>"Ambient"</c>；若总线未在 Godot 音频布局中配置或已包含于 <see cref="BgmTargets" /> / <see cref="SfxTargets" />，应用时会自动跳过。
    /// </summary>
    public string Ambient { get; set; } = "Ambient";

    /// <summary>
    ///     独立环境底噪总线在满音量时的基准分贝偏移（dB），默认值为 <c>0f</c>。
    /// </summary>
    public float AmbientBaseDb
    {
        get;
        set;
    }

    /// <summary>
    ///     指示音频设置应用器是否接管 <see cref="Ambient" /> 总线音量，默认值为 <see langword="true" />。
    ///     设为 <see langword="false" /> 时将静默跳过环境总线更新，不报错也不影响其他总线。
    /// </summary>
    public bool ManageAmbientBus { get; init; } = true;

    /// <summary>
    ///     当目标总线线性音量低于或等于 <see cref="SilenceLinearThreshold" /> 时，是否同步设置总线静音标志，默认值为 <see langword="false" />（仅应用静音底噪分贝，保留游戏外部独立静音开关语义）。
    /// </summary>
    public bool MuteBusWhenSilent
    {
        get; set;
    }

    /// <summary>
    ///     多音效总线目标列表（例如同时驱动 <c>UI</c>、<c>Weapons</c>、<c>Ambient</c> 等总线）。
    ///     为空时自动回退到单一总线 <see cref="Sfx" /> 与 <see cref="SfxBaseDb" />。
    /// </summary>
    public IList<AudioBusTarget> SfxTargets { get; set; } = [];

    /// <summary>非空时替代单个 Bgm 总线，可同步驱动多条音乐及环境总线。</summary>
    public IList<AudioBusTarget> BgmTargets { get; set; } = [];

    /// <summary>获取本次应用的音乐总线目标。</summary>
    /// <returns>自定义目标快照或单个默认音乐总线。</returns>
    public IReadOnlyList<AudioBusTarget> GetEffectiveBgmTargets() =>
        BgmTargets is { Count: > 0 } ? [.. BgmTargets] : [new AudioBusTarget(Bgm, BgmBaseDb)];

    /// <summary>
    ///     静音底噪分贝下限（dB），默认值为 <c>-80f</c>。
    /// </summary>
    public float SilentDb { get; set; } = -80f;

    /// <summary>
    ///     判定为静音的线性音量阈值，低于或等于该值时直接钳制到 <see cref="SilentDb" />，默认值为 <c>0.0001f</c>。
    /// </summary>
    public float SilenceLinearThreshold { get; set; } = 0.0001f;

    /// <summary>
    ///     获取当前生效的音效总线目标只读快照。
    /// </summary>
    /// <returns>
    ///     当 <see cref="SfxTargets" /> 非空时返回其副本，否则返回仅包含 <see cref="Sfx" /> 与 <see cref="SfxBaseDb" /> 的单元素集合。
    /// </returns>
    public IReadOnlyList<AudioBusTarget> GetEffectiveSfxTargets()
    {
        return SfxTargets is { Count: > 0 }
            ? [.. SfxTargets]
            : [new AudioBusTarget(Sfx, SfxBaseDb)];
    }

    /// <summary>
    ///     重置音频总线映射设置为默认值。
    /// </summary>
    public void Reset()
    {
        Master = "Master";
        MasterBaseDb = 0f;
        Bgm = "Music";
        BgmBaseDb = 0f;
        Sfx = "SFX";
        SfxBaseDb = 0f;
        Ui = "UI";
        UiBaseDb = 0f;
        Ambient = "Ambient";
        AmbientBaseDb = 0f;
        MuteBusWhenSilent = false;
        BgmTargets = [];
        SfxTargets = [];
        SilentDb = -80f;
        SilenceLinearThreshold = 0.0001f;
    }
}
