// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GFramework.Core.Abstractions.Storage;

/// <summary>
///     全异步存储接口，提供类型化键值读写、一等原始字节快照操作与虚拟目录查询能力。
/// </summary>
/// <remarks>
///     所有 I/O 操作均为异步并接收 <see cref="CancellationToken" />，避免在具备同步上下文的宿主线程上产生同步阻塞死锁。
///     快照方法（<see cref="ReadSnapshotAsync" />、<see cref="WriteSnapshotAsync" /> 与
///     <see cref="TryCreateSnapshotAsync" />）以无损字节形式读写底层文件，天然支持 UTF-8 零反射编解码与乐观锁指纹校验。
/// </remarks>
public interface IStorage
{
    /// <summary>
    ///     异步检查指定键的存储项是否存在。
    /// </summary>
    /// <param name="key">要检查的键。</param>
    /// <param name="cancellationToken">用于取消准入或等待的取消令牌。</param>
    /// <returns>如果键存在则返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    ///     异步读取并反序列化指定键的值。
    /// </summary>
    /// <typeparam name="T">要读取的目标值类型。</typeparam>
    /// <param name="key">要读取的键。</param>
    /// <param name="cancellationToken">用于取消准入与读取的取消令牌。</param>
    /// <returns>指定键对应的反序列化对象。</returns>
    Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken = default);

    /// <summary>
    ///     异步将值序列化并写入指定键。
    /// </summary>
    /// <typeparam name="T">要写入的值类型。</typeparam>
    /// <param name="key">要写入的键。</param>
    /// <param name="value">要写入的值。</param>
    /// <param name="cancellationToken">用于取消准入的取消令牌；已受理的原子写入应等待完成以保护数据一致性。</param>
    /// <returns>表示异步写入完成的任务。</returns>
    Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default);

    /// <summary>
    ///     异步删除指定键的存储项。
    /// </summary>
    /// <param name="key">要删除的键。</param>
    /// <param name="cancellationToken">用于取消准入或等待的取消令牌。</param>
    /// <returns>表示异步删除完成的任务。</returns>
    Task DeleteAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    ///     异步无损读取指定键对应的完整原始字节快照，不执行业务反序列化或版本迁移。
    /// </summary>
    /// <param name="key">存储相对键。</param>
    /// <param name="cancellationToken">用于取消准入与读取的取消令牌。</param>
    /// <returns>包含原始字节副本与 SHA-256 指纹的不可变快照。</returns>
    Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    ///     异步原子写入完整的原始字节快照，保留原始编码与未知字段。
    /// </summary>
    /// <param name="key">目标存储相对键。</param>
    /// <param name="snapshot">待保留写入的原始字节快照。</param>
    /// <param name="cancellationToken">用于取消准入的取消令牌；已受理的原子替换应等待完成。</param>
    /// <returns>在原子替换完成后完成的异步任务。</returns>
    Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default);

    /// <summary>
    ///     仅当指定存储键尚不存在时，原子排他创建并写入原始字节快照；若目标已存在则不修改原内容并返回 <see langword="false" />。
    /// </summary>
    /// <param name="key">目标存储相对键。</param>
    /// <param name="snapshot">待写入的完整原始字节快照。</param>
    /// <param name="cancellationToken">用于取消准入与写入的取消令牌。</param>
    /// <returns>目标原先不存在且创建成功时返回 <see langword="true" />；目标已存在时返回 <see langword="false" />。</returns>
    Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default);

    /// <summary>
    ///     异步列举指定路径下的所有子目录名称。
    /// </summary>
    /// <param name="path">要列举的路径，空字符串表示根目录。</param>
    /// <param name="cancellationToken">用于取消操作的取消令牌。</param>
    /// <returns>子目录名称列表。</returns>
    Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "", CancellationToken cancellationToken = default);

    /// <summary>
    ///     异步列举指定路径下的所有文件名称。
    /// </summary>
    /// <param name="path">要列举的路径，空字符串表示根目录。</param>
    /// <param name="cancellationToken">用于取消操作的取消令牌。</param>
    /// <returns>文件名称列表。</returns>
    Task<IReadOnlyList<string>> ListFilesAsync(string path = "", CancellationToken cancellationToken = default);

    /// <summary>
    ///     异步检查指定路径的目录是否存在。
    /// </summary>
    /// <param name="path">要检查的目录路径。</param>
    /// <param name="cancellationToken">用于取消操作的取消令牌。</param>
    /// <returns>如果目录存在则返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>
    ///     异步创建目录（递归创建父目录）。
    /// </summary>
    /// <param name="path">要创建的目录路径。</param>
    /// <param name="cancellationToken">用于取消操作的取消令牌。</param>
    /// <returns>表示异步创建完成的任务。</returns>
    Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default);
}
