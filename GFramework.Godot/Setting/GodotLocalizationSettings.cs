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
public sealed class GodotLocalizationSettings : IResetApplyAbleSettings
{
    private readonly ISettingsModel _model;
    private readonly LocalizationMap _map;
    private readonly LocalizationSettingsOptions? _options;
    private readonly ILocalizationService? _localizationService;
    private readonly Action<string>? _applyGodotLocale;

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

    private GodotLocalizationSettings(
        ISettingsModel model,
        LocalizationMap localizationMap,
        LocalizationSettingsOptions? options,
        ILocalizationService? localizationService,
        Action<string>? applyGodotLocale)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        _map = localizationMap ?? throw new ArgumentNullException(nameof(localizationMap));
        _options = options;
        _localizationService = localizationService;
        _applyGodotLocale = applyGodotLocale ??
            (localizationService is null || localizationService is ITableLocalizationService
                ? TranslationServer.SetLocale
                : null);
    }

    /// <summary>
    ///     使用显式 <see cref="LocalizationSettingsOptions" /> 创建本地化设置应用器，
    ///     在不引入 3 参数可空构造重载歧义的前提下支持自定义默认语言回退与重置目标。
    /// </summary>
    /// <param name="model">设置数据模型。</param>
    /// <param name="localizationMap">语言显示名、locale 与框架语言码映射表。</param>
    /// <param name="options">可选的默认语言与受支持语言配置。</param>
    /// <param name="localizationService">可选统一本地化服务。</param>
    /// <param name="applyGodotLocale">可选 Godot 引擎 locale 回调。</param>
    /// <returns>配置了 <see cref="LocalizationSettingsOptions" /> 的本地化设置应用器实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="model" /> 或 <paramref name="localizationMap" /> 为空时抛出。</exception>
    public static GodotLocalizationSettings CreateWithOptions(
        ISettingsModel model,
        LocalizationMap localizationMap,
        LocalizationSettingsOptions? options,
        ILocalizationService? localizationService = null,
        Action<string>? applyGodotLocale = null) =>
        new(model, localizationMap, options, localizationService, applyGodotLocale);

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
