// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Localization;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Data;
using GFramework.Game.Setting;
using GFramework.Godot.Input;
using GFramework.Godot.Setting.Data;
using Microsoft.Extensions.Logging;

namespace GFramework.Godot.Setting;

/// <summary>
///     配置 <see cref="GodotSettings.CreateModel(GFramework.Core.Abstractions.Storage.IStorage, GFramework.Core.Abstractions.Serializer.IRuntimeTypeSerializer, string, GFramework.Game.Abstractions.Runtime.IGameDispatcher, GodotSettingsOptions)" />
///     的可扩展选项对象，统一聚合单文件仓库备份/迁移/损坏写保护策略、各 Godot 原生应用器与自定义领域配置节注册回调。
/// </summary>
public sealed class GodotSettingsOptions
{
    /// <summary>
    ///     获取或设置可选的设置节位置定位器；为空时默认使用 <see cref="DefaultSettingsLocationProvider" />。
    /// </summary>
    public IDataLocationProvider? Locations
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置覆盖写入统一设置文件前是否自动保留上一份备份快照（默认 <see langword="false" />）。
    /// </summary>
    public bool AutoBackup
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置底层统一设置仓库是否发布加载/保存/删除观察事件（默认 <see langword="false" />）。
    /// </summary>
    public bool EnableEvents
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置在统一设置文件（含备份）损坏或读取失败时，仓库与模型是否自动进入只读保护锁存态，
    ///     以防止默认内存设置覆盖磁盘原文件（默认 <see langword="false" />）。
    /// </summary>
    public bool LatchReadOnlyOnCorruptLoad
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置在设置模型初始化加载失败时是否自动启用写保护锁存并保留内存默认值继续运行（默认 <see langword="false" />）。
    ///     当 <see cref="LatchReadOnlyOnCorruptLoad" /> 为 <see langword="true" /> 时，模型也会自动启用写保护。
    /// </summary>
    public bool ProtectExistingFileOnLoadFailure
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置统一设置文档的目标架构版本号（必须大于等于 <c>1</c>，默认 <c>1</c>）。
    /// </summary>
    public int TargetVersion { get; init; } = 1;

    /// <summary>
    ///     获取或设置可选的统一设置文档版本迁移有向图。
    /// </summary>
    public SaveMigrationGraph? MigrationGraph
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的默认防抖合并写盘间隔；为空时保留 <see cref="SettingsModel{TRepository}" /> 默认值（250ms）。
    /// </summary>
    public TimeSpan? DebounceInterval
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的设置模型与仓库日志记录器。
    /// </summary>
    public ILogger? Logger
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的设置生命周期观察事件回调。
    /// </summary>
    public Action<object>? PublishEvent
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的音频总线映射；非空时自动注册 <see cref="GodotAudioSettings" />。
    /// </summary>
    public AudioBusMap? Audio
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的语言显示名与引擎 locale 映射表；非空时自动注册 <see cref="GodotLocalizationSettings" />。
    /// </summary>
    public LocalizationMap? LocalizationMap
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的统一本地化服务（与 <see cref="LocalizationMap" /> 配合使用）。
    /// </summary>
    public ILocalizationService? LocalizationService
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的本地化默认语言与受支持语言列表配置；配置后通过
    ///     <see cref="GodotLocalizationSettings.CreateWithOptions" /> 注册应用器并同步 <see cref="LocalizationSettings" /> 默认语言。
    /// </summary>
    public LocalizationSettingsOptions? LocalizationOptions
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的 Godot 引擎 locale 应用回调（与 <see cref="LocalizationMap" /> 配合使用）。
    /// </summary>
    public Action<string>? ApplyGodotLocale
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的输入绑定存储；非空时自动注册 <see cref="GodotInputBindingsSettings" />。
    ///     若本属性为空但提供了 <see cref="DefaultBindingsSnapshot" />，将自动创建基于默认快照的 <see cref="GFramework.Game.Input.InputBindingStore" />。
    /// </summary>
    public IInputBindingStore? Input
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的作用域保护选项，用于保护内置 UI 动作不被输入覆盖或重置误改。
    /// </summary>
    public ScopedInputBindingsApplicatorOptions? ScopedInputOptions
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的自定义默认输入绑定快照：
    ///     当 <see cref="Input" /> 为空时用于构建默认 <see cref="GFramework.Game.Input.InputBindingStore" />；
    ///     当 <see cref="Input" /> 非空时先通过 <see cref="IInputBindingStore.MergeSnapshot" /> 非破坏性合并基线动作。
    /// </summary>
    public InputBindingSnapshot? DefaultBindingsSnapshot
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置当由 <see cref="DefaultBindingsSnapshot" /> 自动创建 <see cref="GFramework.Game.Input.InputBindingStore" /> 时使用的可选重绑选项。
    /// </summary>
    public InputRebindOptions? InputRebindOptions
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的显示与窗口设置选项；非空时自动注册 <see cref="GodotGraphicsSettings" />。
    /// </summary>
    public GodotGraphicsSettingsOptions? Graphics
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置是否显式注册 <see cref="GodotAccessibilitySettings" />（当 <see cref="AccessibilityCallback" /> 非空时自动为真）。
    /// </summary>
    public bool RegisterAccessibility
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的无障碍设置宿主扩展回调；非空时自动注册 <see cref="GodotAccessibilitySettings" />。
    /// </summary>
    public Action<AccessibilitySettings>? AccessibilityCallback
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的模型扩展注册回调，便于宿主在初始化前追加自定义设置节与领域应用器。
    /// </summary>
    public Action<SettingsModel<UnifiedSettingsDataRepository>>? ConfigureModel
    {
        get;
        init;
    }
}
