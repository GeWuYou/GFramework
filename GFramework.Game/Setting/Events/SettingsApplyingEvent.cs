// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Setting;

namespace GFramework.Game.Setting.Events;

/// <summary>
///     表示设置应用事件的泛型类
/// </summary>
/// <typeparam name="T">设置应用器类型，必须实现 <see cref="IApplyAbleSettings" /> 接口</typeparam>
public class SettingsApplyingEvent<T>(T settings) : ISettingsChangedEvent
    where T : IApplyAbleSettings
{
    /// <summary>
    ///     获取类型化的设置对象
    /// </summary>
    public T TypedSettings { get; } = settings;

    /// <summary>
    ///     获取设置类型的Type信息
    /// </summary>
    public Type SettingsType => typeof(T);

    /// <summary>
    ///     获取设置实例
    /// </summary>
    public object? Settings => TypedSettings;

    /// <summary>
    ///     获取设置变更的时间戳
    /// </summary>
    public DateTime ChangedAt { get; } = DateTime.UtcNow;
}
