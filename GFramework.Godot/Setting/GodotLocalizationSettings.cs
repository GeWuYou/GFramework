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
public sealed class GodotLocalizationSettings(
    ISettingsModel model,
    LocalizationMap localizationMap,
    ILocalizationService? localizationService = null,
    Action<string>? applyGodotLocale = null) : IResetApplyAbleSettings
{
    private readonly ISettingsModel _model = model ?? throw new ArgumentNullException(nameof(model));
    private readonly LocalizationMap _map = localizationMap ?? throw new ArgumentNullException(nameof(localizationMap));
    private readonly ILocalizationService? _localizationService = localizationService;
    private readonly Action<string>? _applyGodotLocale = applyGodotLocale ??
        (localizationService is null || localizationService is ITableLocalizationService
            ? TranslationServer.SetLocale
            : null);

    /// <summary>
    ///     获取已绑定的统一本地化服务（若构造时提供）。
    /// </summary>
    public ILocalizationService? LocalizationService => _localizationService;

    /// <inheritdoc />
    public ISettingsData Data => _model.GetData<LocalizationSettings>();

    /// <inheritdoc />
    public Type DataType => typeof(LocalizationSettings);

    /// <inheritdoc />
    public Task ApplyAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var language = _model.GetData<LocalizationSettings>().Language;
        var fallback = _localizationService?.NormalizeLocale(locale: null);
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
    public void Reset() => _model.GetData<LocalizationSettings>().Reset();
}
