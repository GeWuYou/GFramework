// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Text;
using GFramework.Core.Abstractions.Concurrency;
using GFramework.Core.Abstractions.Serializer;
using GFramework.Core.Abstractions.Storage;
using GFramework.Core.Concurrency;
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Storage;
using GFramework.Godot.Extensions;
using Godot;
using FileAccess = Godot.FileAccess;

namespace GFramework.Godot.Storage;

/// <summary>
///     Godot 特化的文件存储实现，支持 res://、user:// 和普通文件路径
///     支持按 key 细粒度锁保证线程安全，持久化写入先写临时文件再替换目标文件。
///     res:// 只用于读取打包资源；存档和设置应使用 user://。user:// 文件操作在首次异步等待前解析路径，
///     因此应从 Godot 线程调用。
/// </summary>
public sealed class GodotFileStorage : IStorage, IStorageBackup, IExclusiveSnapshotStorage, IDisposable
{
    private readonly IAsyncKeyLockManager _lockManager;
    private readonly bool _ownsLockManager;
    private readonly ISerializer? _serializer;
    private readonly Func<string, string> _globalizePath;
    private bool _disposed;

    /// <summary>
    ///     初始化 Godot 文件存储。
    /// </summary>
    /// <remarks>
    ///     当仅使用 <see cref="IStorageBackup" /> 原始字节快照、存在性检查、删除或目录列举接口（例如配合源生成 JSON 或
    ///     <c>VersionedDocumentStore&lt;T&gt;</c>）时，可省略 <paramref name="serializer" />。
    /// </remarks>
    /// <param name="serializer">可选的对象序列化器实例；仅调用类型化对象读写或 <see cref="DeserializeSnapshot{T}" /> 时必需。</param>
    /// <param name="lockManager">
    ///     可选的锁管理器，用于依赖注入。传入外部共享锁管理器时，存储操作保留原始规范化键与大小写，
    ///     以完全兼容按相同键加锁的外部调用方；省略时由内部私有锁管理器自动折叠重复路径分隔符并在 Windows 上归并大小写。
    /// </param>
    public GodotFileStorage(ISerializer? serializer = null, IAsyncKeyLockManager? lockManager = null)
        : this(serializer, lockManager, ProjectSettings.GlobalizePath)
    {
    }

    /// <summary>
    ///     Creates storage with an explicit native-path resolver, allowing file operations to be tested without Godot.
    /// </summary>
    /// <param name="serializer">Optional content serializer for typed object operations.</param>
    /// <param name="lockManager">Optional caller-owned lock manager.</param>
    /// <param name="globalizePath">Resolves a user:// path to a physical desktop path before asynchronous I/O begins.</param>
    internal GodotFileStorage(ISerializer? serializer, IAsyncKeyLockManager? lockManager,
        Func<string, string> globalizePath)
    {
        _serializer = serializer;
        _globalizePath = globalizePath ?? throw new ArgumentNullException(nameof(globalizePath));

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
    }

    /// <summary>
    ///     释放资源
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;

        // 只释放内部创建的锁管理器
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
        // Resolve user:// before awaiting so native path access stays on the caller's Godot thread.
        var logicalPath = ToAbsolutePath(key);
        var path = ResolveSnapshotPath(logicalPath, nameof(key));
        var lockKey = ResolveLockKey(logicalPath, path);
        var pathLock = await _lockManager.AcquireLockAsync(lockKey, cancellationToken).ConfigureAwait(false);
        await using var configuredPathLock = pathLock.ConfigureAwait(false);
        return new StorageSnapshot(await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false));
    }

    /// <inheritdoc />
    public T DeserializeSnapshot<T>(StorageSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return RequireSerializer().Deserialize<T>(snapshot.ReadText());
    }

    /// <inheritdoc />
    public async Task WriteSnapshotAsync(string key, StorageSnapshot snapshot,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(snapshot);
        cancellationToken.ThrowIfCancellationRequested();
        var logicalPath = ToAbsolutePath(key);
        var path = ResolveSnapshotPath(logicalPath, nameof(key));
        var lockKey = ResolveLockKey(logicalPath, path);
        var pathLock = await _lockManager.AcquireLockAsync(lockKey, cancellationToken).ConfigureAwait(false);
        await using var configuredPathLock = pathLock.ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        var bytes = snapshot.ToArray();
        // Once admitted, the atomic snapshot write must finish even if its caller stops waiting.
        await AtomicFileWriter.WriteAsync(path, stream => stream.WriteAsync(bytes, CancellationToken.None).AsTask()).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(snapshot);
        cancellationToken.ThrowIfCancellationRequested();
        var logicalPath = ToAbsolutePath(key);
        var path = ResolveSnapshotPath(logicalPath, nameof(key));
        var lockKey = ResolveLockKey(logicalPath, path);
        var pathLock = await _lockManager.AcquireLockAsync(lockKey, cancellationToken).ConfigureAwait(false);
        await using var configuredPathLock = pathLock.ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        var bytes = snapshot.ToArray();
        return await AtomicFileWriter.TryCreateExclusiveAsync(path, bytes, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Snapshots are for writable saves, never exported res:// resource packages.</summary>
    private string ResolveSnapshotPath(string path, string paramName)
    {
        if (path.IsResPath())
        {
            throw new ArgumentException("Lossless save snapshots cannot use read-only res:// resources.", paramName);
        }
        return ResolveFilePath(path);
    }

    private string ResolveFilePath(string path)
    {
        // Resolve Godot paths on the caller's thread; managed file I/O can then run after the lock is acquired.
        return path.IsUserPath() ? _globalizePath(path) : path;
    }

    /// <summary>
    ///     计算路径锁键：外部注入共享锁管理器时保持原始路径键语义以兼容外部持锁方；
    ///     使用内部私有锁管理器时折叠 Godot 虚拟路径中的冗余分隔符，并在 Windows 上归并大小写，且不改变底层文件定位路径。
    /// </summary>
    private string ResolveLockKey(string logicalPath, string physicalPath)
    {
        if (!_ownsLockManager)
        {
            return logicalPath;
        }

        var canonical = logicalPath.IsGodotPath()
            ? CanonicalizeGodotVirtualLockKey(logicalPath)
            : Path.GetFullPath(physicalPath);
        return OperatingSystem.IsWindows()
            ? canonical.ToUpperInvariant()
            : canonical;
    }

    private static string CanonicalizeGodotVirtualLockKey(string godotPath)
    {
        var schemeEnd = godotPath.IndexOf("://", StringComparison.Ordinal) + 3;
        var prefix = godotPath[..schemeEnd];
        var rest = godotPath[schemeEnd..];
        while (rest.Contains("//", StringComparison.Ordinal))
        {
            rest = rest.Replace("//", "/", StringComparison.Ordinal);
        }

        return prefix + rest.TrimStart('/');
    }

    #region Delete

    /// <summary>
    ///     删除指定键对应的文件。文件或父目录不存在时直接返回。
    /// </summary>
    /// <param name="key">存储键</param>
    /// <exception cref="NotSupportedException">目标位于只读资源路径 res://。</exception>
    /// <remarks>
    ///     此方法通过同步等待异步操作完成，可能在具有同步上下文的环境（例如 UI 线程、经典 ASP.NET）中导致死锁。
    ///     仅在无法使用异步 API 时使用。如果可能，请优先使用 <see cref="DeleteAsync"/>。
    /// </remarks>
    public void Delete(string key)
    {
        DeleteAsync(key).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     异步删除指定键对应的文件。文件或父目录不存在时直接返回。
    /// </summary>
    /// <param name="key">存储键</param>
    /// <returns>异步任务</returns>
    /// <exception cref="NotSupportedException">目标位于只读资源路径 res://。</exception>
    public async Task DeleteAsync(string key)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var path = ToAbsolutePath(key);
        ThrowIfReadOnly(path);
        var physicalPath = ResolveFilePath(path);
        var pathLock = await _lockManager.AcquireLockAsync(ResolveLockKey(path, physicalPath)).ConfigureAwait(false);

        await using (pathLock.ConfigureAwait(false))
        {
            try
            {
                File.Delete(physicalPath);
            }
            catch (DirectoryNotFoundException)
            {
                // Like a missing file, a missing parent means there is nothing to delete.
            }
        }
    }

    #endregion

    #region Helpers

    /// <summary>
    ///     清理路径段中的无效字符，将无效文件名字符替换为下划线
    /// </summary>
    /// <param name="segment">要清理的路径段</param>
    /// <returns>清理后的路径段</returns>
    private static string SanitizeSegment(string segment)
    {
        return Path.GetInvalidFileNameChars().Aggregate(segment, (current, c) => current.Replace(c, '_'));
    }

    /// <summary>
    ///     在获取锁前确定普通文件键的绝对路径，保留 Godot 虚拟键。
    /// </summary>
    private static string ToAbsolutePath(string key)
    {
        var path = NormalizePath(key);
        return path.IsGodotPath() ? path : Path.GetFullPath(path);
    }

    /// <summary>
    ///     校验并清理路径段。目录 API 保留相对路径，由 Godot 解析。
    /// </summary>
    private static string NormalizePath(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Storage key cannot be empty", nameof(key));

        key = key.Replace('\\', '/');

        if (key.Contains("..", StringComparison.Ordinal))
            throw new ArgumentException("Storage key cannot contain '..'", nameof(key));

        // Godot 虚拟路径保留原键交由 Godot 解析，不改写实际定位目标。
        if (key.IsGodotPath())
            return key;

        // Preserve the file-system root before sanitizing individual names; otherwise /tmp/save becomes tmp/save.
        var root = Path.GetPathRoot(key) ?? string.Empty;
        var segments = key[root.Length..].Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(SanitizeSegment)
            .ToArray();

        if (segments.Length == 0)
            throw new ArgumentException("Invalid storage key", nameof(key));

        // Resolve the name without touching the file system; the writer creates its parent when needed.
        return Path.Combine(root, Path.Combine(segments));
    }

    #endregion

    #region Exists

    /// <summary>
    ///     检查指定键对应的文件是否存在
    /// </summary>
    /// <param name="key">存储键</param>
    /// <returns>文件存在返回 true，否则返回 false</returns>
    /// <remarks>
    ///     此方法通过同步等待异步操作完成，可能在具有同步上下文的环境（例如 UI 线程、经典 ASP.NET）中导致死锁。
    ///     仅在无法使用异步 API 时使用。如果可能，请优先使用 <see cref="ExistsAsync"/>。
    /// </remarks>
    public bool Exists(string key)
    {
        return ExistsAsync(key).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     异步检查指定键对应的文件是否存在。对物理路径保留访问权限等 I/O 错误。
    /// </summary>
    /// <param name="key">存储键</param>
    /// <returns>表示异步操作的任务，结果为布尔值表示文件是否存在</returns>
    public async Task<bool> ExistsAsync(string key)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var path = ToAbsolutePath(key);
        var physicalPath = ResolveFilePath(path);
        var pathLock = await _lockManager.AcquireLockAsync(ResolveLockKey(path, physicalPath)).ConfigureAwait(false);

        await using (pathLock.ConfigureAwait(false))
        {
            if (path.IsResPath())
            {
                using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
                return file != null;
            }

            // File.Exists also returns false for access and I/O failures, hiding why a save is unavailable.
            try
            {
                return !File.GetAttributes(physicalPath).HasFlag(FileAttributes.Directory);
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                return false;
            }
        }
    }

    #endregion

    #region Read

    /// <summary>
    ///     读取指定键对应的序列化数据并反序列化为指定类型
    /// </summary>
    /// <typeparam name="T">要反序列化的类型</typeparam>
    /// <param name="key">存储键</param>
    /// <returns>反序列化后的对象实例</returns>
    /// <exception cref="FileNotFoundException">当指定键对应的文件不存在时抛出</exception>
    /// <remarks>
    ///     此方法通过同步等待异步操作完成，可能在具有同步上下文的环境（例如 UI 线程、经典 ASP.NET）中导致死锁。
    ///     仅在无法使用异步 API 时使用。如果可能，请优先使用 <see cref="ReadAsync{T}(string)"/>。
    /// </remarks>
    public T Read<T>(string key)
    {
        return ReadAsync<T>(key).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     读取指定键对应的序列化数据，如果文件不存在则返回默认值
    /// </summary>
    /// <typeparam name="T">要反序列化的类型</typeparam>
    /// <param name="key">存储键</param>
    /// <param name="defaultValue">当文件不存在时返回的默认值</param>
    /// <returns>反序列化后的对象实例或默认值</returns>
    public T Read<T>(string key, T defaultValue)
    {
        return ReadCoreAsync(key, useDefault: true, defaultValue).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     异步读取指定键对应的序列化数据并反序列化为指定类型
    /// </summary>
    /// <typeparam name="T">要反序列化的类型</typeparam>
    /// <param name="key">存储键</param>
    /// <returns>表示异步操作的任务，结果为反序列化后的对象实例</returns>
    /// <exception cref="FileNotFoundException">存储键对应的文件或父目录不存在。</exception>
    public Task<T> ReadAsync<T>(string key)
    {
        return ReadCoreAsync<T>(key, useDefault: false, default!);
    }

    private async Task<T> ReadCoreAsync<T>(string key, bool useDefault, T defaultValue)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var path = ToAbsolutePath(key);
        var physicalPath = ResolveFilePath(path);
        var pathLock = await _lockManager.AcquireLockAsync(ResolveLockKey(path, physicalPath)).ConfigureAwait(false);

        await using (pathLock.ConfigureAwait(false))
        {
            string content;
            try
            {
                if (path.IsResPath())
                {
                    // Exported resources can live in a Godot package and cannot be read with System.IO.
                    using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read)
                                     ?? throw new FileNotFoundException($"Storage key not found: {key}", path);
                    content = file.GetAsText();
                }
                else
                {
                    content = await File.ReadAllTextAsync(physicalPath, Encoding.UTF8).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (useDefault && (ex is FileNotFoundException or DirectoryNotFoundException))
            {
                return defaultValue;
            }
            catch (DirectoryNotFoundException ex)
            {
                // Use the same missing-key exception for an absent file and an absent parent directory.
                throw new FileNotFoundException($"Storage key not found: {key}", physicalPath, ex);
            }

            return RequireSerializer().Deserialize<T>(content);
        }
    }

    #endregion

    #region Directory Operations

    /// <summary>
    ///     列举指定路径下的所有子目录名称。
    /// </summary>
    /// <remarks>
    ///     对 <c>user://</c> 与普通物理路径在调用线程完成路径解析后再执行托管目录枚举，
    ///     避免在工作线程直接调用 Godot <see cref="DirAccess" />；对只读 <c>res://</c> 在调用线程使用 <see cref="DirAccess" />。
    /// </remarks>
    /// <param name="path">要列举的路径，空字符串表示 <c>user://</c> 根目录。</param>
    /// <returns>子目录名称列表。</returns>
    public async Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "")
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var fullPath = NormalizeDirectoryPath(path);
        if (fullPath.IsResPath())
        {
            return ListGodotDirectoryEntries(fullPath, directoriesOnly: true);
        }

        // 先在调用线程解析 user:// 为物理路径，再交由托管文件系统执行。
        var physicalPath = ResolveFilePath(fullPath);
        return await Task.Run(() => ListPhysicalDirectoryEntries(physicalPath, directoriesOnly: true))
            .ConfigureAwait(false);
    }

    /// <summary>
    ///     列举指定路径下的所有文件名称。
    /// </summary>
    /// <remarks>
    ///     对 <c>user://</c> 与普通物理路径在调用线程完成路径解析后再执行托管文件枚举；
    ///     对只读 <c>res://</c> 在调用线程使用 <see cref="DirAccess" />。
    /// </remarks>
    /// <param name="path">要列举的路径，空字符串表示 <c>user://</c> 根目录。</param>
    /// <returns>文件名称列表。</returns>
    public async Task<IReadOnlyList<string>> ListFilesAsync(string path = "")
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var fullPath = NormalizeDirectoryPath(path);
        if (fullPath.IsResPath())
        {
            return ListGodotDirectoryEntries(fullPath, directoriesOnly: false);
        }

        var physicalPath = ResolveFilePath(fullPath);
        return await Task.Run(() => ListPhysicalDirectoryEntries(physicalPath, directoriesOnly: false))
            .ConfigureAwait(false);
    }

    /// <summary>
    ///     检查指定路径的目录是否存在。
    /// </summary>
    /// <param name="path">要检查的目录路径。</param>
    /// <returns>如果目录存在则返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    public Task<bool> DirectoryExistsAsync(string path)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var fullPath = NormalizeDirectoryPath(path);
        if (fullPath.IsResPath())
        {
            return Task.FromResult(DirAccess.DirExistsAbsolute(fullPath));
        }

        var physicalPath = ResolveFilePath(fullPath);
        return Task.FromResult(Directory.Exists(physicalPath));
    }

    /// <summary>
    ///     创建目录（递归创建父目录）。
    /// </summary>
    /// <param name="path">要创建的目录路径。</param>
    /// <returns>表示异步操作的任务。</returns>
    /// <exception cref="NotSupportedException">目标位于只读资源路径 <c>res://</c>。</exception>
    public async Task CreateDirectoryAsync(string path)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var fullPath = NormalizeDirectoryPath(path);
        ThrowIfReadOnly(fullPath);
        var physicalPath = ResolveFilePath(fullPath);
        await Task.Run(() => Directory.CreateDirectory(physicalPath)).ConfigureAwait(false);
    }

    private static string NormalizeDirectoryPath(string path)
    {
        return string.IsNullOrEmpty(path) ? "user://" : ToAbsolutePath(path);
    }

    private static List<string> ListPhysicalDirectoryEntries(string physicalPath, bool directoriesOnly)
    {
        if (!Directory.Exists(physicalPath))
        {
            return [];
        }

        var entries = directoriesOnly
            ? Directory.EnumerateDirectories(physicalPath)
            : Directory.EnumerateFiles(physicalPath);

        var result = new List<string>();
        foreach (var entry in entries)
        {
            var name = Path.GetFileName(entry);
            if (string.IsNullOrEmpty(name))
            {
                continue;
            }

            if (name.StartsWith('.'))
            {
                continue;
            }

            result.Add(name);
        }

        return result;
    }

    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Reads res:// directories through live Godot DirAccess.")]
    private static List<string> ListGodotDirectoryEntries(string fullPath, bool directoriesOnly)
    {
        using var dir = DirAccess.Open(fullPath);
        if (dir == null)
        {
            return [];
        }

        dir.ListDirBegin();
        try
        {
            var result = new List<string>();
            while (true)
            {
                var name = dir.GetNext();
                if (string.IsNullOrEmpty(name))
                {
                    break;
                }

                var isDir = dir.CurrentIsDir();
                if (directoriesOnly)
                {
                    if (isDir && !name.StartsWith('.'))
                    {
                        result.Add(name);
                    }
                }
                else if (!isDir && !name.StartsWith('.'))
                {
                    result.Add(name);
                }
            }

            return result;
        }
        finally
        {
            dir.ListDirEnd();
        }
    }

    #endregion

    #region Write

    /// <summary>
    ///     将指定对象序列化并写入到指定键对应的文件中
    /// </summary>
    /// <typeparam name="T">要序列化的对象类型</typeparam>
    /// <param name="key">存储键</param>
    /// <param name="value">要写入的对象实例</param>
    /// <remarks>
    ///     此方法通过同步等待异步操作完成，可能在具有同步上下文的环境（例如 UI 线程、经典 ASP.NET）中导致死锁。
    ///     仅在无法使用异步 API 时使用。如果可能，请优先使用 <see cref="WriteAsync{T}"/>。
    /// </remarks>
    public void Write<T>(string key, T value)
    {
        WriteAsync(key, value).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     异步将指定对象序列化并写入到指定键对应的文件中
    /// </summary>
    /// <typeparam name="T">要序列化的对象类型</typeparam>
    /// <param name="key">存储键</param>
    /// <param name="value">要写入的对象实例</param>
    /// <returns>表示异步操作的任务</returns>
    /// <exception cref="NotSupportedException">目标位于只读资源路径 res://。</exception>
    /// <remarks>
    ///     user:// 在第一次异步等待之前解析为桌面文件路径；完整内容写入同目录临时文件后才替换目标。
    ///     不添加文件扩展名。失败保留原文件，原子替换不承诺断电持久性。
    /// </remarks>
    public async Task WriteAsync<T>(string key, T value)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var path = ToAbsolutePath(key);
        ThrowIfReadOnly(path);
        var activeSerializer = RequireSerializer();
        var physicalPath = ResolveFilePath(path);
        var pathLock = await _lockManager.AcquireLockAsync(ResolveLockKey(path, physicalPath)).ConfigureAwait(false);

        await using (pathLock.ConfigureAwait(false))
        {
            var content = activeSerializer.Serialize(value);
            await AtomicFileWriter.WriteAllTextAsync(physicalPath, content).ConfigureAwait(false);
        }
    }

    private ISerializer RequireSerializer()
    {
        return _serializer ?? throw new InvalidOperationException(
            "An ISerializer must be provided to use typed object serialization methods on GodotFileStorage.");
    }

    private static void ThrowIfReadOnly(string path)
    {
        if (path.IsResPath())
            throw new NotSupportedException("res:// is a read-only resource path. Store saves and settings under user://.");
    }

    #endregion
}
