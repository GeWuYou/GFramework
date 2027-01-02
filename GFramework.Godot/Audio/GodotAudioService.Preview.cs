// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Audio;

/// <summary>
///     承载 <see cref="GodotAudioService" /> 的虚拟驱动（Dummy Audio Driver）探测与防爆音设置试听辅助。
/// </summary>
public partial class GodotAudioService
{
    /// <summary>Godot 无头虚拟音频驱动的标准名称（<c>"Dummy"</c>）。</summary>
    public const string DummyDriverName = "Dummy";

    /// <summary>默认试听限流最小间隔（毫秒），防止拖动音量滑块时高频叠音。</summary>
    public const ulong DefaultPreviewMinIntervalMsec = 120UL;

    private readonly Dictionary<string, ulong> _previewLastPlayedMsec = new(StringComparer.Ordinal);

    /// <summary>
    ///     获取一个值，指示当前 Godot <see cref="AudioServer" /> 是否运行在无头虚拟音频驱动（<c>--audio-driver Dummy</c>）上。
    /// </summary>
    [SuppressMessage(
        "Performance",
        "CA1822:Mark members as static",
        Justification = "Exposed as an instance convenience property on GodotAudioService alongside TryPlayPreview.")]
    public bool IsDummyAudioDriver => IsDummyDriverName(TryReadAudioDriverName());

    /// <summary>
    ///     判定给定音频驱动名称是否为 Godot 虚拟无声驱动（纯托管静态辅助，便于单元测试）。
    /// </summary>
    /// <param name="driverName">由 <see cref="AudioServer.GetDriverName" /> 或环境变量读取到的驱动名。</param>
    /// <returns>去空白后不区分大小写等于 <c>"Dummy"</c> 时返回 <see langword="true" />。</returns>
    public static bool IsDummyDriverName(string? driverName) =>
        !string.IsNullOrWhiteSpace(driverName) &&
        string.Equals(driverName.Trim(), DummyDriverName, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     以安全限流方式试听指定音效（适用于设置页滑块拖动、音频测试按钮与编辑器预览）：
    ///     未初始化、未注册、处于最小间隔冷却内或在默认虚拟音频驱动下自动静默降级返回 <see langword="false" />，不抛异常。
    /// </summary>
    /// <param name="cueId">待试听的已注册音效标识键。</param>
    /// <param name="busOverride">可选目标音频总线覆写（如 <c>"SFX"</c>、<c>"UI"</c>）。</param>
    /// <param name="gainDb">可选附加分贝增益偏移（dB，默认 <c>0f</c>）。</param>
    /// <param name="minIntervalMsec">同一试听键的最小间隔（毫秒，默认 <c>120</c>）。</param>
    /// <param name="voiceGroup">可选声道组覆写（默认 <see cref="AudioVoiceGroups.Interface" />）。</param>
    /// <param name="allowWhenDummyDriver">为 <see langword="true" /> 时允许在 Dummy 音频驱动下走准入与历史记录路径（便于无头验收测试）。</param>
    /// <returns>试听请求成功准入时返回 <see langword="true" />；被降级或限流时返回 <see langword="false" />。</returns>
    public bool TryPlayPreview(
        string cueId,
        string? busOverride = null,
        float gainDb = 0f,
        ulong minIntervalMsec = DefaultPreviewMinIntervalMsec,
        string? voiceGroup = null,
        bool allowWhenDummyDriver = false)
    {
        var nowMsec = Time.GetTicksMsec();
        var throttleKey = BuildPreviewThrottleKey(cueId, busOverride);
        var lastMsec = 0UL;
        var hasPrevious = throttleKey.Length > 0 && _previewLastPlayedMsec.TryGetValue(throttleKey, out lastMsec);
        if (!EvaluatePreviewGate(
                cueId,
                _initialized,
                IsDummyAudioDriver,
                allowWhenDummyDriver,
                !string.IsNullOrWhiteSpace(cueId) && HasSfx(cueId),
                nowMsec,
                minIntervalMsec,
                hasPrevious,
                lastMsec,
                out var rejectionReason))
        {
            var effectiveGroup = !string.IsNullOrWhiteSpace(voiceGroup)
                ? voiceGroup
                : _catalog.ResolveVoiceGroup(cueId ?? string.Empty, AudioVoiceGroups.Interface);
            RecordRejectedPlay(
                cueId ?? string.Empty,
                effectiveGroup,
                float.IsFinite(gainDb) ? gainDb : 0f,
                pan: 0f,
                isSpatial2D: false,
                rejectionReason,
                busOverride,
                priority: 0,
                tag: "preview");
            return false;
        }

        var request = BuildPreviewPlayRequest(_catalog, cueId, busOverride, gainDb, voiceGroup);
        var admitted = PlaySfx(request);
        if (admitted)
        {
            _previewLastPlayedMsec[throttleKey] = nowMsec;
        }

        return admitted;
    }

    /// <summary>
    ///     构造设置试听专用音效请求（纯托管静态辅助）：
    ///     将 <c>"preview"</c> 标签直接附着在请求载荷上以兼容 <see cref="BeginFrame" />/<see cref="EndFrame" /> 批处理，
    ///     并保留音效清单目录自身声明的 <see cref="AudioCueDefinition.MinIntervalMsec" />，不把按总线隔离的试听冷却写入通用声道池。
    /// </summary>
    /// <param name="catalog">音效清单目录。</param>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="busOverride">可选目标音频总线覆写。</param>
    /// <param name="gainDb">可选附加分贝增益偏移（dB）。</param>
    /// <param name="voiceGroup">可选声道组覆写。</param>
    /// <returns>带有 <c>"preview"</c> 标签的试听播放请求。</returns>
    internal static AudioCuePlayRequest BuildPreviewPlayRequest(
        AudioCueCatalog catalog,
        string cueId,
        string? busOverride,
        float gainDb,
        string? voiceGroup)
    {
        var hasDef = catalog.TryGetDefinition(cueId, out var def);
        var resolvedGroup = !string.IsNullOrWhiteSpace(voiceGroup)
            ? voiceGroup
            : catalog.ResolveVoiceGroup(cueId, AudioVoiceGroups.Interface);
        var safeGain = float.IsFinite(gainDb) ? gainDb : 0f;
        var defPitchBias = hasDef && float.IsFinite(def!.PitchScaleBias) ? def.PitchScaleBias : 0f;
        return new AudioCuePlayRequest(
            cueId,
            resolvedGroup,
            hasDef ? def!.Priority : 0,
            hasDef ? def!.MinIntervalMsec : 0UL,
            (hasDef ? def!.GainDb : 0f) + safeGain,
            hasDef ? def!.PitchJitter : 0f,
            busOverride ?? (hasDef ? def!.BusOverride : null))
        {
            VolumeJitterDb = hasDef ? def!.VolumeJitterDb : 0f,
            MaxConcurrentSameCue = hasDef ? def!.MaxConcurrentSameCue : 0,
            PitchScaleBias = defPitchBias,
            Tag = "preview",
        };
    }

    /// <summary>
    ///     构造试听限流复合键（纯托管静态辅助，避免不同总线试听同一音效互相误限流）。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="busOverride">可选音频总线覆写。</param>
    /// <returns>复合限流键；<paramref name="cueId" /> 为空时返回空字符串。</returns>
    internal static string BuildPreviewThrottleKey(string? cueId, string? busOverride)
    {
        if (string.IsNullOrWhiteSpace(cueId))
        {
            return string.Empty;
        }

        return string.IsNullOrWhiteSpace(busOverride)
            ? cueId.Trim()
            : string.Concat(cueId.Trim(), "|", busOverride.Trim());
    }

    /// <summary>
    ///     判定当前试听请求是否满足初始化、驱动可用性、注册状态与最小间隔冷却闸门（纯托管静态辅助，便于单元测试）。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="isInitialized">音频服务是否已完成初始化。</param>
    /// <param name="isDummyDriver">当前是否运行于虚拟音频驱动。</param>
    /// <param name="allowWhenDummyDriver">是否允许在虚拟音频驱动下放行试听。</param>
    /// <param name="isRegistered">目标音效是否已注册。</param>
    /// <param name="nowMsec">当前单调毫秒时钟。</param>
    /// <param name="minIntervalMsec">最小试听冷却间隔（毫秒）。</param>
    /// <param name="hasPreviousPlay">之前是否曾成功播放过同一试听键。</param>
    /// <param name="lastPlayedMsec">上次成功试听的单调毫秒时间戳。</param>
    /// <param name="rejectionReason">未放行时输出结构化原因标签；放行时为空字符串。</param>
    /// <returns>允许执行试听时返回 <see langword="true" />。</returns>
    internal static bool EvaluatePreviewGate(
        string? cueId,
        bool isInitialized,
        bool isDummyDriver,
        bool allowWhenDummyDriver,
        bool isRegistered,
        ulong nowMsec,
        ulong minIntervalMsec,
        bool hasPreviousPlay,
        ulong lastPlayedMsec,
        out string rejectionReason)
    {
        if (string.IsNullOrWhiteSpace(cueId))
        {
            rejectionReason = "empty_cue_id";
            return false;
        }

        if (!isInitialized)
        {
            rejectionReason = "not_initialized";
            return false;
        }

        if (isDummyDriver && !allowWhenDummyDriver)
        {
            rejectionReason = "dummy_driver";
            return false;
        }

        if (!isRegistered)
        {
            rejectionReason = "unregistered";
            return false;
        }

        if (hasPreviousPlay && minIntervalMsec > 0UL && nowMsec >= lastPlayedMsec && (nowMsec - lastPlayedMsec) < minIntervalMsec)
        {
            rejectionReason = "preview_throttled";
            return false;
        }

        rejectionReason = string.Empty;
        return true;
    }

    [ExcludeFromCodeCoverage(Justification = "Queries live Godot AudioServer driver name.")]
    private static string TryReadAudioDriverName()
    {
        return AudioServer.GetDriverName() ?? string.Empty;
    }
}
