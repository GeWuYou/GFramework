// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Serializer;
using GFramework.Core.Abstractions.Storage;

namespace GFramework.Networking.Steam.Storage;

/// <summary>
///     基于 <see cref="ISteamRemoteStorage" /> 的全异步 <see cref="IStorage" /> 实现：
///     将框架标准键值存储与无损快照契约映射到 Steam Cloud 扁平/虚拟路径文件空间，支持原始字节快照、UTF-8 文本与自定义 <see cref="ISerializer" />。
/// </summary>
/// <remarks>
///     <see cref="TryCreateSnapshotAsync" /> 的排他建档原子性在进程内按底层 <see cref="ISteamRemoteStorage" /> 实例串行协调，
///     即使多个 <see cref="SteamCloudStorage" /> 包装共享同一后端实例也不会并发互相覆写；
///     跨进程 Steam Cloud 同步一致性仍受 Steam 后端能力边界约束。
/// </remarks>
/// <param name="remoteStorage">底层 Steam Remote Storage 后端。</param>
/// <param name="serializer">用于对象类型读写的序列化器；仅读写原始快照、<see cref="byte" />[] 或 <see cref="string" /> 时可省略。</param>
/// <param name="keyPrefix">可选的云端键前缀（例如 <c>"saves"</c>）。</param>
/// <exception cref="ArgumentNullException"><paramref name="remoteStorage" /> 为 <see langword="null" /> 时抛出。</exception>
public sealed class SteamCloudStorage(
    ISteamRemoteStorage remoteStorage,
    ISerializer? serializer = null,
    string? keyPrefix = null) : IStorage
{
    private static readonly ConditionalWeakTable<ISteamRemoteStorage, System.Threading.Lock> BackendExclusiveGates = [];
    private readonly ISerializer? _serializer = serializer;
    private readonly string _keyPrefix = NormalizePrefix(keyPrefix);

    /// <summary>获取底层 <see cref="ISteamRemoteStorage" /> 实例。</summary>
    public ISteamRemoteStorage RemoteStorage
    {
        get;
    } = remoteStorage ?? throw new ArgumentNullException(nameof(remoteStorage));

    /// <inheritdoc />
    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(RemoteStorage.FileExists(ResolveKey(key)));
    }

    /// <inheritdoc />
    public Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var resolvedKey = ResolveKey(key);
        var payload = ReadRequiredPayload(resolvedKey);
        return Task.FromResult(DecodePayload<T>(payload));
    }

    /// <inheritdoc />
    public Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var resolvedKey = ResolveKey(key);
        EnsureAvailable(resolvedKey);
        var payload = EncodePayload(value);
        if (!RemoteStorage.WriteAllBytes(resolvedKey, payload))
        {
            throw new IOException($"Failed to write Steam Cloud file '{resolvedKey}'.");
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var resolvedKey = ResolveKey(key);
        EnsureAvailable(resolvedKey);
        if (RemoteStorage.FileExists(resolvedKey) && !RemoteStorage.DeleteFile(resolvedKey))
        {
            throw new IOException($"Failed to delete Steam Cloud file '{resolvedKey}'.");
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var resolvedKey = ResolveKey(key);
        var payload = ReadRequiredPayload(resolvedKey);
        return Task.FromResult(new StorageSnapshot(payload));
    }

    /// <inheritdoc />
    public Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(snapshot);
        var resolvedKey = ResolveKey(key);
        EnsureAvailable(resolvedKey);
        if (!RemoteStorage.WriteAllBytes(resolvedKey, snapshot.ToArray()))
        {
            throw new IOException($"Failed to write Steam Cloud snapshot '{resolvedKey}'.");
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<bool> TryCreateSnapshotAsync(
        string key,
        StorageSnapshot snapshot,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(snapshot);
        var resolvedKey = ResolveKey(key);
        var payload = snapshot.ToArray();

        // SteamworksRemoteStorage 需要跨线程封送至 Steam 主线程执行，绝不在等待主线程期间持有进程内互斥锁，
        // 改为将“可用性检查 + 存在性检查 + 首次写入”整段原子操作直接派发至 Steam 主线程串行执行。
        if (RemoteStorage is SteamworksRemoteStorage steamworksStorage)
        {
            return Task.FromResult(steamworksStorage.TryCreateFileAtomic(resolvedKey, payload));
        }

        // 对非主线程调度后端，在进程内按共享后端实例串行化“存在性检查 -> 首次写入”，避免多包装实例并发排他建档竞态。
        var backendGate = BackendExclusiveGates.GetValue(RemoteStorage, static _ => new System.Threading.Lock());
        lock (backendGate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            EnsureAvailable(resolvedKey);
            if (RemoteStorage.FileExists(resolvedKey))
            {
                return Task.FromResult(false);
            }

            if (!RemoteStorage.WriteAllBytes(resolvedKey, payload))
            {
                throw new IOException($"Failed to create Steam Cloud snapshot '{resolvedKey}'.");
            }

            return Task.FromResult(true);
        }
    }

    private void EnsureAvailable(string resolvedKey)
    {
        if (!RemoteStorage.IsAvailable)
        {
            throw new IOException($"Steam Cloud storage is unavailable while accessing '{resolvedKey}'.");
        }
    }

    private byte[] ReadRequiredPayload(string resolvedKey)
    {
        EnsureAvailable(resolvedKey);
        var payload = RemoteStorage.ReadAllBytes(resolvedKey);
        if (payload is not null)
        {
            return payload;
        }

        // 区分 Steam 离线/读取 I/O 失败与真实文件缺失，防止上层 VersionedDocumentStore 误判为 Missing 而覆盖云存档。
        EnsureAvailable(resolvedKey);
        if (RemoteStorage.FileExists(resolvedKey))
        {
            throw new IOException($"Failed to read Steam Cloud file '{resolvedKey}'.");
        }

        throw new FileNotFoundException($"Steam Cloud file '{resolvedKey}' was not found.", resolvedKey);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "", CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var dirPrefix = ResolveDirectoryPrefix(path);
        var directories = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in RemoteStorage.ListFiles())
        {
            if (!TryStripPrefix(file.Name, dirPrefix, out var relative))
            {
                continue;
            }

            var slashIndex = relative.IndexOf('/', StringComparison.Ordinal);
            if (slashIndex > 0)
            {
                directories.Add(relative[..slashIndex]);
            }
        }

        return Task.FromResult<IReadOnlyList<string>>([.. directories.Order(StringComparer.Ordinal)]);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> ListFilesAsync(string path = "", CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var dirPrefix = ResolveDirectoryPrefix(path);
        var files = new List<string>();
        foreach (var file in RemoteStorage.ListFiles())
        {
            if (!TryStripPrefix(file.Name, dirPrefix, out var relative))
            {
                continue;
            }

            if (!relative.Contains('/', StringComparison.Ordinal) && relative.Length > 0)
            {
                files.Add(relative);
            }
        }

        files.Sort(StringComparer.Ordinal);
        return Task.FromResult<IReadOnlyList<string>>(files);
    }

    /// <inheritdoc />
    public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var dirPrefix = ResolveDirectoryPrefix(path);
        if (dirPrefix.Length == 0)
        {
            return Task.FromResult(RemoteStorage.IsAvailable);
        }

        foreach (var file in RemoteStorage.ListFiles())
        {
            if (TryStripPrefix(file.Name, dirPrefix, out _))
            {
                return Task.FromResult(true);
            }
        }

        return Task.FromResult(false);
    }

    /// <inheritdoc />
    public Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _ = ResolveDirectoryPrefix(path);
        return Task.CompletedTask;
    }

    private T DecodePayload<T>(byte[] payload)
    {
        if (typeof(T) == typeof(byte[]))
        {
            return (T)(object)payload;
        }

        var text = Encoding.UTF8.GetString(payload);
        if (typeof(T) == typeof(string))
        {
            return (T)(object)text;
        }

        var activeSerializer = _serializer
            ?? throw new InvalidOperationException(
                $"Reading type '{typeof(T).Name}' from SteamCloudStorage requires an ISerializer.");
        return activeSerializer.Deserialize<T>(text);
    }

    private byte[] EncodePayload<T>(T value)
    {
        if (value is byte[] rawBytes)
        {
            return rawBytes;
        }

        if (value is string text)
        {
            return Encoding.UTF8.GetBytes(text);
        }

        var activeSerializer = _serializer
            ?? throw new InvalidOperationException(
                $"Writing type '{typeof(T).Name}' to SteamCloudStorage requires an ISerializer.");
        return Encoding.UTF8.GetBytes(activeSerializer.Serialize(value));
    }

    private string ResolveKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = NormalizeRelativePath(key, nameof(key));
        return _keyPrefix.Length == 0 ? normalized : $"{_keyPrefix}/{normalized}";
    }

    private string ResolveDirectoryPrefix(string path)
    {
        var normalized = string.IsNullOrWhiteSpace(path)
            ? string.Empty
            : NormalizeRelativePath(path, nameof(path));
        if (_keyPrefix.Length == 0)
        {
            return normalized;
        }

        return normalized.Length == 0 ? _keyPrefix : $"{_keyPrefix}/{normalized}";
    }

    private static string NormalizePrefix(string? prefix)
    {
        return string.IsNullOrWhiteSpace(prefix)
            ? string.Empty
            : NormalizeRelativePath(prefix, nameof(prefix));
    }

    private static string NormalizeRelativePath(string rawPath, string paramName)
    {
        var normalized = rawPath.Replace('\\', '/').Trim().Trim('/');
        if (normalized.Length == 0)
        {
            throw new ArgumentException("Steam Cloud path cannot be empty.", paramName);
        }

        if (normalized.Contains(':', StringComparison.Ordinal))
        {
            throw new ArgumentException("Steam Cloud path cannot contain drive or scheme colons.", paramName);
        }

        foreach (var segment in normalized.Split('/'))
        {
            if (segment.Length == 0 || segment is "." or "..")
            {
                throw new ArgumentException($"Steam Cloud path '{rawPath}' contains an invalid segment.", paramName);
            }
        }

        return normalized;
    }

    private static bool TryStripPrefix(string rawName, string dirPrefix, out string relative)
    {
        var normalized = rawName.Replace('\\', '/').Trim().TrimStart('/');
        if (dirPrefix.Length == 0)
        {
            relative = normalized;
            return normalized.Length > 0;
        }

        var prefixWithSlash = dirPrefix + "/";
        if (normalized.StartsWith(prefixWithSlash, StringComparison.Ordinal))
        {
            relative = normalized[prefixWithSlash.Length..];
            return relative.Length > 0;
        }

        relative = string.Empty;
        return false;
    }
}
