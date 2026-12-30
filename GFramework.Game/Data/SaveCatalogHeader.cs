// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Data;

/// <summary>
///     表示多槽位存档目录的可选头部元数据，用于随目录索引一并持久化格式版本、当前活跃槽位与扩展键值元数据。
/// </summary>
public sealed class SaveCatalogHeader
{
    /// <summary>
    ///     获取或设置目录头部的格式版本号（默认 <c>1</c>）。
    /// </summary>
    public int FormatVersion { get; set; } = 1;

    /// <summary>
    ///     获取或设置最近活跃或选中的槽位标识（可选）。
    /// </summary>
    public string? ActiveSlotId
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置目录头部最近一次更新的 UTC 时间戳（可选）。
    /// </summary>
    public DateTimeOffset? UpdatedAtUtc
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置自定义扩展元数据键值表（按序比较键名）。
    /// </summary>
    public IDictionary<string, string> Metadata { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>
    ///     创建当前目录头部的深拷贝副本，避免调用方修改影响存储器内部快照。
    /// </summary>
    /// <returns>独立的 <see cref="SaveCatalogHeader" /> 副本。</returns>
    public SaveCatalogHeader Clone()
    {
        var copy = new SaveCatalogHeader
        {
            FormatVersion = FormatVersion,
            ActiveSlotId = ActiveSlotId,
            UpdatedAtUtc = UpdatedAtUtc,
            Metadata = new Dictionary<string, string>(StringComparer.Ordinal),
        };

        if (Metadata is not null)
        {
            foreach (var kvp in Metadata)
            {
                copy.Metadata[kvp.Key] = kvp.Value;
            }
        }

        return copy;
    }
}
