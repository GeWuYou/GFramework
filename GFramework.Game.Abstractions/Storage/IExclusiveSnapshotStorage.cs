// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using System.Threading.Tasks;

namespace GFramework.Game.Abstractions.Storage;

/// <summary>
///     可选的原子排他创建快照能力：在目标键尚不存在时一次性创建文档，若目标已存在则原子拒绝且不覆写现有内容。
/// </summary>
/// <remarks>
///     该接口独立于 <see cref="IStorageBackup" />，避免破坏仅实现快照读写的自定义或测试存储；
///     物理文件存储应借助操作系统级 <c>FileMode.CreateNew</c> 语义消除跨进程首次建档竞态窗口。
/// </remarks>
public interface IExclusiveSnapshotStorage
{
    /// <summary>
    ///     仅当指定存储键尚不存在时，原子写入快照字节内容。
    /// </summary>
    /// <param name="key">目标存储键。</param>
    /// <param name="snapshot">待写入的完整字节快照。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>
    ///     目标原先不存在且创建成功时返回 <see langword="true" />；目标已存在时返回 <see langword="false" />（不修改原内容）。
    /// </returns>
    Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default);
}
