// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Godot.Setting.Data;
using Godot;
using Microsoft.Extensions.Logging;

namespace GFramework.Godot.Setting;

/// <summary>
///     Godot 音频设置应用器，用于将 <see cref="AudioSettings" /> 应用到 Godot 音频总线。
/// </summary>
/// <remarks>
///     支持单总线与多音效总线映射（<see cref="AudioBusMap.SfxTargets" />）、每总线基准增益偏移（<see cref="AudioBusTarget.BaseDb" />）、
///     可配置静音底噪分贝（<see cref="AudioBusMap.SilentDb" />）以及通过标准 <see cref="ILogger" /> 记录缺失总线诊断。
/// </remarks>
public class GodotAudioSettings : IResetApplyAbleSettings
{
    private static readonly Lock StaticMuteLock = new();
    private static readonly HashSet<int> StaticOwnedMutedBuses = [];
    private readonly ISettingsModel _model;
    private readonly AudioBusMap _audioBusMap;
    private readonly IGodotAudioBackend _backend;
    private readonly ILogger? _logger;
    private readonly Action<string>? _fallbackWarning;
    private readonly HashSet<int> _ownedMutedBuses = [];
    private bool _isWindowFocused = true;

    /// <summary>
    ///     使用默认的 Godot 音频后端初始化音频设置应用器。
    /// </summary>
    /// <param name="model">设置模型对象，提供音频设置数据访问。</param>
    /// <param name="audioBusMap">音频总线映射对象，定义总线名称、基准分贝偏移与静音阈值。</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="model" /> 或 <paramref name="audioBusMap" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    public GodotAudioSettings(ISettingsModel model, AudioBusMap audioBusMap)
        : this(model, audioBusMap, new GodotAudioServerBackend(), logger: null, fallbackWarning: GD.PushWarning)
    {
    }

    /// <summary>
    ///     使用默认的 Godot 音频后端与可选标准日志记录器初始化音频设置应用器。
    /// </summary>
    /// <param name="model">设置模型对象，提供音频设置数据访问。</param>
    /// <param name="audioBusMap">音频总线映射对象，定义总线名称、基准分贝偏移与静音阈值。</param>
    /// <param name="logger">可选标准日志记录器；为 <see langword="null" /> 时回退使用 <see cref="GD.PushWarning(string)" />。</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="model" /> 或 <paramref name="audioBusMap" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    public GodotAudioSettings(
        ISettingsModel model,
        AudioBusMap audioBusMap,
        ILogger<GodotAudioSettings>? logger)
        : this(model, audioBusMap, new GodotAudioServerBackend(), logger, fallbackWarning: logger is null ? GD.PushWarning : null)
    {
    }

    /// <summary>
    ///     使用可替换的音频后端初始化音频设置应用器（用于单元测试）。
    /// </summary>
    /// <param name="model">设置模型对象。</param>
    /// <param name="audioBusMap">音频总线映射配置。</param>
    /// <param name="backend">音频总线后端实现。</param>
    /// <param name="logger">可选日志记录器。</param>
    /// <param name="fallbackWarning">未注入日志器时使用的缺失总线警告回退回调。</param>
    internal GodotAudioSettings(
        ISettingsModel model,
        AudioBusMap audioBusMap,
        IGodotAudioBackend backend,
        ILogger? logger = null,
        Action<string>? fallbackWarning = null)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        _audioBusMap = audioBusMap ?? throw new ArgumentNullException(nameof(audioBusMap));
        _backend = backend ?? throw new ArgumentNullException(nameof(backend));
        _logger = logger;
        _fallbackWarning = logger is null ? fallbackWarning : null;
        Data = _model.GetData<AudioSettings>();
    }

    /// <summary>
    ///     应用音频设置到 Godot 音频系统。
    /// </summary>
    /// <param name="cancellationToken">Cancels before applying native changes.</param>
    /// <returns>已完成的任务；该实现只执行同步音频总线更新。</returns>
    public Task ApplyAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ApplyCore(_model.GetData<AudioSettings>(), _audioBusMap, _backend, _logger, _fallbackWarning, _isWindowFocused, _ownedMutedBuses);
        return Task.CompletedTask;
    }

    /// <summary>
    ///     更新宿主窗口焦点状态并立即重新合成主总线静音状态（用于支持 <see cref="AudioSettings.MuteWhenUnfocused" />）。
    /// </summary>
    /// <param name="focused">宿主窗口当前是否处于焦点状态。</param>
    public void SetWindowFocused(bool focused)
    {
        if (_isWindowFocused == focused)
        {
            return;
        }

        _isWindowFocused = focused;
        ApplyMasterBus(_model.GetData<AudioSettings>(), _audioBusMap, _backend, _logger, _fallbackWarning, _isWindowFocused, _ownedMutedBuses);
    }

    /// <summary>在原生线程直接应用已有设置数据，无需创建设置模型。</summary>
    /// <param name="data">待应用的音量。</param>
    /// <param name="map">原生总线及增益映射。</param>
    /// <exception cref="ArgumentNullException">音频数据或总线映射为空引用。</exception>
    public static void Apply(AudioSettings data, AudioBusMap map)
    {
        Apply(data, map, isWindowFocused: true);
    }

    /// <summary>在原生线程直接应用已有设置数据与窗口焦点状态，无需创建设置模型。</summary>
    /// <param name="data">待应用的音量与静音偏好。</param>
    /// <param name="map">原生总线及增益映射。</param>
    /// <param name="isWindowFocused">宿主窗口当前是否持有输入焦点。</param>
    /// <exception cref="ArgumentNullException">音频数据或总线映射为空引用。</exception>
    public static void Apply(AudioSettings data, AudioBusMap map, bool isWindowFocused)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(map);
        lock (StaticMuteLock)
        {
            ApplyCore(data, map, new GodotAudioServerBackend(), logger: null, GD.PushWarning, isWindowFocused, StaticOwnedMutedBuses);
        }
    }

    private static void ApplyCore(
        AudioSettings settings,
        AudioBusMap map,
        IGodotAudioBackend backend,
        ILogger? logger,
        Action<string>? fallbackWarning,
        bool isWindowFocused,
        HashSet<int> ownedMutedBuses)
    {
        ApplyMasterBus(settings, map, backend, logger, fallbackWarning, isWindowFocused, ownedMutedBuses);
        var bgmTargets = map.GetEffectiveBgmTargets();
        foreach (var target in bgmTargets)
        {
            ApplyBusTarget(map, backend, logger, fallbackWarning, target, settings.BgmVolume, forceMute: false, warnIfMissing: true, ownedMutedBuses);
        }

        var sfxTargets = map.GetEffectiveSfxTargets();
        foreach (var target in sfxTargets)
        {
            ApplyBusTarget(map, backend, logger, fallbackWarning, target, settings.SfxVolume, forceMute: false, warnIfMissing: true, ownedMutedBuses);
        }

        if (!string.IsNullOrWhiteSpace(map.Ui) &&
            !ContainsBusName(sfxTargets, map.Ui) &&
            !ContainsBusName(bgmTargets, map.Ui))
        {
            ApplyBusTarget(map, backend, logger, fallbackWarning, new AudioBusTarget(map.Ui, map.UiBaseDb), settings.UiVolume, forceMute: false, warnIfMissing: false, ownedMutedBuses);
        }

        if (map.ManageAmbientBus &&
            !string.IsNullOrWhiteSpace(map.Ambient) &&
            !string.Equals(map.Ambient, map.Master, StringComparison.Ordinal) &&
            !string.Equals(map.Ambient, map.Ui, StringComparison.Ordinal) &&
            !ContainsBusName(bgmTargets, map.Ambient) &&
            !ContainsBusName(sfxTargets, map.Ambient))
        {
            var ambientIdx = backend.GetBusIndex(map.Ambient);
            var masterIdx = string.IsNullOrWhiteSpace(map.Master) ? -1 : backend.GetBusIndex(map.Master);
            if (ambientIdx >= 0 && ambientIdx != masterIdx)
            {
                ApplyBusTarget(map, backend, logger, fallbackWarning, new AudioBusTarget(map.Ambient, map.AmbientBaseDb), settings.AmbientVolume, forceMute: false, warnIfMissing: false, ownedMutedBuses);
            }
        }
    }

    private static bool ContainsBusName(IReadOnlyList<AudioBusTarget> targets, string busName)
    {
        for (var i = 0; i < targets.Count; i++)
        {
            if (string.Equals(targets[i].Name, busName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static void ApplyMasterBus(
        AudioSettings settings,
        AudioBusMap map,
        IGodotAudioBackend backend,
        ILogger? logger,
        Action<string>? fallbackWarning,
        bool isWindowFocused,
        HashSet<int> ownedMutedBuses)
    {
        var forceMute = settings.MasterMuted || (!isWindowFocused && settings.MuteWhenUnfocused);
        ApplyBusTarget(
            map,
            backend,
            logger,
            fallbackWarning,
            new AudioBusTarget(map.Master, map.MasterBaseDb),
            settings.MasterVolume,
            forceMute,
            warnIfMissing: true,
            ownedMutedBuses);
    }

    /// <summary>
    ///     重置音频设置为默认值。
    /// </summary>
    public void Reset()
    {
        _model.GetData<AudioSettings>().Reset();
    }

    /// <summary>
    ///     获取音频设置的数据对象。
    ///     该属性提供对音频设置数据的只读访问。
    /// </summary>
    public ISettingsData Data
    {
        get;
    }

    /// <summary>
    ///     获取音频设置数据的类型。
    ///     该属性返回音频设置数据的具体类型信息。
    /// </summary>
    public Type DataType { get; } = typeof(AudioSettings);

    /// <summary>
    ///     根据线性音量、总线基准分贝偏移与静音阈值计算目标分贝值。
    /// </summary>
    /// <param name="linear">输入线性音量（期望范围 <c>0..1</c>）。</param>
    /// <param name="baseDb">总线基准分贝偏移（dB）。</param>
    /// <param name="silentDb">静音底噪下限（dB）。</param>
    /// <param name="silenceLinearThreshold">判定静音的线性音量阈值。</param>
    /// <returns>计算得到的分贝值，不低于 <paramref name="silentDb" />。</returns>
    internal static float ComputeVolumeDb(
        float linear,
        float baseDb,
        float silentDb,
        float silenceLinearThreshold)
    {
        var sanitized = float.IsNaN(linear) ? 0f : Math.Clamp(linear, 0f, 1f);
        var threshold = float.IsNaN(silenceLinearThreshold) || silenceLinearThreshold < 0f
            ? 0f
            : silenceLinearThreshold;
        if (sanitized <= threshold || sanitized <= 0f)
        {
            return silentDb;
        }

        var db = baseDb + (20f * MathF.Log10(sanitized));
        return MathF.Max(silentDb, db);
    }

    private static void ApplyBusTarget(
        AudioBusMap map,
        IGodotAudioBackend backend,
        ILogger? logger,
        Action<string>? fallbackWarning,
        AudioBusTarget target,
        float linear,
        bool forceMute,
        bool warnIfMissing,
        HashSet<int> ownedMutedBuses)
    {
        if (string.IsNullOrWhiteSpace(target.Name))
        {
            return;
        }

        var idx = backend.GetBusIndex(target.Name);
        if (idx < 0)
        {
            if (warnIfMissing)
            {
                if (logger is not null)
                {
                    if (logger.IsEnabled(LogLevel.Warning))
                    {
                        logger.LogWarning("Audio bus not found: {BusName}", target.Name);
                    }
                }
                else
                {
                    fallbackWarning?.Invoke($"Audio bus not found: {target.Name}");
                }
            }

            return;
        }

        var volumeDb = ComputeVolumeDb(
            linear,
            target.BaseDb,
            map.SilentDb,
            map.SilenceLinearThreshold);
        backend.SetBusVolumeDb(idx, volumeDb);

        var shouldMute = forceMute || (map.MuteBusWhenSilent && IsLinearSilent(linear, map.SilenceLinearThreshold));
        if (shouldMute)
        {
            if (!backend.IsBusMute(idx))
            {
                backend.SetBusMute(idx, mute: true);
                ownedMutedBuses.Add(idx);
            }
        }
        else if (ownedMutedBuses.Remove(idx))
        {
            backend.SetBusMute(idx, mute: false);
        }
    }

    private static bool IsLinearSilent(float linear, float silenceLinearThreshold)
    {
        var sanitized = float.IsNaN(linear) ? 0f : Math.Clamp(linear, 0f, 1f);
        var threshold = float.IsNaN(silenceLinearThreshold) || silenceLinearThreshold < 0f
            ? 0f
            : silenceLinearThreshold;
        return sanitized <= threshold || sanitized <= 0f;
    }
}
