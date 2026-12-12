// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Serializer;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Data;
using GFramework.Game.Setting;
using GFramework.Godot.Localization;
using GFramework.Godot.Setting.Data;

namespace GFramework.Godot.Setting;

/// <summary>组合单文件设置与选定的原生应用器。调用方负责初始化和释放存储。</summary>
public static class GodotSettings
{
    /// <summary>仅登记显式选择的应用器，允许调用者追加领域设置后再启动系统。</summary>
    public static SettingsModel<UnifiedSettingsDataRepository> CreateModel(IStorage storage,
        IRuntimeTypeSerializer serializer, string path, IGameDispatcher dispatcher,
        IDataLocationProvider? locations = null, AudioBusMap? audio = null,
        (LocalizationMap Map, GodotLocalizationService Service)? localization = null,
        IInputBindingStore? input = null, GodotGraphicsSettingsOptions? graphics = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(dispatcher);
        var repository = new UnifiedSettingsDataRepository(storage, serializer,
            new DataRepositoryOptions { BasePath = string.Empty, AutoBackup = false, EnableEvents = false }, path);
        var model = new SettingsModel<UnifiedSettingsDataRepository>(
            locations ?? new DefaultSettingsLocationProvider(), repository, dispatcher: dispatcher);
        if (audio is not null)
        {
            model.RegisterApplicator(new GodotAudioSettings(model, audio));
        }

        if (localization is { } locale)
        {
            model.RegisterApplicator(new GodotLocalizationSettings(model, locale.Map, locale.Service));
        }

        if (input is not null)
        {
            model.RegisterApplicator(new GodotInputBindingsSettings(model, input));
        }

        if (graphics is not null)
        {
            model.RegisterApplicator(new GodotGraphicsSettings(model, graphics));
        }

        return model;
    }
}
