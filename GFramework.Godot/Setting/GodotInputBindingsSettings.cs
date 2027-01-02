// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Godot.Input;

namespace GFramework.Godot.Setting;

/// <summary>
///     Godot 输入绑定设置应用器，将 <see cref="InputBindingsSettings" /> 中的主绑定差量覆盖同步到
///     <see cref="IInputBindingStore" />（如 <c>GodotInputBindingStore</c>），并支持反向抓取当前覆盖以供持久化。
/// </summary>
public sealed class GodotInputBindingsSettings : IResetApplyAbleSettings
{
    private readonly ISettingsModel _model;
    private readonly IInputBindingStore _bindingStore;
    private readonly ScopedInputBindingsApplicator? _scopedApplicator;

    /// <summary>
    ///     使用设置模型与输入绑定存储初始化输入绑定设置应用器。
    /// </summary>
    /// <param name="model">设置模型，提供 <see cref="InputBindingsSettings" /> 持久化数据访问。</param>
    /// <param name="bindingStore">目标输入绑定存储实例。</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="model" /> 或 <paramref name="bindingStore" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    public GodotInputBindingsSettings(ISettingsModel model, IInputBindingStore bindingStore)
        : this(model, bindingStore, scopeOptions: null)
    {
    }

    /// <summary>
    ///     使用设置模型、输入绑定存储与可选的作用域保护选项初始化输入绑定设置应用器，
    ///     启用作用域选项时自动保护 <c>ui_accept</c> 等内置动作不被覆盖或清空。
    /// </summary>
    /// <param name="model">设置模型，提供 <see cref="InputBindingsSettings" /> 持久化数据访问。</param>
    /// <param name="bindingStore">目标输入绑定存储实例。</param>
    /// <param name="scopeOptions">可选作用域保护选项；非空时通过 <see cref="ScopedInputBindingsApplicator" /> 过滤并保护受限动作。</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="model" /> 或 <paramref name="bindingStore" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    public GodotInputBindingsSettings(
        ISettingsModel model,
        IInputBindingStore bindingStore,
        ScopedInputBindingsApplicatorOptions? scopeOptions)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        _bindingStore = bindingStore ?? throw new ArgumentNullException(nameof(bindingStore));
        _scopedApplicator = scopeOptions is null
            ? null
            : new ScopedInputBindingsApplicator(_bindingStore, scopeOptions);
        Data = _model.GetData<InputBindingsSettings>();
    }

    /// <summary>
    ///     获取该应用器绑定的底层输入绑定存储。
    /// </summary>
    public IInputBindingStore BindingStore => _bindingStore;

    /// <summary>
    ///     获取可选的作用域保护应用器（仅在构造时配置了 <see cref="ScopedInputBindingsApplicatorOptions" /> 时非空）。
    /// </summary>
    public ScopedInputBindingsApplicator? ScopedApplicator => _scopedApplicator;

    /// <inheritdoc />
    public ISettingsData Data
    {
        get;
    }

    /// <inheritdoc />
    public Type DataType { get; } = typeof(InputBindingsSettings);

    /// <summary>
    ///     将模型中的 <see cref="InputBindingsSettings.Overrides" /> 应用到关联的输入绑定存储。
    /// </summary>
    /// <param name="cancellationToken">在写入存储前响应取消请求的令牌。</param>
    /// <returns>已完成的异步任务。</returns>
    public Task ApplyAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var settings = _model.GetData<InputBindingsSettings>();
        var overrides = settings.Overrides is null
            ? new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal)
            : new Dictionary<string, InputBindingDescriptor>(settings.Overrides, StringComparer.Ordinal);
        if (_scopedApplicator is not null)
        {
            _ = _scopedApplicator.ApplyOverrides(overrides);
        }
        else
        {
            _bindingStore.ApplyOverrides(overrides);
        }

        if (_bindingStore is GodotInputBindingStore { RebindOptions: GodotInputRebindOptions { AppendPhysicalKeyFallbackForLogicalKeys: true } } godotStore)
        {
            _ = godotStore.EnsurePhysicalKeyFallbacks(
                _scopedApplicator is null ? null : _scopedApplicator.IsActionInScope);
        }

        return Task.CompletedTask;
    }

    /// <summary>
    ///     从底层 <see cref="IInputBindingStore" /> 导出当前主绑定覆盖（单键模式包含仅移除次键的修改）并回写至模型数据，
    ///     便于随后调用 <see cref="ISettingsModel.RequestSaveAsync" /> 或 <see cref="ISettingsModel.SaveAllAsync" /> 持久化。
    /// </summary>
    public void SyncFromStore()
    {
        var settings = _model.GetData<InputBindingsSettings>();
        var exported = _bindingStore.ExportOverrides();
        settings.Overrides.Clear();
        foreach (var pair in exported)
        {
            settings.Overrides[pair.Key] = pair.Value;
        }
    }

    /// <summary>
    ///     清空模型中的输入绑定覆盖以恢复默认值。
    /// </summary>
    public void Reset()
    {
        _model.GetData<InputBindingsSettings>().Reset();
    }
}
