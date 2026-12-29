// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Setting;

namespace GFramework.Game.Setting.Events;

/// <summary>
///     表示设置应用完成事件
/// </summary>
/// <typeparam name="T">设置应用器类型，必须实现 <see cref="IApplyAbleSettings" /> 接口</typeparam>
public class SettingsAppliedEvent<T>(T settings, bool success, Exception? error = null) : ISettingsChangedEvent
    where T : IApplyAbleSettings
{
    /// <summary>
    ///     获取类型化的设置应用器实例
    /// </summary>
    public T TypedSettings { get; } = settings;

    /// <summary>
    ///     获取设置应用是否成功的状态
    /// </summary>
    public bool Success { get; } = success;

    /// <summary>
    ///     获取设置应用过程中发生的错误异常（如果有的话）
    /// </summary>
    public Exception? Error { get; } = error;

    /// <summary>
    ///     获取设置类型的Type信息
    /// </summary>
    public Type SettingsType => typeof(T);

    /// <summary>
    ///     获取应用的设置实例
    /// </summary>
    public object? Settings => TypedSettings;

    /// <summary>
    ///     获取设置变更的时间戳（UTC时间）
    /// </summary>
    public DateTime ChangedAt { get; } = DateTime.UtcNow;
}
