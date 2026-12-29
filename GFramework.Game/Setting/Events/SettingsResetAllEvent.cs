// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Setting;

namespace GFramework.Game.Setting.Events;

/// <summary>
///     表示所有设置重置完成事件
/// </summary>
/// <param name="newSettings">重置后的所有设置</param>
public class SettingsResetAllEvent(IEnumerable<ISettingsData> newSettings) : ISettingsChangedEvent
{
    /// <summary>
    ///     获取重置后的所有设置
    /// </summary>
    public IReadOnlyCollection<ISettingsData> NewSettings { get; } = [.. newSettings];

    /// <summary>
    ///     获取设置类型，固定返回 <see cref="ISettingsData" />
    /// </summary>
    public Type SettingsType => typeof(ISettingsData);

    /// <summary>
    ///     获取设置实例，批量事件中返回 <see langword="null" />
    /// </summary>
    public object? Settings => null;

    /// <summary>
    ///     获取重置时间
    /// </summary>
    public DateTime ChangedAt { get; } = DateTime.UtcNow;
}
