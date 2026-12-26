// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Storage;

namespace GFramework.Game.Storage;

/// <summary>
///     提供带有作用域前缀的基础存储包装器，将所有键都加上指定的前缀。
/// </summary>
/// <remarks>
///     本类型仅实现 <see cref="IScopedStorage" />（即基础 <see cref="IStorage" /> 契约），
///     严格遵循里氏替换原则，绝不为不支持无损快照或排他创建的底层存储伪造
///     <see cref="IStorageBackup" /> 或 <see cref="IExclusiveSnapshotStorage" /> 能力。
///     若需保留底层存储的可选快照能力，请使用 <see cref="Create" /> 工厂方法，或直接构造
///     <see cref="BackupScopedStorage" /> / <see cref="ExclusiveBackupScopedStorage" />。
/// </remarks>
/// <remarks>
///     使用指定底层存储与键前缀初始化作用域存储包装器。
/// </remarks>
/// <param name="inner">内部的实际存储实现。</param>
/// <param name="prefix">用于所有键的前缀字符串；为空时透传原始键。</param>
/// <exception cref="ArgumentNullException"><paramref name="inner" /> 为 <see langword="null" /> 时抛出。</exception>
public class ScopedStorage(IStorage inner, string prefix) : IScopedStorage
{
    private readonly string _prefix = prefix ?? string.Empty;

    /// <summary>
    ///     获取被包装的底层存储实例。
    /// </summary>
    protected IStorage Inner
    {
        get;
    } = inner ?? throw new ArgumentNullException(nameof(inner));

    /// <summary>
    ///     根据底层存储实际实现的可选能力接口，创建精确匹配该能力集的作用域存储实例。
    /// </summary>
    /// <param name="inner">内部的实际存储实现。</param>
    /// <param name="prefix">用于所有键的前缀字符串。</param>
    /// <returns>
    ///     底层同时实现 <see cref="IStorageBackup" /> 与 <see cref="IExclusiveSnapshotStorage" /> 时返回
    ///     <see cref="ExclusiveBackupScopedStorage" />；仅实现 <see cref="IStorageBackup" /> 时返回
    ///     <see cref="BackupScopedStorage" />；否则返回仅暴露底层实际能力的作用域包装器。
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="inner" /> 为 <see langword="null" /> 时抛出。</exception>
    public static ScopedStorage Create(IStorage inner, string prefix)
    {
        ArgumentNullException.ThrowIfNull(inner);

        if (inner is IStorageBackup backup)
        {
            return inner is IExclusiveSnapshotStorage exclusive
                ? new ExclusiveBackupScopedStorage(inner, backup, exclusive, prefix)
                : new BackupScopedStorage(inner, backup, prefix);
        }

        if (inner is IExclusiveSnapshotStorage exclusiveOnly)
        {
            return new ExclusiveOnlyScopedStorage(inner, exclusiveOnly, prefix);
        }

        return new ScopedStorage(inner, prefix);
    }

    /// <summary>
    ///     检查指定键是否存在。
    /// </summary>
    /// <param name="key">要检查的键。</param>
    /// <returns>如果键存在则返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    public bool Exists(string key)
    {
        return Inner.Exists(Key(key));
    }

    /// <summary>
    ///     异步检查指定键是否存在。
    /// </summary>
    /// <param name="key">要检查的键。</param>
    /// <returns>如果键存在则返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    public Task<bool> ExistsAsync(string key)
    {
        return Inner.ExistsAsync(Key(key));
    }

    /// <summary>
    ///     读取指定键的值。
    /// </summary>
    /// <typeparam name="T">要读取的值的类型。</typeparam>
    /// <param name="key">要读取的键。</param>
    /// <returns>键对应的值。</returns>
    public T Read<T>(string key)
    {
        return Inner.Read<T>(Key(key));
    }

    /// <summary>
    ///     读取指定键的值，如果键不存在则返回默认值。
    /// </summary>
    /// <typeparam name="T">要读取的值的类型。</typeparam>
    /// <param name="key">要读取的键。</param>
    /// <param name="defaultValue">当键不存在时返回的默认值。</param>
    /// <returns>键对应的值或默认值。</returns>
    public T Read<T>(string key, T defaultValue)
    {
        return Inner.Read(Key(key), defaultValue);
    }

    /// <summary>
    ///     异步读取指定键的值。
    /// </summary>
    /// <typeparam name="T">要读取的值的类型。</typeparam>
    /// <param name="key">要读取的键。</param>
    /// <returns>键对应的值的任务。</returns>
    public Task<T> ReadAsync<T>(string key)
    {
        return Inner.ReadAsync<T>(Key(key));
    }

    /// <summary>
    ///     写入指定键值对。
    /// </summary>
    /// <typeparam name="T">要写入的值的类型。</typeparam>
    /// <param name="key">要写入的键。</param>
    /// <param name="value">要写入的值。</param>
    public void Write<T>(string key, T value)
    {
        Inner.Write(Key(key), value);
    }

    /// <summary>
    ///     异步写入指定键值对。
    /// </summary>
    /// <typeparam name="T">要写入的值的类型。</typeparam>
    /// <param name="key">要写入的键。</param>
    /// <param name="value">要写入的值。</param>
    /// <returns>表示异步写入完成的任务。</returns>
    public Task WriteAsync<T>(string key, T value)
    {
        return Inner.WriteAsync(Key(key), value);
    }

    /// <summary>
    ///     删除指定键。
    /// </summary>
    /// <param name="key">要删除的键。</param>
    public void Delete(string key)
    {
        Inner.Delete(Key(key));
    }

    /// <summary>
    ///     异步删除指定键。
    /// </summary>
    /// <param name="key">要删除的键。</param>
    /// <returns>异步操作任务。</returns>
    public Task DeleteAsync(string key)
    {
        return Inner.DeleteAsync(Key(key));
    }

    /// <summary>
    ///     列举指定路径下的所有子目录名称。
    /// </summary>
    /// <param name="path">要列举的路径，空字符串表示根目录。</param>
    /// <returns>子目录名称列表。</returns>
    public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "")
    {
        return Inner.ListDirectoriesAsync(Key(path));
    }

    /// <summary>
    ///     列举指定路径下的所有文件名称。
    /// </summary>
    /// <param name="path">要列举的路径，空字符串表示根目录。</param>
    /// <returns>文件名称列表。</returns>
    public Task<IReadOnlyList<string>> ListFilesAsync(string path = "")
    {
        return Inner.ListFilesAsync(Key(path));
    }

    /// <summary>
    ///     检查指定路径的目录是否存在。
    /// </summary>
    /// <param name="path">要检查的目录路径。</param>
    /// <returns>如果目录存在则返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    public Task<bool> DirectoryExistsAsync(string path)
    {
        return Inner.DirectoryExistsAsync(Key(path));
    }

    /// <summary>
    ///     创建目录（递归创建父目录）。
    /// </summary>
    /// <param name="path">要创建的目录路径。</param>
    /// <returns>表示异步操作的任务。</returns>
    public Task CreateDirectoryAsync(string path)
    {
        return Inner.CreateDirectoryAsync(Key(path));
    }

    /// <summary>
    ///     为给定的键添加作用域前缀。
    /// </summary>
    /// <param name="key">原始键。</param>
    /// <returns>添加前缀后的键。</returns>
    protected string Key(string key)
    {
        return string.IsNullOrEmpty(_prefix)
            ? key
            : $"{_prefix}/{key}";
    }

    /// <summary>
    ///     在当前作用域下创建一个嵌套子作用域存储实例，并保持当前包装器相同的能力契约。
    /// </summary>
    /// <param name="scope">新的子作用域名称。</param>
    /// <returns>新的作用域存储实例。</returns>
    public virtual IStorage Scope(string scope)
    {
        return new ScopedStorage(Inner, Key(scope));
    }

    /// <summary>
    ///     仅当底层存储实现 <see cref="IExclusiveSnapshotStorage" /> 而不实现 <see cref="IStorageBackup" /> 时使用的内部作用域包装器。
    /// </summary>
    private sealed class ExclusiveOnlyScopedStorage(
        IStorage inner,
        IExclusiveSnapshotStorage exclusive,
        string prefix)
        : ScopedStorage(inner, prefix), IExclusiveSnapshotStorage
    {
        /// <inheritdoc />
        public Task<bool> TryCreateSnapshotAsync(
            string key,
            StorageSnapshot snapshot,
            CancellationToken cancellationToken = default) =>
            exclusive.TryCreateSnapshotAsync(Key(key), snapshot, cancellationToken);

        /// <inheritdoc />
        public override IStorage Scope(string scope) =>
            new ExclusiveOnlyScopedStorage(Inner, exclusive, Key(scope));
    }
}
