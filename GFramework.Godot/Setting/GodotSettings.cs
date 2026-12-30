// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Localization;
using GFramework.Core.Abstractions.Serializer;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Data;
using GFramework.Game.Input;
using GFramework.Game.Setting;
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
        return CreateModelWithOptions(
            storage,
            serializer,
            path,
            dispatcher,
            new GodotSettingsOptions
            {
                Locations = locations,
                Audio = audio,
                LocalizationMap = localization?.Map,
                LocalizationService = localization?.Service,
                Input = input,
                Graphics = graphics,
            });
    }

    /// <summary>
    ///     使用可扩展的 <see cref="GodotSettingsOptions" /> 组合单文件统一设置仓库、模型写保护/迁移策略与选定的 Godot 原生应用器。
    ///     采用独立方法名以避免与既有 <see cref="CreateModel" /> 中可空 <see cref="IDataLocationProvider" /> 参数重载产生调用歧义。
    /// </summary>
    /// <param name="storage">由宿主持有的可序列化存储。</param>
    /// <param name="serializer">与存储兼容的零反射运行时序列化器。</param>
    /// <param name="path">统一设置文档键（如 <c>user://settings.json</c>）。</param>
    /// <param name="dispatcher">原生线程调度器。</param>
    /// <param name="options">可选的扩展配置选项；为空时使用默认最小配置。</param>
    /// <returns>尚未调用 <see cref="SettingsModel{TRepository}.InitializeAsync" /> 的统一设置模型实例。</returns>
    /// <exception cref="ArgumentNullException">存储、序列化器或调度器为空引用时抛出。</exception>
    /// <exception cref="ArgumentException">设置路径为空白时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="GodotSettingsOptions.TargetVersion" /> 小于 <c>1</c> 或防抖间隔非法时抛出。</exception>
    public static SettingsModel<UnifiedSettingsDataRepository> CreateModelWithOptions(
        IStorage storage,
        IRuntimeTypeSerializer serializer,
        string path,
        IGameDispatcher dispatcher,
        GodotSettingsOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(serializer);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(dispatcher);

        var effective = options ?? new GodotSettingsOptions();
        var repositoryOptions = new DataRepositoryOptions
        {
            BasePath = string.Empty,
            AutoBackup = effective.AutoBackup,
            EnableEvents = effective.EnableEvents,
            LatchReadOnlyOnCorruptLoad = effective.LatchReadOnlyOnCorruptLoad,
        };
        var repository = new UnifiedSettingsDataRepository(
            storage,
            serializer,
            repositoryOptions,
            path,
            effective.MigrationGraph,
            effective.TargetVersion,
            effective.PublishEvent,
            effective.Logger);
        var model = new SettingsModel<UnifiedSettingsDataRepository>(
            effective.Locations ?? new DefaultSettingsLocationProvider(),
            repository,
            effective.Logger,
            effective.PublishEvent,
            dispatcher,
            ownedResource: repository)
        {
            ProtectExistingFileOnLoadFailure = effective.ProtectExistingFileOnLoadFailure || effective.LatchReadOnlyOnCorruptLoad,
        };

        if (effective.DebounceInterval is { } debounceInterval)
        {
            model.DebounceInterval = debounceInterval;
        }

        RegisterConfiguredApplicators(model, effective);
        effective.ConfigureModel?.Invoke(model);
        return model;
    }

    private static void RegisterConfiguredApplicators(
        SettingsModel<UnifiedSettingsDataRepository> model,
        GodotSettingsOptions options)
    {
        if (options.Audio is not null)
        {
            model.RegisterApplicator(new GodotAudioSettings(model, options.Audio));
        }

        if (options.LocalizationMap is not null)
        {
            if (options.LocalizationOptions is not null)
            {
                model.GetData<LocalizationSettings>().Language =
                    options.LocalizationOptions.ResolveDefaultLanguage();
            }

            var localization = options.LocalizationOptions is not null
                ? GodotLocalizationSettings.CreateWithOptions(
                    model,
                    options.LocalizationMap,
                    options.LocalizationOptions,
                    options.LocalizationService,
                    options.ApplyGodotLocale)
                : new GodotLocalizationSettings(
                    model,
                    options.LocalizationMap,
                    options.LocalizationService,
                    options.ApplyGodotLocale);
            model.RegisterApplicator(localization);
        }

        var inputStore = ResolveInputStore(options);
        if (inputStore is not null)
        {
            model.RegisterApplicator(new GodotInputBindingsSettings(model, inputStore, options.ScopedInputOptions));
        }

        if (options.Graphics is not null)
        {
            model.RegisterApplicator(new GodotGraphicsSettings(model, options.Graphics));
        }

        if (options.RegisterAccessibility || options.AccessibilityCallback is not null)
        {
            model.RegisterApplicator(new GodotAccessibilitySettings(model, options.AccessibilityCallback));
        }
    }

    private static IInputBindingStore? ResolveInputStore(GodotSettingsOptions options)
    {
        if (options.Input is not null)
        {
            if (options.DefaultBindingsSnapshot is not null)
            {
                if (options.Input is InputBindingStore concreteStore)
                {
                    concreteStore.MergeDefaultSnapshot(options.DefaultBindingsSnapshot);
                }
                else
                {
                    options.Input.MergeSnapshot(options.DefaultBindingsSnapshot);
                }
            }

            return options.Input;
        }

        return options.DefaultBindingsSnapshot is not null
            ? new InputBindingStore(options.DefaultBindingsSnapshot, options.InputRebindOptions)
            : null;
    }
}
