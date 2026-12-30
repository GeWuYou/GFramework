// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Text;
using GFramework.Core.Abstractions.Concurrency;
using GFramework.Core.Abstractions.Serializer;
using GFramework.Core.Abstractions.Storage;
using GFramework.Core.Concurrency;
using GFramework.Game.Abstractions.Storage;

namespace GFramework.Game.Storage;

/// <summary>
///     基于文件系统的全异步存储实现，实现了 <see cref="IFileStorage" /> 接口，支持按 key 细粒度锁保证线程安全，
///     使用异步安全锁机制、原子临时文件替换和自动清理。
/// </summary>
public sealed class FileStorage : IFileStorage, IDisposable
{
    private readonly int _bufferSize;
    private readonly string _extension;
    private readonly string _fullRootPath;
    private readonly string _fullRootPathWithSeparator;
    private readonly IAsyncKeyLockManager _lockManager;
    private readonly bool _ownsLockManager;
    private readonly string _rootPath;
    private readonly ISerializer? _serializer;
    private volatile bool _disposed;

    /// <summary>
    ///     初始化 <see cref="FileStorage" /> 实例。
    /// </summary>
    /// <param name="rootPath">存储根目录路径。</param>
    /// <param name="serializer">可选的对象序列化器实例；仅使用原始字节快照接口时可传 <see langword="null" />。</param>
    /// <param name="extension">存储文件的扩展名。</param>
    /// <param name="bufferSize">I/O 缓冲区大小，默认 8KB。</param>
    /// <param name="lockManager">可选的锁管理器，用于依赖注入。</param>
    /// <exception cref="ArgumentException"><paramref name="rootPath" /> 为空或空白时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="bufferSize" /> 小于或等于零时抛出。</exception>
    public FileStorage(string rootPath, ISerializer? serializer = null, string extension = ".dat", int bufferSize = 8192,
        IAsyncKeyLockManager? lockManager = null)
    {
        if (string.IsNullOrWhiteSpace(rootPath))
            throw new ArgumentException("Root path cannot be null or whitespace.", nameof(rootPath));

        if (bufferSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(bufferSize), bufferSize, "Buffer size must be greater than zero.");

        _rootPath = rootPath;
        _fullRootPath = Path.GetFullPath(_rootPath);
        _fullRootPathWithSeparator = EnsureTrailingSeparator(_fullRootPath);
        _serializer = serializer;
        _extension = extension ?? string.Empty;
        _bufferSize = bufferSize;

        if (lockManager == null)
        {
            _lockManager = new AsyncKeyLockManager();
            _ownsLockManager = true;
        }
        else
        {
            _lockManager = lockManager;
            _ownsLockManager = false;
        }

        Directory.CreateDirectory(_fullRootPath);
    }

    /// <summary>
    ///     释放内部持有的锁管理器资源。
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;

        if (_ownsLockManager)
        {
            _lockManager.Dispose();
        }
    }

    /// <inheritdoc />
    public async Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var path = ToPath(key);
        var pathLock = await _lockManager.AcquireLockAsync(path, cancellationToken).ConfigureAwait(false);
        await using var configuredPathLock = pathLock.ConfigureAwait(false);
        return new StorageSnapshot(await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false));
    }

    /// <inheritdoc />
    public async Task WriteSnapshotAsync(string key, StorageSnapshot snapshot,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(snapshot);
        cancellationToken.ThrowIfCancellationRequested();
        var path = ToPath(key);
        var pathLock = await _lockManager.AcquireLockAsync(path, cancellationToken).ConfigureAwait(false);
        await using var configuredPathLock = pathLock.ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        // 保留原始编码与未知字段，不经由业务 DTO 重序列化。
        var bytes = snapshot.ToArray();
        // 准入支持取消；已受理的原子替换始终等待落盘完成。
        await AtomicFileWriter.WriteAsync(path, stream => stream.WriteAsync(bytes, CancellationToken.None).AsTask(), _bufferSize)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(snapshot);
        cancellationToken.ThrowIfCancellationRequested();
        var path = ToPath(key);
        var pathLock = await _lockManager.AcquireLockAsync(path, cancellationToken).ConfigureAwait(false);
        await using var configuredPathLock = pathLock.ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        var bytes = snapshot.ToArray();
        return await AtomicFileWriter.TryCreateExclusiveAsync(path, bytes, _bufferSize, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var path = ToPath(key);

        var pathLock = await _lockManager.AcquireLockAsync(path, cancellationToken).ConfigureAwait(false);
        await using var configuredPathLock = pathLock.ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();

        if (File.Exists(path))
            File.Delete(path);
    }

    /// <inheritdoc />
    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var path = ToPath(key);

        var pathLock = await _lockManager.AcquireLockAsync(path, cancellationToken).ConfigureAwait(false);
        await using var configuredPathLock = pathLock.ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();

        return File.Exists(path);
    }

    /// <inheritdoc />
    public async Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var path = ToPath(key);

        var pathLock = await _lockManager.AcquireLockAsync(path, cancellationToken).ConfigureAwait(false);
        await using var configuredPathLock = pathLock.ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();

        if (!File.Exists(path))
            throw new FileNotFoundException($"Storage key not found: {key}", path);

        var fs = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            _bufferSize,
            useAsync: true);
        await using var configuredFileStream = fs.ConfigureAwait(false);

        using var sr = new StreamReader(fs, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, -1, leaveOpen: true);
        var content = await sr.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
        return RequireSerializer().Deserialize<T>(content);
    }

    /// <inheritdoc />
    public async Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var activeSerializer = RequireSerializer();
        var path = ToPath(key);
        var pathLock = await _lockManager.AcquireLockAsync(path, cancellationToken).ConfigureAwait(false);
        await using var configuredPathLock = pathLock.ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();

        var content = activeSerializer.Serialize(value);
        await AtomicFileWriter.WriteAllTextAsync(path, content, _bufferSize).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "", CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var fullPath = ResolveDirectoryPath(path);
        if (!Directory.Exists(fullPath))
            return Task.FromResult<IReadOnlyList<string>>([]);

        var dirs = Directory.GetDirectories(fullPath)
            .Select(Path.GetFileName)
            .OfType<string>()
            .Where(name => !string.IsNullOrEmpty(name) && !name.StartsWith('.'))
            .ToList();

        return Task.FromResult<IReadOnlyList<string>>(dirs);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> ListFilesAsync(string path = "", CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var fullPath = ResolveDirectoryPath(path);
        if (!Directory.Exists(fullPath))
            return Task.FromResult<IReadOnlyList<string>>([]);

        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        var files = new List<string>();
        foreach (var entryPath in Directory.GetFiles(fullPath))
        {
            var name = Path.GetFileName(entryPath);
            if (string.IsNullOrEmpty(name))
            {
                continue;
            }

            if (_extension.Length == 0)
            {
                files.Add(name);
                continue;
            }

            // 仅返回匹配当前存储扩展名的键，并剥离单层后缀，避免调用方回传键时再次拼接扩展名导致双重后缀。
            if (name.Length > _extension.Length && name.EndsWith(_extension, comparison))
            {
                files.Add(name[..^_extension.Length]);
            }
        }

        files.Sort(StringComparer.Ordinal);
        return Task.FromResult<IReadOnlyList<string>>(files);
    }

    /// <inheritdoc />
    public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var fullPath = ResolveDirectoryPath(path);
        return Task.FromResult(Directory.Exists(fullPath));
    }

    /// <inheritdoc />
    public Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var fullPath = ResolveDirectoryPath(path);
        Directory.CreateDirectory(fullPath);
        return Task.CompletedTask;
    }

    private ISerializer RequireSerializer()
    {
        return _serializer ?? throw new InvalidOperationException(
            "An ISerializer must be provided to use typed object serialization methods on FileStorage.");
    }

    private static string SanitizeSegment(string segment)
    {
        return Path.GetInvalidFileNameChars().Aggregate(segment, (current, c) => current.Replace(c, '_'));
    }

    private string ToPath(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Storage key cannot be empty", nameof(key));

        key = key.Replace('\\', '/');

        if (key.Contains("..", StringComparison.Ordinal))
            throw new ArgumentException("Storage key cannot contain '..'", nameof(key));

        var segments = key
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(SanitizeSegment)
            .ToArray();

        if (segments.Length == 0)
            throw new ArgumentException("Invalid storage key", nameof(key));

        var dirSegments = segments[..^1];
        var fileName = segments[^1] + _extension;

        var dirPath = dirSegments.Length == 0
            ? _fullRootPath
            : Path.Combine(_fullRootPath, Path.Combine(dirSegments));

        var fullPath = Path.GetFullPath(Path.Combine(dirPath, fileName));
        if (!IsWithinRoot(fullPath))
            throw new ArgumentException("Storage key resolves outside the storage root.", nameof(key));

        return fullPath;
    }

    private string ResolveDirectoryPath(string? path)
    {
        if (string.IsNullOrEmpty(path))
            return _fullRootPath;

        if (Path.IsPathRooted(path))
            throw new ArgumentException("Directory path must be relative to the storage root.", nameof(path));

        var normalized = path.Replace('\\', '/');
        if (normalized.Split('/', StringSplitOptions.RemoveEmptyEntries).Contains("..", StringComparer.Ordinal))
            throw new ArgumentException("Directory path cannot contain '..'.", nameof(path));

        var fullPath = Path.GetFullPath(Path.Combine(_fullRootPath, path));
        if (!IsWithinRoot(fullPath))
            throw new ArgumentException("Directory path resolves outside the storage root.", nameof(path));

        return fullPath;
    }

    private bool IsWithinRoot(string fullPath)
    {
        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        return string.Equals(fullPath, _fullRootPath, comparison)
               || string.Equals(EnsureTrailingSeparator(fullPath), _fullRootPathWithSeparator, comparison)
               || fullPath.StartsWith(_fullRootPathWithSeparator, comparison);
    }

    private static string EnsureTrailingSeparator(string path)
    {
        return path.EndsWith(Path.DirectorySeparatorChar) || path.EndsWith(Path.AltDirectorySeparatorChar)
            ? path
            : path + Path.DirectorySeparatorChar;
    }
}
