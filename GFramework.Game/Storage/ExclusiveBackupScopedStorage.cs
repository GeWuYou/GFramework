// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Storage;

namespace GFramework.Game.Storage;

/// <summary>
///     同时支持无损快照备份（<see cref="IStorageBackup" />）与原子排他创建快照（<see cref="IExclusiveSnapshotStorage" />）
///     的作用域存储包装器。
/// </summary>
/// <remarks>
///     使用显式提供的底层存储、快照备份实现与原子排他创建实现初始化作用域存储包装器。
/// </remarks>
/// <param name="inner">内部的实际存储实现。</param>
/// <param name="backup">对应的无损快照备份实现。</param>
/// <param name="exclusive">对应的原子排他创建快照实现。</param>
/// <param name="prefix">用于所有键的前缀字符串。</param>
/// <exception cref="ArgumentNullException">
///     <paramref name="inner" />、<paramref name="backup" /> 或 <paramref name="exclusive" /> 为 <see langword="null" /> 时抛出。
/// </exception>
public sealed class ExclusiveBackupScopedStorage(
    IStorage inner,
    IStorageBackup backup,
    IExclusiveSnapshotStorage exclusive,
    string prefix) : BackupScopedStorage(inner, backup, prefix), IExclusiveSnapshotStorage
{
    private readonly IExclusiveSnapshotStorage _exclusiveInner = exclusive ?? throw new ArgumentNullException(nameof(exclusive));

    /// <summary>
    ///     使用同时实现 <see cref="IStorage" />、<see cref="IStorageBackup" /> 与
    ///     <see cref="IExclusiveSnapshotStorage" /> 的底层存储初始化作用域存储包装器。
    /// </summary>
    /// <param name="inner">必须同时实现快照备份与原子排他创建接口的底层存储。</param>
    /// <param name="prefix">用于所有键的前缀字符串。</param>
    /// <exception cref="ArgumentNullException"><paramref name="inner" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="inner" /> 未同时实现 <see cref="IStorageBackup" /> 与 <see cref="IExclusiveSnapshotStorage" /> 时抛出。
    /// </exception>
    public ExclusiveBackupScopedStorage(IStorage inner, string prefix)
        : this(inner, RequireBackup(inner), RequireExclusive(inner), prefix)
    {
    }

    /// <inheritdoc />
    public Task<bool> TryCreateSnapshotAsync(
        string key,
        StorageSnapshot snapshot,
        CancellationToken cancellationToken = default) =>
        _exclusiveInner.TryCreateSnapshotAsync(Key(key), snapshot, cancellationToken);

    /// <inheritdoc />
    public override IStorage Scope(string scope) =>
        new ExclusiveBackupScopedStorage(Inner, BackupInner, _exclusiveInner, Key(scope));

    private static IExclusiveSnapshotStorage RequireExclusive(IStorage inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        return inner as IExclusiveSnapshotStorage
            ?? throw new ArgumentException("The underlying storage must implement IExclusiveSnapshotStorage.", nameof(inner));
    }
}
