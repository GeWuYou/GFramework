// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text;
using GFramework.Core.Abstractions.Concurrency;
using GFramework.Core.Abstractions.Serializer;
using GFramework.Core.Abstractions.Storage;
using GFramework.Core.Concurrency;
using GFramework.Game.Storage;
using GFramework.Godot.Extensions;
using Godot;
using FileAccess = Godot.FileAccess;

namespace GFramework.Godot.Storage;

/// <summary>
///     Godot 特化的全异步文件存储实现，支持 <c>res://</c>、<c>user://</c> 与普通物理文件路径，
///     支持按 key 细粒度锁保证线程安全，持久化写入先写临时文件再原子替换目标文件。
/// </summary>
/// <remarks>
///     <c>res://</c> 仅用于只读打包资源，且所有 <c>res://</c> 存在性检查、文本读取与目录列举均在首次异步等待前
///     直接在调用方的 Godot 线程同步完成，绝不在 <c>ConfigureAwait(false)</c> 之后跨线程调用 Godot 原生
///     <see cref="FileAccess" /> 或 <see cref="DirAccess" />。
///     存档与设置应使用 <c>user://</c>；公开构造函数会在创建时缓存 <c>user://</c> 物理根目录并在后续调用中通过纯托管路径拼接解析，
///     确保从后台线程池延续（<c>ConfigureAwait(false)</c> / <c>Task.Run</c>）发起的 <c>user://</c> 读写不再跨线程调用 <see cref="ProjectSettings.GlobalizePath" />。
/// </remarks>
public sealed class GodotFileStorage : IStorage, IDisposable
{
    private static readonly Func<string, string> DefaultGlobalizePath = ProjectSettings.GlobalizePath;

    private readonly IAsyncKeyLockManager _lockManager;
    private readonly bool _ownsLockManager;
    private readonly ISerializer? _serializer;
    private readonly GodotFileStorageOptions _options;
    private readonly Func<string, string> _globalizePath;
    private readonly bool _cacheUserRoot;
    private readonly System.Threading.Lock _userRootLock = new();
    private readonly Func<string, bool> _resFileExists;
    private readonly Func<string, string?> _resReadText;
    private readonly Action<string> _warningSink;
    private string? _cachedUserRoot;
    private int _warnedProcessWorkingDirectoryWrite;
    private bool _disposed;

    /// <summary>
    ///     初始化 Godot 文件存储，并在 Godot 原生运行时可用时立即缓存 <c>user://</c> 物理根目录。
    /// </summary>
    /// <remarks>
    ///     当仅使用原始字节快照、存在性检查、删除或目录列举接口（例如配合源生成 JSON 或
    ///     <c>VersionedDocumentStore&lt;T&gt;</c>）时，可省略 <paramref name="serializer" />。
    /// </remarks>
    /// <param name="serializer">可选的对象序列化器实例；仅调用类型化对象读写接口时必需。</param>
    /// <param name="lockManager">
    ///     可选的锁管理器，用于依赖注入。传入外部共享锁管理器时，存储操作保留原始规范化键与大小写，
    ///     以完全兼容按相同键加锁的外部调用方；省略时由内部私有锁管理器自动折叠重复路径分隔符并在 Windows 上归并大小写。
    /// </param>
    public GodotFileStorage(ISerializer? serializer = null, IAsyncKeyLockManager? lockManager = null)
        : this(
            serializer,
            lockManager,
            DefaultGlobalizePath,
            resFileExists: null,
            resReadText: null,
            cacheUserRoot: true,
            options: null)
    {
    }

    /// <summary>
    ///     使用显式 <see cref="GodotFileStorageOptions" /> 创建 Godot 文件存储，支持配置裸相对键归属策略
    ///     （<see cref="GodotRelativeKeyRoot.UserData" /> / <see cref="GodotRelativeKeyRoot.Reject" /> /
    ///     <see cref="GodotRelativeKeyRoot.ProcessWorkingDirectory" />）。
    ///     采用静态工厂方法以避免与 <see cref="GodotFileStorage(ISerializer?, IAsyncKeyLockManager?)" /> 传入 <see langword="null" /> 时产生重载歧义。
    /// </summary>
    /// <param name="options">相对键根目录与诊断告警选项。</param>
    /// <param name="serializer">可选的对象序列化器实例；仅调用类型化对象读写接口时必需。</param>
    /// <param name="lockManager">可选的外部共享锁管理器。</param>
    /// <returns>按指定选项配置的 <see cref="GodotFileStorage" /> 实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    public static GodotFileStorage Create(
        GodotFileStorageOptions options,
        ISerializer? serializer = null,
        IAsyncKeyLockManager? lockManager = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new GodotFileStorage(
            serializer,
            lockManager,
            DefaultGlobalizePath,
            resFileExists: null,
            resReadText: null,
            cacheUserRoot: true,
            options: options);
    }

    /// <summary>
    ///     创建默认将所有裸相对存储键自动归属到 Godot <c>user://</c> 用户数据目录的 <see cref="GodotFileStorage" /> 实例，
    ///     消除遗漏 <c>user://</c> 前缀时误写入进程工作目录的风险。
    /// </summary>
    /// <param name="serializer">可选的对象序列化器实例。</param>
    /// <param name="lockManager">可选的外部共享锁管理器。</param>
    /// <returns>配置为 <see cref="GodotRelativeKeyRoot.UserData" /> 的文件存储实例。</returns>
    public static GodotFileStorage ForUserData(
        ISerializer? serializer = null,
        IAsyncKeyLockManager? lockManager = null)
    {
        return Create(
            new GodotFileStorageOptions { RelativeKeyRoot = GodotRelativeKeyRoot.UserData },
            serializer,
            lockManager);
    }

    /// <summary>
    ///     获取当前实例生效的裸相对存储键解析根目录策略。
    /// </summary>
    public GodotRelativeKeyRoot RelativeKeyRoot => _options.RelativeKeyRoot;

    /// <summary>
    ///     使用显式物理路径解析器与可选 <c>res://</c> 读取委托创建存储实例，支持在无 Godot 原生运行时环境下完成确定性单元测试。
    /// </summary>
    /// <param name="serializer">可选的对象序列化器。</param>
    /// <param name="lockManager">可选的调用方持有锁管理器。</param>
    /// <param name="globalizePath">在异步 I/O 开始前将 <c>user://</c> 路径解析为物理路径的委托。</param>
    /// <param name="resFileExists">可选的 <c>res://</c> 文件存在性探测委托；为空时使用 <see cref="FileAccess.Open" />。</param>
    /// <param name="resReadText">可选的 <c>res://</c> 文本读取委托；为空时使用 <see cref="FileAccess.Open" />。</param>
    /// <param name="cacheUserRoot">
    ///     为 <see langword="true" /> 时在构造阶段缓存 <c>user://</c> 物理根目录并通过托管路径拼接解析子路径，避免后台线程重复调用原生接口；
    ///     为 <see langword="false" /> 时保持逐键调用 <paramref name="globalizePath" /> 以兼容按完整键自定义映射的测试。
    /// </param>
    /// <param name="options">可选的相对键根目录与告警配置选项。</param>
    internal GodotFileStorage(
        ISerializer? serializer,
        IAsyncKeyLockManager? lockManager,
        Func<string, string> globalizePath,
        Func<string, bool>? resFileExists = null,
        Func<string, string?>? resReadText = null,
        bool cacheUserRoot = false,
        GodotFileStorageOptions? options = null)
    {
        _serializer = serializer;
        _options = options ?? new GodotFileStorageOptions();
        _globalizePath = globalizePath ?? throw new ArgumentNullException(nameof(globalizePath));
        _cacheUserRoot = cacheUserRoot;
        _resFileExists = resFileExists ?? DefaultResFileExists;
        _resReadText = resReadText ?? DefaultResReadText;
        _warningSink = _options.WarningSink ?? DefaultPushWarning;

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

        if (_cacheUserRoot)
        {
            TryPreCacheUserRoot();
        }
    }

    /// <summary>
    ///     释放内部创建的锁管理器资源。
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
        // 在首次 await 之前完成 user:// 原生路径解析，保证 Godot 主线程亲和性。
        var logicalPath = ToAbsolutePath(key);
        var path = ResolveSnapshotPath(logicalPath, nameof(key));
        var lockKey = ResolveLockKey(logicalPath, path);
        var pathLock = await _lockManager.AcquireLockAsync(lockKey, cancellationToken).ConfigureAwait(false);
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
        var logicalPath = ToAbsolutePath(key, isWriteOperation: true);
        var path = ResolveSnapshotPath(logicalPath, nameof(key));
        var lockKey = ResolveLockKey(logicalPath, path);
        var pathLock = await _lockManager.AcquireLockAsync(lockKey, cancellationToken).ConfigureAwait(false);
        await using var configuredPathLock = pathLock.ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        var bytes = snapshot.ToArray();
        // 已受理的原子快照替换等待落盘完成，避免中断造成不完整写入。
        await AtomicFileWriter.WriteAsync(path, stream => stream.WriteAsync(bytes, CancellationToken.None).AsTask())
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(snapshot);
        cancellationToken.ThrowIfCancellationRequested();
        var logicalPath = ToAbsolutePath(key, isWriteOperation: true);
        var path = ResolveSnapshotPath(logicalPath, nameof(key));
        var lockKey = ResolveLockKey(logicalPath, path);
        var pathLock = await _lockManager.AcquireLockAsync(lockKey, cancellationToken).ConfigureAwait(false);
        await using var configuredPathLock = pathLock.ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        var bytes = snapshot.ToArray();
        return await AtomicFileWriter.TryCreateExclusiveAsync(path, bytes, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var path = ToAbsolutePath(key);
        ThrowIfReadOnly(path);
        var physicalPath = ResolveFilePath(path);
        var pathLock = await _lockManager.AcquireLockAsync(ResolveLockKey(path, physicalPath), cancellationToken)
            .ConfigureAwait(false);

        await using (pathLock.ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                File.Delete(physicalPath);
            }
            catch (DirectoryNotFoundException)
            {
                // 与目标文件缺失一致，父目录缺失也视为无需删除。
            }
        }
    }

    /// <inheritdoc />
    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var path = ToAbsolutePath(key);

        // res:// 属于只读打包资源且 Godot FileAccess 具有主线程亲和性；
        // 必须在调用线程同步完成检查，绝不能在 await/ConfigureAwait(false) 之后跨线程调用。
        if (path.IsResPath())
        {
            return Task.FromResult(_resFileExists(path));
        }

        var physicalPath = ResolveFilePath(path);
        return ExistsPhysicalAsync(ResolveLockKey(path, physicalPath), physicalPath, cancellationToken);
    }

    private async Task<bool> ExistsPhysicalAsync(string lockKey, string physicalPath, CancellationToken cancellationToken)
    {
        var pathLock = await _lockManager.AcquireLockAsync(lockKey, cancellationToken).ConfigureAwait(false);

        await using (pathLock.ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();
            // File.Exists 会吞掉权限和 I/O 异常，掩盖存档不可用的真实原因。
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

    /// <inheritdoc />
    public Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var path = ToAbsolutePath(key);

        // res:// 为只读打包资源，必须在调用线程直接通过 Godot FileAccess 读取文本，
        // 严禁在 ConfigureAwait(false) 切换到后台线程后再访问 Godot FileAccess。
        if (path.IsResPath())
        {
            var resContent = _resReadText(path)
                             ?? throw new FileNotFoundException($"Storage key not found: {key}", path);
            return Task.FromResult(RequireSerializer().Deserialize<T>(resContent));
        }

        var physicalPath = ResolveFilePath(path);
        return ReadPhysicalAsync<T>(key, ResolveLockKey(path, physicalPath), physicalPath, cancellationToken);
    }

    private async Task<T> ReadPhysicalAsync<T>(
        string key,
        string lockKey,
        string physicalPath,
        CancellationToken cancellationToken)
    {
        var pathLock = await _lockManager.AcquireLockAsync(lockKey, cancellationToken).ConfigureAwait(false);

        await using (pathLock.ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();
            string content;
            try
            {
                content = await File.ReadAllTextAsync(physicalPath, Encoding.UTF8, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (DirectoryNotFoundException ex)
            {
                // 缺失文件与缺失父目录统一抛出 FileNotFoundException。
                throw new FileNotFoundException($"Storage key not found: {key}", physicalPath, ex);
            }

            return RequireSerializer().Deserialize<T>(content);
        }
    }

    /// <inheritdoc />
    public async Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var path = ToAbsolutePath(key, isWriteOperation: true);
        ThrowIfReadOnly(path);
        var activeSerializer = RequireSerializer();
        var physicalPath = ResolveFilePath(path);
        var pathLock = await _lockManager.AcquireLockAsync(ResolveLockKey(path, physicalPath), cancellationToken)
            .ConfigureAwait(false);

        await using (pathLock.ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var content = activeSerializer.Serialize(value);
            await AtomicFileWriter.WriteAllTextAsync(physicalPath, content).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "", CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var fullPath = NormalizeDirectoryPath(path);
        if (fullPath.IsResPath())
        {
            return ListGodotDirectoryEntries(fullPath, directoriesOnly: true);
        }

        // 先在调用线程解析 user:// 为物理路径，再交由托管文件系统执行。
        var physicalPath = ResolveFilePath(fullPath);
        return await Task.Run(() => ListPhysicalDirectoryEntries(physicalPath, directoriesOnly: true), cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> ListFilesAsync(string path = "", CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var fullPath = NormalizeDirectoryPath(path);
        if (fullPath.IsResPath())
        {
            return ListGodotDirectoryEntries(fullPath, directoriesOnly: false);
        }

        var physicalPath = ResolveFilePath(fullPath);
        return await Task.Run(() => ListPhysicalDirectoryEntries(physicalPath, directoriesOnly: false), cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var fullPath = NormalizeDirectoryPath(path);
        if (fullPath.IsResPath())
        {
            return Task.FromResult(DirAccess.DirExistsAbsolute(fullPath));
        }

        var physicalPath = ResolveFilePath(fullPath);
        return Task.FromResult(Directory.Exists(physicalPath));
    }

    /// <inheritdoc />
    public async Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var fullPath = NormalizeDirectoryPath(path, isWriteOperation: true);
        ThrowIfReadOnly(fullPath);
        var physicalPath = ResolveFilePath(fullPath);
        await Task.Run(() => Directory.CreateDirectory(physicalPath), cancellationToken).ConfigureAwait(false);
    }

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
        if (!path.IsUserPath())
        {
            return path;
        }

        if (!_cacheUserRoot)
        {
            return _globalizePath(path);
        }

        var root = GetOrResolveUserRoot();
        return CombineUserRootPath(root, path);
    }

    private void TryPreCacheUserRoot()
    {
        // 在纯托管测试环境中未加载 Godot 原生桥接时，调用 ProjectSettings.GlobalizePath 会触发原生空函数指针崩溃；
        // 先检查 Godot 原生调度上下文是否已初始化，确保仅在 Godot 运行时已就绪或使用注入委托时预缓存。
        if (ReferenceEquals(_globalizePath, DefaultGlobalizePath) && !IsGodotNativeRuntimeInitialized())
        {
            return;
        }

        try
        {
            var resolved = _globalizePath("user://");
            if (!string.IsNullOrWhiteSpace(resolved))
            {
                Volatile.Write(ref _cachedUserRoot, Path.GetFullPath(resolved));
            }
        }
        catch (Exception ex) when (ex is NullReferenceException
            or TypeInitializationException
            or DllNotFoundException
            or EntryPointNotFoundException)
        {
            // 在未加载 Godot 原生运行时的托管测试中延迟到首次访问 user:// 时再解析，避免仅使用普通物理路径时构造失败。
        }
    }

    private static bool IsGodotNativeRuntimeInitialized()
    {
        try
        {
            return global::Godot.Dispatcher.SynchronizationContext is not null;
        }
        catch (Exception ex) when (ex is NullReferenceException
            or TypeInitializationException
            or DllNotFoundException
            or EntryPointNotFoundException)
        {
            return false;
        }
    }

    private string GetOrResolveUserRoot()
    {
        var cached = Volatile.Read(ref _cachedUserRoot);
        if (cached is not null)
        {
            return cached;
        }

        lock (_userRootLock)
        {
            cached = Volatile.Read(ref _cachedUserRoot);
            if (cached is not null)
            {
                return cached;
            }

            var resolved = _globalizePath("user://");
            if (string.IsNullOrWhiteSpace(resolved))
            {
                throw new InvalidOperationException("Failed to resolve Godot user:// root directory to a physical path.");
            }

            var normalizedRoot = Path.GetFullPath(resolved);
            Volatile.Write(ref _cachedUserRoot, normalizedRoot);
            return normalizedRoot;
        }
    }

    /// <summary>
    ///     使用已缓存的 <c>user://</c> 物理根目录以纯托管方式拼接目标子路径并校验目录边界（防止路径穿越）。
    /// </summary>
    /// <param name="userRoot">已解析的 <c>user://</c> 物理根目录。</param>
    /// <param name="userPath">以 <c>user://</c> 开头的虚拟路径。</param>
    /// <returns>落于 <paramref name="userRoot" /> 下的规范物理路径。</returns>
    /// <exception cref="ArgumentException">路径非 <c>user://</c> 或包含非法穿越段时抛出。</exception>
    internal static string CombineUserRootPath(string userRoot, string userPath)
    {
        if (string.IsNullOrWhiteSpace(userRoot))
        {
            throw new ArgumentException("User root directory cannot be empty.", nameof(userRoot));
        }

        if (string.IsNullOrEmpty(userPath) || !userPath.IsUserPath())
        {
            throw new ArgumentException("Expected a user:// virtual path.", nameof(userPath));
        }

        var normalizedRoot = Path.GetFullPath(userRoot);
        var relative = userPath["user://".Length..].Replace('\\', '/');
        if (relative.Contains("..", StringComparison.Ordinal))
        {
            throw new ArgumentException("Storage key cannot contain '..'", nameof(userPath));
        }

        var segments = relative.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0)
        {
            return normalizedRoot;
        }

        var combined = normalizedRoot;
        for (var i = 0; i < segments.Length; i++)
        {
            var segment = segments[i];
            if (string.Equals(segment, ".", StringComparison.Ordinal) ||
                string.Equals(segment, "..", StringComparison.Ordinal))
            {
                throw new ArgumentException("Storage key cannot contain relative traversal segments.", nameof(userPath));
            }

            combined = Path.Combine(combined, segment);
        }

        var fullCombined = Path.GetFullPath(combined);
        var rootWithSep = Path.EndsInDirectorySeparator(normalizedRoot)
            ? normalizedRoot
            : normalizedRoot + Path.DirectorySeparatorChar;
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!string.Equals(fullCombined, normalizedRoot, comparison) &&
            !fullCombined.StartsWith(rootWithSep, comparison))
        {
            throw new ArgumentException("Resolved user:// path escapes the user data root.", nameof(userPath));
        }

        return fullCombined;
    }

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

    private static string SanitizeSegment(string segment)
    {
        return Path.GetInvalidFileNameChars().Aggregate(segment, (current, c) => current.Replace(c, '_'));
    }

    private string ToAbsolutePath(string key, bool isWriteOperation = false)
    {
        var path = NormalizePath(key, out var isBareRelative);
        if (path.IsGodotPath())
        {
            return path;
        }

        if (isBareRelative)
        {
            switch (_options.RelativeKeyRoot)
            {
                case GodotRelativeKeyRoot.UserData:
                    return "user://" + path.Replace('\\', '/');
                case GodotRelativeKeyRoot.Reject:
                    throw new ArgumentException(
                        $"Relative storage key '{key}' is rejected when RelativeKeyRoot is set to Reject. Prefix persistent keys with 'user://' or use a rooted path.",
                        nameof(key));
                case GodotRelativeKeyRoot.ProcessWorkingDirectory:
                default:
                    if (isWriteOperation &&
                        _options.WarnOnProcessWorkingDirectoryWrite &&
                        Interlocked.Exchange(ref _warnedProcessWorkingDirectoryWrite, 1) == 0)
                    {
                        _warningSink(
                            $"GodotFileStorage resolved bare relative key '{key}' against the process working directory. " +
                            "Prefix persistent keys with 'user://' or use GodotFileStorage.ForUserData() to avoid writing outside Godot user data.");
                    }

                    break;
            }
        }

        return Path.GetFullPath(path);
    }

    private static string NormalizePath(string key, out bool isBareRelative)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Storage key cannot be empty", nameof(key));

        key = key.Replace('\\', '/');

        if (key.Contains("..", StringComparison.Ordinal))
            throw new ArgumentException("Storage key cannot contain '..'", nameof(key));

        if (key.IsGodotPath())
        {
            isBareRelative = false;
            return key;
        }

        var root = Path.GetPathRoot(key) ?? string.Empty;
        isBareRelative = root.Length == 0;
        var segments = key[root.Length..].Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(SanitizeSegment)
            .ToArray();

        if (segments.Length == 0)
            throw new ArgumentException("Invalid storage key", nameof(key));

        return isBareRelative
            ? string.Join('/', segments)
            : Path.Combine(root, Path.Combine(segments));
    }

    private string NormalizeDirectoryPath(string path, bool isWriteOperation = false)
    {
        return string.IsNullOrEmpty(path) ? "user://" : ToAbsolutePath(path, isWriteOperation);
    }

    [ExcludeFromCodeCoverage(Justification = "Emits warning through live Godot GD.PushWarning when native runtime is loaded.")]
    private static void DefaultPushWarning(string message)
    {
        if (!IsGodotNativeRuntimeInitialized())
        {
            return;
        }

        try
        {
            GD.PushWarning(message);
        }
        catch (Exception ex) when (ex is NullReferenceException
            or TypeInitializationException
            or DllNotFoundException
            or EntryPointNotFoundException)
        {
            // 纯托管测试环境未加载 Godot 原生库时安全静默，不中断普通物理路径写入。
        }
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
            if (string.IsNullOrEmpty(name) || name.StartsWith('.'))
            {
                continue;
            }

            result.Add(name);
        }

        return result;
    }

    [ExcludeFromCodeCoverage(Justification = "Checks res:// existence through live Godot FileAccess.")]
    private static bool DefaultResFileExists(string path)
    {
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        return file != null;
    }

    [ExcludeFromCodeCoverage(Justification = "Reads res:// text through live Godot FileAccess.")]
    private static string? DefaultResReadText(string path)
    {
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        return file?.GetAsText();
    }

    [ExcludeFromCodeCoverage(Justification = "Reads res:// directories through live Godot DirAccess.")]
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
}
