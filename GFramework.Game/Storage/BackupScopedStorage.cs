// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Storage;

namespace GFramework.Game.Storage;

/// <summary>
///     支持无损快照备份能力（<see cref="IStorageBackup" />）的作用域存储包装器。
/// </summary>
/// <remarks>
///     本类型在构造期强制要求底层存储支持 <see cref="IStorageBackup" />，避免运行期抛出
///     <see cref="NotSupportedException" />。当底层存储同时支持 <see cref="IExclusiveSnapshotStorage" /> 时，
///     请通过 <see cref="ScopedStorage.Create" /> 或 <see cref="ExclusiveBackupScopedStorage" /> 创建完整能力包装器。
/// </remarks>
/// <remarks>
///     使用显式提供的底层存储与快照备份实现初始化作用域存储包装器。
/// </remarks>
/// <param name="inner">内部的实际存储实现。</param>
/// <param name="backup">对应的无损快照备份实现。</param>
/// <param name="prefix">用于所有键的前缀字符串。</param>
/// <exception cref="ArgumentNullException">
///     <paramref name="inner" /> 或 <paramref name="backup" /> 为 <see langword="null" /> 时抛出。
/// </exception>
public class BackupScopedStorage(IStorage inner, IStorageBackup backup, string prefix) : ScopedStorage(inner, prefix), IStorageBackup
{

    /// <summary>
    ///     使用同时实现 <see cref="IStorage" /> 与 <see cref="IStorageBackup" /> 的底层存储初始化作用域存储包装器。
    /// </summary>
    /// <param name="inner">必须同时实现 <see cref="IStorageBackup" /> 的底层存储。</param>
    /// <param name="prefix">用于所有键的前缀字符串。</param>
    /// <exception cref="ArgumentNullException"><paramref name="inner" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="inner" /> 未实现 <see cref="IStorageBackup" /> 时抛出。</exception>
    public BackupScopedStorage(IStorage inner, string prefix)
        : this(inner, RequireBackup(inner), prefix)
    {
    }

    /// <summary>
    ///     获取底层无损快照备份实现。
    /// </summary>
    protected IStorageBackup BackupInner
    {
        get;
    } = backup ?? throw new ArgumentNullException(nameof(backup));

    /// <inheritdoc />
    public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default) =>
        BackupInner.ReadSnapshotAsync(Key(key), cancellationToken);

    /// <inheritdoc />
    public T DeserializeSnapshot<T>(StorageSnapshot snapshot) =>
        BackupInner.DeserializeSnapshot<T>(snapshot);

    /// <inheritdoc />
    public Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default) =>
        BackupInner.WriteSnapshotAsync(Key(key), snapshot, cancellationToken);

    /// <inheritdoc />
    public override IStorage Scope(string scope) =>
        new BackupScopedStorage(Inner, BackupInner, Key(scope));

    /// <summary>
    ///     校验底层存储实现 <see cref="IStorageBackup" /> 并在不满足时于构造期快速失败。
    /// </summary>
    /// <param name="inner">待校验的底层存储。</param>
    /// <returns>强类型的 <see cref="IStorageBackup" /> 实例。</returns>
    protected static IStorageBackup RequireBackup(IStorage inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        return inner as IStorageBackup
            ?? throw new ArgumentException("The underlying storage must implement IStorageBackup.", nameof(inner));
    }
}
