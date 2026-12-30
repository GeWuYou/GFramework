// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Storage;

namespace GFramework.Game.Storage;

/// <summary>
///     提供带有作用域前缀的全异步存储包装器，将所有键与目录路径统一拼接指定前缀后委托给底层 <see cref="IStorage" />。
/// </summary>
/// <param name="inner">内部的实际存储实现。</param>
/// <param name="prefix">用于所有键的前缀字符串；为空时透传原始键。</param>
/// <exception cref="ArgumentNullException"><paramref name="inner" /> 为 <see langword="null" /> 时抛出。</exception>
public sealed class ScopedStorage(IStorage inner, string prefix) : IScopedStorage
{
    private readonly string _prefix = prefix ?? string.Empty;

    /// <summary>
    ///     获取被包装的底层存储实例。
    /// </summary>
    private IStorage Inner
    {
        get;
    } = inner ?? throw new ArgumentNullException(nameof(inner));

    /// <inheritdoc />
    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) =>
        Inner.ExistsAsync(Key(key), cancellationToken);

    /// <inheritdoc />
    public Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken = default) =>
        Inner.ReadAsync<T>(Key(key), cancellationToken);

    /// <inheritdoc />
    public Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default) =>
        Inner.WriteAsync(Key(key), value, cancellationToken);

    /// <inheritdoc />
    public Task DeleteAsync(string key, CancellationToken cancellationToken = default) =>
        Inner.DeleteAsync(Key(key), cancellationToken);

    /// <inheritdoc />
    public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default) =>
        Inner.ReadSnapshotAsync(Key(key), cancellationToken);

    /// <inheritdoc />
    public Task WriteSnapshotAsync(
        string key,
        StorageSnapshot snapshot,
        CancellationToken cancellationToken = default) =>
        Inner.WriteSnapshotAsync(Key(key), snapshot, cancellationToken);

    /// <inheritdoc />
    public Task<bool> TryCreateSnapshotAsync(
        string key,
        StorageSnapshot snapshot,
        CancellationToken cancellationToken = default) =>
        Inner.TryCreateSnapshotAsync(Key(key), snapshot, cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "", CancellationToken cancellationToken = default) =>
        Inner.ListDirectoriesAsync(Key(path), cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> ListFilesAsync(string path = "", CancellationToken cancellationToken = default) =>
        Inner.ListFilesAsync(Key(path), cancellationToken);

    /// <inheritdoc />
    public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default) =>
        Inner.DirectoryExistsAsync(Key(path), cancellationToken);

    /// <inheritdoc />
    public Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default) =>
        Inner.CreateDirectoryAsync(Key(path), cancellationToken);

    /// <summary>
    ///     在当前作用域下创建一个嵌套子作用域存储实例。
    /// </summary>
    /// <param name="scope">新的子作用域名称。</param>
    /// <returns>新的作用域存储实例。</returns>
    public ScopedStorage Scope(string scope) => new(Inner, Key(scope));

    /// <summary>
    ///     解包所有嵌套的 <see cref="ScopedStorage" /> 层级，返回最底层存储实例与组合后的完整存储键。
    /// </summary>
    /// <param name="key">当前作用域内的相对存储键。</param>
    /// <returns>底层存储实例及其对应的组合存储键。</returns>
    internal (IStorage RootStorage, string FullKey) ResolveUnderlying(string key)
    {
        IStorage currentStorage = Inner;
        var currentKey = Key(key);
        while (currentStorage is ScopedStorage nested)
        {
            currentKey = nested.Key(currentKey);
            currentStorage = nested.Inner;
        }

        return (currentStorage, currentKey);
    }

    private string Key(string key) =>
        string.IsNullOrEmpty(_prefix)
            ? key
            : string.IsNullOrEmpty(key)
                ? _prefix
                : $"{_prefix}/{key}";
}
