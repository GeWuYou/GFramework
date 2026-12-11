// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Localization;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Godot.Localization;
using GFramework.Godot.Setting.Data;

namespace GFramework.Godot.Setting;

/// <summary>Applies persisted language to Godot and an explicitly injected localization service or manager.</summary>
/// <param name="model">Settings data service.</param>
/// <param name="localizationMap">Display name to language-code mapping.</param>
/// <param name="manager">Optional framework localization manager.</param>
/// <param name="applyGodotLocale">Optional engine bridge, defaulting to <see cref="TranslationServer.SetLocale" />.</param>
/// <exception cref="ArgumentNullException"><paramref name="model" /> or <paramref name="localizationMap" /> is null.</exception>
public sealed class GodotLocalizationSettings(
    ISettingsModel model,
    LocalizationMap localizationMap,
    ILocalizationManager? manager = null,
    Action<string>? applyGodotLocale = null) : IResetApplyAbleSettings
{
    private readonly ISettingsModel _model = model ?? throw new ArgumentNullException(nameof(model));
    private readonly LocalizationMap _map = localizationMap ?? throw new ArgumentNullException(nameof(localizationMap));
    private readonly ILocalizationManager? _manager = manager;
    private readonly Action<string> _applyLocale = applyGodotLocale ?? TranslationServer.SetLocale;

    /// <summary>Creates a language applicator wired directly to a <see cref="GodotLocalizationService" /> so language changes update <see cref="TranslationServer" />, culture formatting, and <see cref="GodotLocalizationService.LocaleChanged" /> atomically.</summary>
    /// <param name="model">Settings data service.</param>
    /// <param name="localizationMap">Display name to language-code mapping.</param>
    /// <param name="localizationService">Godot runtime localization service synchronized when settings apply.</param>
    /// <param name="manager">Optional framework localization manager.</param>
    /// <exception cref="ArgumentNullException"><paramref name="model" />, <paramref name="localizationMap" />, or <paramref name="localizationService" /> is null.</exception>
    public GodotLocalizationSettings(
        ISettingsModel model,
        LocalizationMap localizationMap,
        GodotLocalizationService localizationService,
        ILocalizationManager? manager = null)
        : this(
            model,
            localizationMap,
            manager,
            CreateLocalizationServiceAction(localizationService))
    {
        LocalizationService = localizationService;
    }

    private static Action<string> CreateLocalizationServiceAction(GodotLocalizationService localizationService)
    {
        ArgumentNullException.ThrowIfNull(localizationService);
        return locale => _ = localizationService.SetLocale(locale);
    }

    /// <summary>Gets the wired <see cref="GodotLocalizationService" />, if constructed with one.</summary>
    public GodotLocalizationService? LocalizationService
    {
        get;
    }

    /// <inheritdoc />
    public Task ApplyAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var language = _model.GetData<LocalizationSettings>().Language;
        var fallback = LocalizationService?.NormalizeLocale(locale: null);
        _applyLocale(_map.ResolveGodotLocale(language, fallback));
        _manager?.SetLanguage(_map.ResolveFrameworkLanguage(language, fallback));
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Reset() => _model.GetData<LocalizationSettings>().Reset();
    /// <inheritdoc />
    public ISettingsData Data => _model.GetData<LocalizationSettings>();
    /// <inheritdoc />
    public Type DataType => typeof(LocalizationSettings);
}
