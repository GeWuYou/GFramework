// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Text;
using GFramework.Core.Abstractions.Serializer;
using GFramework.Core.Abstractions.Storage;

namespace GFramework.Game.Storage;

/// <summary>
///     提供线程安全的全异步内存存储实现，适用于单元测试与无头冒烟运行时的零磁盘隔离。
/// </summary>
/// <remarks>
///     所有数据均以不可变 UTF-8 字节副本保存在内存中，使类型化对象读写与原始字节快照接口互通，
///     并保持与 <see cref="FileStorage" /> 一致的键规范化与防路径逃逸语义（兼容 <c>user://</c> 等前缀键）。
///     若仅使用原始字节快照接口，可省略 <see cref="ISerializer" />。
/// </remarks>
/// <param name="serializer">
///     可选的对象序列化器；仅在调用类型化对象读写方法时需要。
/// </param>
public sealed class InMemoryStorage(ISerializer? serializer = null) : IStorage
{
    private readonly ISerializer? _serializer = serializer;
    private readonly Dictionary<string, byte[]> _entries = new(StringComparer.Ordinal);
    private readonly HashSet<string> _directories = new(StringComparer.Ordinal);
    private readonly System.Threading.Lock _syncRoot = new();

    /// <summary>
    ///     获取当前存储中的条目数量。
    /// </summary>
    public int Count
    {
        get
        {
            lock (_syncRoot)
            {
                return _entries.Count;
            }
        }
    }

    /// <summary>
    ///     清空所有内存条目与虚拟目录记录。
    /// </summary>
    public void Clear()
    {
        lock (_syncRoot)
        {
            _entries.Clear();
            _directories.Clear();
        }
    }

    /// <summary>
    ///     非阻塞读取内存中指定键的不可变原始字节快照副本，供测试替身或内存巡检使用。
    /// </summary>
    /// <param name="key">目标存储键。</param>
    /// <param name="snapshot">键存在时输出不可变快照，否则为 <see langword="null" />。</param>
    /// <returns>键存在返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    public bool TryGetSnapshot(string key, [NotNullWhen(true)] out StorageSnapshot? snapshot)
    {
        var normalized = NormalizeKey(key);
        lock (_syncRoot)
        {
            if (_entries.TryGetValue(normalized, out var bytes))
            {
                snapshot = new StorageSnapshot(bytes);
                return true;
            }
        }

        snapshot = null;
        return false;
    }

    /// <summary>
    ///     非阻塞写入指定键的原始字节快照到内存存储中，供测试数据预置使用。
    /// </summary>
    /// <param name="key">目标存储键。</param>
    /// <param name="snapshot">要存入的原始字节快照。</param>
    /// <exception cref="ArgumentNullException"><paramref name="snapshot" /> 为 <see langword="null" /> 时抛出。</exception>
    public void SetSnapshot(string key, StorageSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var normalized = NormalizeKey(key);
        var copy = snapshot.ToArray();

        lock (_syncRoot)
        {
            _entries[normalized] = copy;
        }
    }

    /// <inheritdoc />
    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalized = NormalizeKey(key);
        lock (_syncRoot)
        {
            return Task.FromResult(_entries.ContainsKey(normalized));
        }
    }

    /// <inheritdoc />
    public Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalized = NormalizeKey(key);
        byte[] bytes;
        lock (_syncRoot)
        {
            if (!_entries.TryGetValue(normalized, out var stored))
            {
                throw new FileNotFoundException($"Storage key not found: {key}", key);
            }

            bytes = stored;
        }

        var activeSerializer = RequireSerializer();
        return Task.FromResult(activeSerializer.Deserialize<T>(DecodeUtf8(bytes)));
    }

    /// <inheritdoc />
    public Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalized = NormalizeKey(key);
        var activeSerializer = RequireSerializer();
        var serialized = activeSerializer.Serialize(value);
        var bytes = Encoding.UTF8.GetBytes(serialized);

        lock (_syncRoot)
        {
            _entries[normalized] = bytes;
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalized = NormalizeKey(key);
        lock (_syncRoot)
        {
            _entries.Remove(normalized);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "", CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var prefix = BuildDirectoryPrefix(NormalizeDirectory(path));
        var results = new HashSet<string>(StringComparer.Ordinal);

        lock (_syncRoot)
        {
            CollectChildDirectories(_entries.Keys, prefix, includeLeafAsDirectory: false, results);
            CollectChildDirectories(_directories, prefix, includeLeafAsDirectory: true, results);
        }

        var sorted = results.Order(StringComparer.Ordinal).ToList();
        return Task.FromResult<IReadOnlyList<string>>(sorted);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> ListFilesAsync(string path = "", CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var prefix = BuildDirectoryPrefix(NormalizeDirectory(path));
        var files = new List<string>();

        lock (_syncRoot)
        {
            foreach (var key in _entries.Keys)
            {
                if (!TryGetRelativeRemainder(key, prefix, out var remainder))
                {
                    continue;
                }

                if (!remainder.Contains('/', StringComparison.Ordinal))
                {
                    files.Add(remainder);
                }
            }
        }

        files.Sort(StringComparer.Ordinal);
        return Task.FromResult<IReadOnlyList<string>>(files);
    }

    /// <inheritdoc />
    public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalized = NormalizeDirectory(path);
        if (normalized.Length == 0)
        {
            return Task.FromResult(true);
        }

        var prefix = BuildDirectoryPrefix(normalized);
        lock (_syncRoot)
        {
            if (_directories.Contains(normalized))
            {
                return Task.FromResult(true);
            }

            foreach (var key in _entries.Keys)
            {
                if (key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return Task.FromResult(true);
                }
            }

            foreach (var dir in _directories)
            {
                if (dir.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return Task.FromResult(true);
                }
            }
        }

        return Task.FromResult(false);
    }

    /// <inheritdoc />
    public Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalized = NormalizeDirectory(path);
        if (normalized.Length == 0)
        {
            return Task.CompletedTask;
        }

        lock (_syncRoot)
        {
            AddDirectoryHierarchy(normalized);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalized = NormalizeKey(key);

        lock (_syncRoot)
        {
            if (!_entries.TryGetValue(normalized, out var bytes))
            {
                throw new FileNotFoundException($"Storage key not found: {key}", key);
            }

            return Task.FromResult(new StorageSnapshot(bytes));
        }
    }

    /// <inheritdoc />
    public Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        SetSnapshot(key, snapshot);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(snapshot);
        var normalized = NormalizeKey(key);
        var copy = snapshot.ToArray();

        lock (_syncRoot)
        {
            return Task.FromResult(_entries.TryAdd(normalized, copy));
        }
    }

    private ISerializer RequireSerializer()
    {
        return _serializer ?? throw new InvalidOperationException(
            "An ISerializer must be provided to use typed object serialization methods on InMemoryStorage.");
    }

    private void AddDirectoryHierarchy(string normalizedDirectory)
    {
        var (scheme, relativePath) = SplitScheme(normalizedDirectory);
        if (relativePath.Length == 0)
        {
            _directories.Add(scheme);
            return;
        }

        var segments = relativePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var current = scheme;
        for (var i = 0; i < segments.Length; i++)
        {
            current = i == 0 ? scheme + segments[i] : $"{current}/{segments[i]}";
            _directories.Add(current);
        }
    }

    private static void CollectChildDirectories(
        IEnumerable<string> paths,
        string prefix,
        bool includeLeafAsDirectory,
        HashSet<string> results)
    {
        foreach (var path in paths)
        {
            if (!TryGetRelativeRemainder(path, prefix, out var remainder))
            {
                continue;
            }

            var slashIndex = remainder.IndexOf('/', StringComparison.Ordinal);
            string? child = slashIndex >= 0
                ? remainder[..slashIndex]
                : includeLeafAsDirectory
                    ? remainder
                    : null;

            if (!string.IsNullOrEmpty(child) && !child.StartsWith('.'))
            {
                results.Add(child);
            }
        }
    }

    private static bool TryGetRelativeRemainder(string path, string prefix, out string remainder)
    {
        if (prefix.Length == 0)
        {
            if (path.Contains("://", StringComparison.Ordinal))
            {
                remainder = string.Empty;
                return false;
            }

            remainder = path;
            return remainder.Length > 0;
        }

        if (!path.StartsWith(prefix, StringComparison.Ordinal))
        {
            remainder = string.Empty;
            return false;
        }

        remainder = path[prefix.Length..];
        return remainder.Length > 0;
    }

    private static string BuildDirectoryPrefix(string normalizedDirectory)
    {
        if (normalizedDirectory.Length == 0)
        {
            return string.Empty;
        }

        return normalizedDirectory.EndsWith("://", StringComparison.Ordinal)
            ? normalizedDirectory
            : $"{normalizedDirectory}/";
    }

    private static string NormalizeKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Storage key cannot be empty.", nameof(key));
        }

        var unified = key.Replace('\\', '/');
        var (scheme, pathPart) = SplitScheme(unified);
        var segments = ExtractValidatedSegments(pathPart, nameof(key));
        if (segments.Length == 0)
        {
            throw new ArgumentException("Invalid storage key.", nameof(key));
        }

        return scheme + string.Join('/', segments);
    }

    private static string NormalizeDirectory(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        var unified = path.Replace('\\', '/');
        var (scheme, pathPart) = SplitScheme(unified);
        var segments = ExtractValidatedSegments(pathPart, nameof(path));
        return segments.Length == 0 ? scheme : scheme + string.Join('/', segments);
    }

    private static (string Scheme, string PathPart) SplitScheme(string unifiedPath)
    {
        var schemeIndex = unifiedPath.IndexOf("://", StringComparison.Ordinal);
        if (schemeIndex < 0)
        {
            return (string.Empty, unifiedPath);
        }

        var schemePrefix = unifiedPath[..(schemeIndex + 3)];
        var remainder = unifiedPath[(schemeIndex + 3)..];
        return (schemePrefix, remainder);
    }

    private static string[] ExtractValidatedSegments(string pathPart, string paramName)
    {
        var segments = pathPart.Split('/', StringSplitOptions.RemoveEmptyEntries);
        foreach (var segment in segments)
        {
            if (string.Equals(segment, "..", StringComparison.Ordinal))
            {
                throw new ArgumentException("Storage path cannot contain '..'.", paramName);
            }
        }

        return segments;
    }

    private static string DecodeUtf8(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }
}
