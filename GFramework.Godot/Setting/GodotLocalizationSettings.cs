// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Localization;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Godot.Setting.Data;

namespace GFramework.Godot.Setting;

/// <summary>
///     将持久化的语言设置同步应用到统一的 <see cref="ILocalizationService" /> 与可选的 Godot 引擎语言回调。
/// </summary>
/// <remarks>
///     使用设置模型、语言映射表与可选 <see cref="LocalizationSettingsOptions" /> 初始化本地化设置应用器，
///     支持项目自定义默认语言回退与重置目标同时保持无参/既有构造行为完全不变。
/// </remarks>
/// <param name="model">设置数据模型。</param>
/// <param name="localizationMap">语言显示名、locale 与框架语言码映射表。</param>
/// <param name="options">可选的默认语言与受支持语言配置。</param>
/// <param name="localizationService">可选统一本地化服务。</param>
/// <param name="applyGodotLocale">可选 Godot 引擎 locale 回调。</param>
/// <exception cref="ArgumentNullException"><paramref name="model" /> 或 <paramref name="localizationMap" /> 为空时抛出。</exception>
public sealed class GodotLocalizationSettings(
    ISettingsModel model,
    LocalizationMap localizationMap,
    LocalizationSettingsOptions? options,
    ILocalizationService? localizationService = null,
    Action<string>? applyGodotLocale = null) : IResetApplyAbleSettings
{
    private readonly ISettingsModel _model = model ?? throw new ArgumentNullException(nameof(model));
    private readonly LocalizationMap _map = localizationMap ?? throw new ArgumentNullException(nameof(localizationMap));
    private readonly LocalizationSettingsOptions? _options = options;
    private readonly ILocalizationService? _localizationService = localizationService;
    private readonly Action<string>? _applyGodotLocale = applyGodotLocale ??
            (localizationService is null || localizationService is ITableLocalizationService
                ? TranslationServer.SetLocale
                : null);

    /// <summary>
    ///     使用设置模型、语言映射表、可选统一本地化服务与可选 Godot 语言回调初始化本地化设置应用器。
    /// </summary>
    /// <param name="model">设置数据模型。</param>
    /// <param name="localizationMap">语言显示名、locale 与框架语言码映射表。</param>
    /// <param name="localizationService">
    ///     可选统一本地化服务；传入 <see cref="ITableLocalizationService" /> 时按框架语言码同步，
    ///     其余实现（如 <see cref="Localization.GodotLocalizationService" />）按 Godot locale 同步。
    /// </param>
    /// <param name="applyGodotLocale">
    ///     可选 Godot 引擎 locale 回调；当 <paramref name="localizationService" /> 为空或为表级后端且未显式提供时默认回退到
    ///     <see cref="TranslationServer.SetLocale" />。
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="model" /> 或 <paramref name="localizationMap" /> 为空时抛出。</exception>
    public GodotLocalizationSettings(
        ISettingsModel model,
        LocalizationMap localizationMap,
        ILocalizationService? localizationService = null,
        Action<string>? applyGodotLocale = null)
        : this(model, localizationMap, options: null, localizationService, applyGodotLocale)
    {
    }

    /// <summary>
    ///     获取已绑定的统一本地化服务（若构造时提供）。
    /// </summary>
    public ILocalizationService? LocalizationService => _localizationService;

    /// <summary>
    ///     获取可选的本地化设置配置选项（未提供时为 <see langword="null" />）。
    /// </summary>
    public LocalizationSettingsOptions? Options => _options;

    /// <inheritdoc />
    public ISettingsData Data => _model.GetData<LocalizationSettings>();

    /// <inheritdoc />
    public Type DataType => typeof(LocalizationSettings);

    /// <inheritdoc />
    public Task ApplyAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var language = _model.GetData<LocalizationSettings>().Language;
        var fallback = _options is not null
            ? _options.ResolveDefaultLanguage()
            : _localizationService?.NormalizeLocale(locale: null);
        var godotLocale = _map.ResolveGodotLocale(language, fallback);

        _applyGodotLocale?.Invoke(godotLocale);
        if (_localizationService is ITableLocalizationService tableService)
        {
            _ = tableService.SetLocale(_map.ResolveFrameworkLanguage(language, fallback));
        }
        else if (_localizationService is not null)
        {
            _ = _localizationService.SetLocale(godotLocale);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Reset()
    {
        var data = _model.GetData<LocalizationSettings>();
        data.Reset();
        if (_options is not null)
        {
            data.Language = _options.ResolveDefaultLanguage();
        }
    }
}
