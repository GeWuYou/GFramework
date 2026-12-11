// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;

namespace GFramework.Game.Abstractions.Setting.Data;

/// <summary>
///     输入键位差量覆盖设置数据，用于将玩家自定义的快捷键覆盖接入统一设置模型持久化。
/// </summary>
/// <remarks>
///     该类型实现 <see cref="ICloneable" />，确保在后台异步保存设置时向仓储提供独立的深拷贝字典快照。
/// </remarks>
public sealed class InputBindingsSettings : ISettingsData, ICloneable
{
    /// <summary>
    ///     获取或设置动作名称到自定义主绑定描述的差量覆盖字典。
    /// </summary>
    public IDictionary<string, InputBindingDescriptor> Overrides
    {
        get;
        set;
    } = new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal);

    /// <summary>
    ///     获取设置数据的版本号。
    /// </summary>
    public int Version { get; private set; } = 1;

    /// <summary>
    ///     获取设置数据最后修改时间。
    /// </summary>
    public DateTime LastModified { get; private set; } = DateTime.UtcNow;

    /// <summary>
    ///     清空所有自定义键位覆盖，恢复为默认键位状态。
    /// </summary>
    public void Reset()
    {
        Overrides ??= new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal);
        Overrides.Clear();
    }

    /// <summary>
    ///     从指定设置数据源复制键位覆盖与版本元数据。
    /// </summary>
    /// <param name="source">源设置数据实例。</param>
    public void LoadFrom(ISettingsData source)
    {
        if (source is not InputBindingsSettings other)
        {
            return;
        }

        var copy = new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal);
        if (other.Overrides is not null)
        {
            foreach (var pair in other.Overrides)
            {
                if (!string.IsNullOrWhiteSpace(pair.Key) && pair.Value is not null)
                {
                    copy[pair.Key] = pair.Value;
                }
            }
        }

        Overrides = copy;
        Version = other.Version;
        LastModified = other.LastModified;
    }

    /// <summary>
    ///     创建脱离当前实例字典引用的独立快照副本。
    /// </summary>
    /// <returns>新的 <see cref="InputBindingsSettings" /> 副本。</returns>
    public object Clone()
    {
        var clone = new InputBindingsSettings();
        clone.LoadFrom(this);
        return clone;
    }
}
