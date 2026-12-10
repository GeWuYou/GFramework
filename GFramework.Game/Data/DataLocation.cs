// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Enums;

namespace GFramework.Game.Data;

/// <summary>
///     不可变的数据位置值对象，描述持久化键、存储介质类别、命名空间与扩展元数据。
/// </summary>
public sealed record DataLocation : IDataLocation
{
    /// <summary>
    ///     初始化一个数据位置描述。
    /// </summary>
    /// <param name="key">非空存储键。</param>
    /// <param name="kinds">存储介质类型，默认为本地存储。</param>
    /// <param name="namespace">可选命名空间或分区。</param>
    /// <param name="metadata">可选扩展元数据。</param>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或仅包含空白字符时抛出。</exception>
    public DataLocation(
        string key,
        StorageKinds kinds = StorageKinds.Local,
        string? @namespace = null,
        IReadOnlyDictionary<string, string>? metadata = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        Key = key;
        Kinds = kinds;
        Namespace = @namespace;
        Metadata = metadata;
    }

    /// <inheritdoc />
    public string Key
    {
        get;
    }

    /// <inheritdoc />
    public StorageKinds Kinds
    {
        get;
    }

    /// <inheritdoc />
    public string? Namespace
    {
        get;
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<string, string>? Metadata
    {
        get;
    }
}
