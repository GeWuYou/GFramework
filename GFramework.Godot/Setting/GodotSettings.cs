// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Localization;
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
    /// <param name="storage">由宿主持有的可序列化存储。</param>
    /// <param name="serializer">与存储兼容的序列化器。</param>
    /// <param name="path">设置文档键。</param>
    /// <param name="dispatcher">原生线程调度器。</param>
    /// <param name="locations">可选的配置节定位器。</param>
    /// <param name="audio">音量映射。</param>
    /// <param name="localization">语言映射和本地化服务。</param>
    /// <param name="input">输入绑定存储。</param>
    /// <param name="graphics">显示设置选项。</param>
    /// <returns>未初始化的模型，注册领域应用器后再初始化。</returns>
    /// <exception cref="ArgumentNullException">存储、序列化器、路径或调度器为空引用。</exception>
    /// <exception cref="ArgumentException">设置路径为空白。</exception>
    /// <remarks>在组合根创建并长期复用，宿主负责在停止保存操作后释放存储，模型不接管原生节点。</remarks>
    public static SettingsModel<UnifiedSettingsDataRepository> CreateModel(IStorage storage,
        IRuntimeTypeSerializer serializer, string path, IGameDispatcher dispatcher,
        IDataLocationProvider? locations = null, AudioBusMap? audio = null,
        (LocalizationMap Map, ILocalizationService Service)? localization = null,
        IInputBindingStore? input = null, GodotGraphicsSettingsOptions? graphics = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(dispatcher);
        var repository = new UnifiedSettingsDataRepository(storage, serializer,
            new DataRepositoryOptions { BasePath = string.Empty, AutoBackup = false, EnableEvents = false }, path);
        var model = new SettingsModel<UnifiedSettingsDataRepository>(
            locations ?? new DefaultSettingsLocationProvider(), repository, dispatcher: dispatcher, ownedResource: repository);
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
