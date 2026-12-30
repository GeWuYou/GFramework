// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Serializer;
using GFramework.Core.Abstractions.Storage;
using GFramework.Core.Concurrency;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Godot.Storage;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Storage;

/// <summary>
///     Tests user-data file operations through an explicit physical-path resolver without loading the native Godot runtime.
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class GodotFileStorageTests
{
    private string _root = null!;

    /// <summary>Creates an isolated user-data directory.</summary>
    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "gframework-godot-storage-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    /// <summary>Removes only this test's temporary data.</summary>
    [TearDown]
    public void TearDown()
    {
        Directory.Delete(_root, recursive: true);
    }

    /// <summary>Writes a complete user path without appending FileStorage's default .dat extension.</summary>
    [Test]
    public async Task WriteAsync_UserPath_ResolvesBeforeWritingAndPreservesFileName()
    {
        string? resolvedKey = null;
        using var storage = new GodotFileStorage(GodotTestsJsonContext.CreateSerializer(), lockManager: null, key =>
        {
            resolvedKey = key;
            return Path.Combine(_root, key["user://".Length..]);
        });

        await storage.WriteAsync("user://saves/slot_1/save.json", 42);

        var path = Path.Combine(_root, "saves", "slot_1", "save.json");
        Assert.Multiple(() =>
        {
            Assert.That(resolvedKey, Is.EqualTo("user://saves/slot_1/save.json"));
            Assert.That(File.ReadAllText(path), Is.EqualTo("42"));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo("42"u8.ToArray()));
            Assert.That(Directory.GetFiles(Path.GetDirectoryName(path)!), Has.Length.EqualTo(1));
        });
    }

    /// <summary>Reads, checks, and deletes the exact user path written by this adapter.</summary>
    [Test]
    public async Task UserPath_RoundTripsAndDeletes()
    {
        const string key = "user://saves/slot.json";
        var path = Path.Combine(_root, "saves", "slot.json");
        using var storage = new GodotFileStorage(GodotTestsJsonContext.CreateSerializer(), lockManager: null, _ => path);

        await storage.WriteAsync(key, 42);

        Assert.That(await storage.ExistsAsync(key), Is.True);
        Assert.That(await storage.ReadAsync<int>(key), Is.EqualTo(42));
        await storage.DeleteAsync(key);
        Assert.That(File.Exists(path), Is.False);
        Assert.That(await storage.ExistsAsync(key), Is.False);
        await Assert.ThrowsAsync<FileNotFoundException>(() => storage.ReadAsync<int>(key));
        await storage.DeleteAsync(key);
    }

    /// <summary>All file operations resolve user paths before waiting for the same key lock.</summary>
    [Test]
    public async Task UserPath_ResolutionPrecedesSharedLock()
    {
        const string key = "user://slot.json";
        var path = Path.Combine(_root, "slot.json");
        await File.WriteAllTextAsync(path, "42");
        using var locks = new AsyncKeyLockManager();
        var resolutionCount = 0;
        using var storage = new GodotFileStorage(GodotTestsJsonContext.CreateSerializer(), locks, _ =>
        {
            resolutionCount++;
            return path;
        });

        Task<int> read;
        Task<bool> check;
        Task delete;
        await using (await locks.AcquireLockAsync(key))
        {
            read = storage.ReadAsync<int>(key);
            check = storage.ExistsAsync(key);
            delete = storage.DeleteAsync(key);

            Assert.Multiple(() =>
            {
                Assert.That(resolutionCount, Is.EqualTo(3));
                Assert.That(read.IsCompleted, Is.False);
                Assert.That(check.IsCompleted, Is.False);
                Assert.That(delete.IsCompleted, Is.False);
                Assert.That(File.Exists(path), Is.True);
            });
        }

        // The lock does not promise a particular acquisition order after it is released.
        await Task.WhenAll(check, delete);
        try
        {
            Assert.That(await read, Is.EqualTo(42));
        }
        catch (FileNotFoundException)
        {
            Assert.That(File.Exists(path), Is.False);
        }
    }

    /// <summary>
    ///     验证使用外部共享锁管理器时，带相同规范键的存储读取确实等待外部锁（而非绕过锁执行 I/O）。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task UserPath_VariantSlashes_MatchExternalSharedLock()
    {
        const string canonicalKey = "user://saves/slot.json";
        var path = Path.Combine(_root, "saves", "slot.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, "99").ConfigureAwait(false);
        using var locks = new AsyncKeyLockManager();
        using var storage = new GodotFileStorage(GodotTestsJsonContext.CreateSerializer(), locks, _ => path);

        Task<int> readWithBackslash;
        var lockHandle = await locks.AcquireLockAsync(canonicalKey).ConfigureAwait(false);
        await using (lockHandle.ConfigureAwait(false))
        {
            readWithBackslash = storage.ReadAsync<int>("user://saves\\slot.json");
            Assert.Multiple(() =>
            {
                Assert.That(readWithBackslash.IsCompleted, Is.False);
                Assert.That(locks.GetActiveLocks()[canonicalKey].WaitingCount, Is.EqualTo(1));
            });
        }

        Assert.That(await readWithBackslash.ConfigureAwait(false), Is.EqualTo(99));
    }

    /// <summary>Missing reads and deletes do not create a save directory.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task MissingParent_IsMissingWithoutCreatingDirectories(bool useUserPath)
    {
        var parent = Path.Combine(_root, "absent");
        var path = Path.Combine(parent, "slot.json");
        var key = useUserPath ? "user://absent/slot.json" : path;
        using var storage = new GodotFileStorage(GodotTestsJsonContext.CreateSerializer(), lockManager: null, _ => path);

        Assert.That(await storage.ExistsAsync(key), Is.False);
        await Assert.ThrowsAsync<FileNotFoundException>(() => storage.ReadAsync<int>(key));
        await storage.DeleteAsync(key);
        Assert.That(Directory.Exists(parent), Is.False);
    }

    /// <summary>Existence checks report access denied when an existing file's parent cannot be searched.</summary>
    [Test]
    public async Task UserPath_InaccessibleParent_ReportsExistenceFailure()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Ignore("This test requires Unix directory search permissions.");
            return;
        }

        const string key = "user://locked/slot.json";
        var parent = Directory.CreateDirectory(Path.Combine(_root, "locked")).FullName;
        var path = Path.Combine(parent, "slot.json");
        await File.WriteAllTextAsync(path, "42");
        using var storage = new GodotFileStorage(GodotTestsJsonContext.CreateSerializer(), lockManager: null, _ => path);
        var originalMode = File.GetUnixFileMode(parent);
        File.SetUnixFileMode(parent, UnixFileMode.UserRead | UnixFileMode.UserWrite);

        try
        {
            try
            {
                // Privileged runners may still be able to search this directory despite its mode bits.
                _ = File.GetAttributes(path);
                Assert.Ignore("This account can search a directory without execute permission.");
            }
            catch (UnauthorizedAccessException)
            {
                // The filesystem denied the independent probe; the storage must surface that same failure.
            }

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => storage.ExistsAsync(key));
        }
        finally
        {
            File.SetUnixFileMode(parent, originalMode);
        }
    }

    /// <summary>A directory key is not a file and its I/O errors are not treated as missing data.</summary>
    [Test]
    public async Task UserPath_TargetIsDirectory_ReportsReadAndDeleteFailures()
    {
        const string key = "user://directory";
        using var storage = new GodotFileStorage(GodotTestsJsonContext.CreateSerializer(), lockManager: null, _ => _root);

        Assert.That(await storage.ExistsAsync(key), Is.False);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => storage.ReadAsync<int>(key));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => storage.DeleteAsync(key));
        Assert.That(Directory.Exists(_root), Is.True);
    }

    /// <summary>A custom serializer's I/O failure must propagate cleanly from asynchronous reads.</summary>
    [Test]
    public async Task ReadAsync_WhenSerializerThrowsFileNotFound_ReportsDeserializerFailure()
    {
        var path = Path.Combine(_root, "slot.json");
        await File.WriteAllTextAsync(path, "42");
        using var storage = new GodotFileStorage(new FailingSerializer(), lockManager: null, _ => path);

        await Assert.ThrowsAsync<FileNotFoundException>(() => storage.ReadAsync<int>("user://slot.json"));
    }

    /// <summary>A single filename resolves against the working directory without requiring a directory segment.</summary>
    [Test]
    public async Task WriteAsync_SingleSegmentKey_RoundTrips()
    {
        var key = $"gframework-godot-storage-{Guid.NewGuid():N}.json";
        using var storage = new GodotFileStorage(GodotTestsJsonContext.CreateSerializer(), lockManager: null,
            _ => throw new InvalidOperationException("Ordinary paths do not need native resolution"));

        try
        {
            await storage.WriteAsync(key, 42);
            Assert.That(await storage.ReadAsync<int>(key), Is.EqualTo(42));
            await storage.DeleteAsync(key);
            Assert.That(await storage.ExistsAsync(key), Is.False);
        }
        finally
        {
            File.Delete(key);
        }
    }

    /// <summary>Ordinary absolute paths retain their root and support a managed round trip without the engine.</summary>
    [Test]
    public async Task WriteAsync_AbsolutePath_PreservesRootAndRoundTrips()
    {
        var path = Path.Combine(_root, "nested", "save.json");
        using var storage = new GodotFileStorage(GodotTestsJsonContext.CreateSerializer(), lockManager: null,
            _ => throw new InvalidOperationException("Ordinary paths do not need native resolution"));

        await storage.WriteAsync(path, 42);

        Assert.That(File.Exists(path), Is.True);
        Assert.That(await storage.ReadAsync<int>(path), Is.EqualTo(42));
    }

    /// <summary>Serialization failure preserves an existing save and does not create temporary output.</summary>
    [Test]
    public async Task WriteAsync_WhenSerializationFails_PreservesPreviousSave()
    {
        var path = Path.Combine(_root, "save.json");
        await File.WriteAllTextAsync(path, "old valid save");
        using var storage = new GodotFileStorage(new FailingSerializer(), lockManager: null, _ => path);

        await Assert.ThrowsAsync<InvalidOperationException>(() => storage.WriteAsync("user://save.json", 42));

        Assert.Multiple(() =>
        {
            Assert.That(File.ReadAllText(path), Is.EqualTo("old valid save"));
            Assert.That(Directory.GetFiles(_root), Has.Length.EqualTo(1));
        });
    }

    /// <summary>Resource deletion fails explicitly without entering the native API.</summary>
    [Test]
    public async Task DeleteAsync_ResourcePath_IsRejectedBeforeNativeResolution()
    {
        using var storage = new GodotFileStorage(GodotTestsJsonContext.CreateSerializer(), lockManager: null,
            _ => throw new InvalidOperationException("Resolver must not be called"));

        await Assert.ThrowsAsync<NotSupportedException>(() => storage.DeleteAsync("res://save.json"));
    }

    /// <summary>Resource writes fail explicitly without consulting a native resolver.</summary>
    [Test]
    public async Task WriteAsync_ResourcePath_IsRejectedBeforeNativeResolution()
    {
        using var storage = new GodotFileStorage(GodotTestsJsonContext.CreateSerializer(), lockManager: null,
            _ => throw new InvalidOperationException("Resolver must not be called"));

        await Assert.ThrowsAsync<NotSupportedException>(() => storage.WriteAsync("res://save.json", 42));
    }

    /// <summary>
    ///     验证只读 <c>res://</c> 的存在性探测与读取在首次异步等待前于调用线程同步完成，
    ///     绝不在 <c>ConfigureAwait(false)</c> 之后跨线程调用 Godot 原生 <c>FileAccess</c>（即使同键存在外部异步锁）。
    /// </summary>
    [Test]
    public async Task ResourcePath_ExistsAndRead_Should_ExecuteSynchronouslyOnCallerThreadBeforeAsyncContinuation()
    {
        const string key = "res://configs/balance.json";
        var callerThreadId = Environment.CurrentManagedThreadId;
        var existsThreadId = -1;
        var readThreadId = -1;
        using var locks = new AsyncKeyLockManager();
        using var storage = new GodotFileStorage(
            GodotTestsJsonContext.CreateSerializer(),
            locks,
            _ => throw new InvalidOperationException("GlobalizePath must not be called for res://."),
            resFileExists: path =>
            {
                existsThreadId = Environment.CurrentManagedThreadId;
                return string.Equals(path, key, StringComparison.Ordinal);
            },
            resReadText: path =>
            {
                readThreadId = Environment.CurrentManagedThreadId;
                return string.Equals(path, key, StringComparison.Ordinal) ? "123" : null;
            });

        // 即使外部持有同键异步锁，只读 res:// 访问也绝不先 await 锁再切到后台线程调 Godot 原生 API。
        await using (await locks.AcquireLockAsync(key))
        {
            var existsTask = storage.ExistsAsync(key);
            var readTask = storage.ReadAsync<int>(key);

            Assert.Multiple(() =>
            {
                Assert.That(existsTask.IsCompletedSuccessfully, Is.True);
                Assert.That(readTask.IsCompletedSuccessfully, Is.True);
                Assert.That(existsThreadId, Is.EqualTo(callerThreadId));
                Assert.That(readThreadId, Is.EqualTo(callerThreadId));
                Assert.That(existsTask.Result, Is.True);
                Assert.That(readTask.Result, Is.EqualTo(123));
            });
        }
    }

    /// <summary>验证缺失的 <c>res://</c> 资源在调用线程同步返回不存在或抛出 <see cref="FileNotFoundException" />。</summary>
    [Test]
    public async Task ResourcePath_MissingFile_Should_ReportMissingSynchronouslyOnCallerThread()
    {
        var callerThreadId = Environment.CurrentManagedThreadId;
        var probeThreadId = -1;
        using var storage = new GodotFileStorage(
            GodotTestsJsonContext.CreateSerializer(),
            lockManager: null,
            _ => throw new InvalidOperationException("GlobalizePath must not be called for res://."),
            resFileExists: _ =>
            {
                probeThreadId = Environment.CurrentManagedThreadId;
                return false;
            },
            resReadText: _ =>
            {
                probeThreadId = Environment.CurrentManagedThreadId;
                return null;
            });

        var existsTask = storage.ExistsAsync("res://missing.json");
        Assert.Multiple(() =>
        {
            Assert.That(existsTask.IsCompletedSuccessfully, Is.True);
            Assert.That(existsTask.Result, Is.False);
            Assert.That(probeThreadId, Is.EqualTo(callerThreadId));
        });

        await Assert.ThrowsAsync<FileNotFoundException>(() => storage.ReadAsync<int>("res://missing.json"));
        Assert.That(probeThreadId, Is.EqualTo(callerThreadId));
    }

    /// <summary>Lossless backups preserve original bytes and unknown data through user-path resolution.</summary>
    [Test]
    public async Task Snapshot_UserPath_PreservesBytesAndCanRestoreOriginalFile()
    {
        using var storage = new GodotFileStorage(GodotTestsJsonContext.CreateSerializer(), lockManager: null,
            key => Path.Combine(_root, key["user://".Length..]));
        var source = Path.Combine(_root, "source.json");
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF, 52, 50, 32, 32 };
        await File.WriteAllBytesAsync(source, bytes);
        var snapshot = await storage.ReadSnapshotAsync("user://source.json");
        await storage.WriteSnapshotAsync("user://backups/original", snapshot);
        await storage.WriteAsync("user://source.json", 99);
        var backup = await storage.ReadSnapshotAsync("user://backups/original");
        await storage.WriteSnapshotAsync("user://source.json", backup);
        Assert.Multiple(() =>
        {
            Assert.That(File.ReadAllBytes(source), Is.EqualTo(bytes));
            Assert.That(GodotTestsJsonContext.CreateSerializer().Deserialize<int>(backup.ReadText()), Is.EqualTo(42));
        });
    }

    /// <summary>Snapshot restore never writes to the packaged resource namespace.</summary>
    [Test]
    public async Task Snapshot_ResourcePath_IsRejected()
    {
        using var storage = new GodotFileStorage(GodotTestsJsonContext.CreateSerializer(), lockManager: null,
            _ => throw new InvalidOperationException("Resolver must not be called"));
        await Assert.ThrowsAsync<ArgumentException>(() => storage.ReadSnapshotAsync("res://save.json"));
    }

    /// <summary>
    ///     验证目录创建、存在性检查与文件/子目录列举均在调用线程解析 <c>user://</c> 后走托管文件系统，并排除以点开头的隐藏条目。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task DirectoryOperations_UserPath_ResolveAndRoundTrip()
    {
        var resolveCalls = 0;
        using var storage = new GodotFileStorage(GodotTestsJsonContext.CreateSerializer(), lockManager: null, key =>
        {
            resolveCalls++;
            var relative = key["user://".Length..].TrimStart('/');
            return string.IsNullOrEmpty(relative) ? _root : Path.Combine(_root, relative);
        });

        var initialExists = await storage.DirectoryExistsAsync("user://saves");
        var initialDirs = await storage.ListDirectoriesAsync("user://saves");
        var initialFiles = await storage.ListFilesAsync("user://saves");

        Assert.Multiple(() =>
        {
            Assert.That(initialExists, Is.False);
            Assert.That(initialDirs, Is.Empty);
            Assert.That(initialFiles, Is.Empty);
        });

        await storage.CreateDirectoryAsync("user://saves/slot_1");
        await storage.CreateDirectoryAsync("user://saves/.hidden");
        await storage.WriteAsync("user://saves/meta.json", 7);
        await storage.WriteAsync("user://saves/.hidden.cfg", 1);

        var exists = await storage.DirectoryExistsAsync("user://saves");
        var dirs = await storage.ListDirectoriesAsync("user://saves");
        var files = await storage.ListFilesAsync("user://saves");
        var rootDirs = await storage.ListDirectoriesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(exists, Is.True);
            Assert.That(dirs, Is.EqualTo((string[])["slot_1"]));
            Assert.That(files, Is.EqualTo((string[])["meta.json"]));
            Assert.That(rootDirs, Does.Contain("saves"));
            Assert.That(resolveCalls, Is.GreaterThanOrEqualTo(8));
        });
    }

    /// <summary>
    ///     验证对只读 <c>res://</c> 路径创建目录会被立即拒绝且不触发原生路径解析。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task CreateDirectoryAsync_ResourcePath_IsRejectedBeforeNativeResolution()
    {
        using var storage = new GodotFileStorage(GodotTestsJsonContext.CreateSerializer(), lockManager: null,
            _ => throw new InvalidOperationException("Resolver must not be called"));

        await Assert.ThrowsAsync<NotSupportedException>(() => storage.CreateDirectoryAsync("res://generated"));
    }

    /// <summary>
    ///     验证省略 <see cref="ISerializer" /> 时，<see cref="GodotFileStorage" /> 仍可完整支持原始字节快照、
    ///     <see cref="VersionedDocumentStore{T}" />、存在性检查、删除与目录操作。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SerializerlessStorage_Should_SupportSnapshotsVersionedDocumentsAndDirectoryOperations()
    {
        using var storage = new GodotFileStorage(
            serializer: null,
            lockManager: null,
            key =>
            {
                var relative = key["user://".Length..].TrimStart('/');
                return string.IsNullOrEmpty(relative) ? _root : Path.Combine(_root, relative);
            });

        var store = new VersionedDocumentStore<string>(
            storage,
            "user://profiles/campaign.json",
            static value => value,
            static raw => DocumentParseResult.Valid(raw));

        var saveResult = await store.SaveAsync("{\"version\":1}").ConfigureAwait(false);
        var loadResult = await store.LoadAsync().ConfigureAwait(false);
        var files = await storage.ListFilesAsync("user://profiles").ConfigureAwait(false);
        var existsBeforeDelete = await storage.ExistsAsync("user://profiles/campaign.json").ConfigureAwait(false);
        await storage.DeleteAsync("user://profiles/campaign.json").ConfigureAwait(false);
        var existsAfterDelete = await storage.ExistsAsync("user://profiles/campaign.json").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(saveResult.Status, Is.EqualTo(DocumentSaveStatus.Saved));
            Assert.That(loadResult.Status, Is.EqualTo(DocumentLoadStatus.Valid));
            Assert.That(loadResult.Value, Is.EqualTo("{\"version\":1}"));
            Assert.That(files, Is.EqualTo((string[])["campaign.json"]));
            Assert.That(existsBeforeDelete, Is.True);
            Assert.That(existsAfterDelete, Is.False);
        });
    }

    /// <summary>
    ///     验证省略 <see cref="ISerializer" /> 时调用类型化序列化接口会抛出明确的 <see cref="InvalidOperationException" />。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SerializerlessStorage_TypedMethods_Should_ThrowInvalidOperationException()
    {
        var path = Path.Combine(_root, "typed.json");
        using var storage = new GodotFileStorage(serializer: null, lockManager: null, _ => path);

        await storage.WriteSnapshotAsync("user://typed.json", new StorageSnapshot("42"u8.ToArray())).ConfigureAwait(false);

        var writeError = await Assert.ThrowsAsync<InvalidOperationException>(() => storage.WriteAsync("user://typed.json", 42))
            .ConfigureAwait(false);
        var readError = await Assert.ThrowsAsync<InvalidOperationException>(() => storage.ReadAsync<int>("user://typed.json"))
            .ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(writeError, Is.Not.Null);
            Assert.That(readError, Is.Not.Null);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotFileStorage.TryCreateSnapshotAsync" /> 使用排他建档语义，不会覆盖已有物理文件并拒绝 <c>res://</c>。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task TryCreateSnapshotAsync_Should_CreateOnceAndRejectResourcePaths()
    {
        using var storage = new GodotFileStorage(
            serializer: null,
            lockManager: null,
            key => Path.Combine(_root, key["user://".Length..].TrimStart('/')));

        var first = new StorageSnapshot(System.Text.Encoding.UTF8.GetBytes("initial"));
        var second = new StorageSnapshot(System.Text.Encoding.UTF8.GetBytes("overwrite"));

        var createdFirst = await storage.TryCreateSnapshotAsync("user://exclusive/profile.json", first).ConfigureAwait(false);
        var createdSecond = await storage.TryCreateSnapshotAsync("user://exclusive/profile.json", second).ConfigureAwait(false);
        var readBack = await storage.ReadSnapshotAsync("user://exclusive/profile.json").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(createdFirst, Is.True);
            Assert.That(createdSecond, Is.False);
            Assert.That(readBack.ReadText(), Is.EqualTo("initial"));
        });

        await Assert.ThrowsAsync<ArgumentException>(() => storage.TryCreateSnapshotAsync("res://exclusive.json", first)).ConfigureAwait(false);
    }

    /// <summary>
    ///     验证启用 <c>user://</c> 根目录缓存时，仅在构造阶段于创建线程调用一次路径解析器，
    ///     后续从后台线程池（<see cref="Task.Run(Func{Task})" />）发起的所有 <c>user://</c> 读写与目录操作均走纯托管路径拼接而不再次触发原生调用。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task CachedUserRoot_Should_ResolveOnceOnCreatorThreadAndSupportBackgroundThreadPoolOperations()
    {
        var creatorThreadId = Environment.CurrentManagedThreadId;
        var resolveCalls = 0;
        string? lastResolvedKey = null;

        using var storage = new GodotFileStorage(
            GodotTestsJsonContext.CreateSerializer(),
            lockManager: null,
            key =>
            {
                Assert.That(
                    Environment.CurrentManagedThreadId,
                    Is.EqualTo(creatorThreadId),
                    "Cached user:// resolution must not call GlobalizePath from a background ThreadPool thread.");
                Interlocked.Increment(ref resolveCalls);
                lastResolvedKey = key;
                return _root;
            },
            cacheUserRoot: true);

        await Task.Run(async () =>
        {
            await storage.CreateDirectoryAsync("user://saves/slot_bg").ConfigureAwait(false);
            await storage.WriteAsync("user://saves/slot_bg/profile.json", 777).ConfigureAwait(false);
            var exists = await storage.ExistsAsync("user://saves/slot_bg/profile.json").ConfigureAwait(false);
            var value = await storage.ReadAsync<int>("user://saves/slot_bg/profile.json").ConfigureAwait(false);
            var snapshot = await storage.ReadSnapshotAsync("user://saves/slot_bg/profile.json").ConfigureAwait(false);
            await storage.WriteSnapshotAsync("user://saves/slot_bg/backup.json", snapshot).ConfigureAwait(false);
            var files = await storage.ListFilesAsync("user://saves/slot_bg").ConfigureAwait(false);
            var dirs = await storage.ListDirectoriesAsync("user://saves").ConfigureAwait(false);
            await storage.DeleteAsync("user://saves/slot_bg/backup.json").ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(exists, Is.True);
                Assert.That(value, Is.EqualTo(777));
                Assert.That(files, Does.Contain("profile.json"));
                Assert.That(files, Does.Contain("backup.json"));
                Assert.That(dirs, Is.EqualTo((string[])["slot_bg"]));
            });
        }).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(resolveCalls, Is.EqualTo(1));
            Assert.That(lastResolvedKey, Is.EqualTo("user://"));
            Assert.That(
                GodotFileStorage.CombineUserRootPath(_root, "user://saves/nested/data.json"),
                Is.EqualTo(Path.GetFullPath(Path.Combine(_root, "saves", "nested", "data.json"))));
            Assert.That(
                GodotFileStorage.CombineUserRootPath(_root, "user://"),
                Is.EqualTo(Path.GetFullPath(_root)));
            Assert.Throws<ArgumentException>(() => GodotFileStorage.CombineUserRootPath(_root, "user://../escape.json"));
            Assert.Throws<ArgumentException>(() => GodotFileStorage.CombineUserRootPath(_root, "user://./escape.json"));
        });
    }

    /// <summary>
    ///     验证构造阶段因原生运行时未就绪而跳过预缓存后，首次访问 <c>user://</c> 时延迟缓存一次并可供后续后台线程复用。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task CachedUserRoot_WhenEagerPreCacheFailsWithNativeAbsent_Should_LazilyCacheOnce()
    {
        var calls = 0;
        using var storage = new GodotFileStorage(
            GodotTestsJsonContext.CreateSerializer(),
            lockManager: null,
            key =>
            {
                var attempt = Interlocked.Increment(ref calls);
                if (attempt == 1)
                {
                    throw new DllNotFoundException("Simulated Godot native interop unavailable during construction.");
                }

                Assert.That(key, Is.EqualTo("user://"));
                return _root;
            },
            cacheUserRoot: true);

        await storage.WriteAsync("user://lazy/first.json", 11).ConfigureAwait(false);
        var readBack = await Task.Run(() => storage.ReadAsync<int>("user://lazy/first.json")).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(calls, Is.EqualTo(2));
            Assert.That(readBack, Is.EqualTo(11));
        });
    }

    /// <summary>Simulates failures from a custom serializer and its dependencies.</summary>
    private sealed class FailingSerializer : ISerializer
    {
        /// <inheritdoc />
        public string Serialize<T>(T value)
        {
            throw new InvalidOperationException("Cannot serialize this save");
        }

        /// <inheritdoc />
        public T Deserialize<T>(string data)
        {
            throw new FileNotFoundException("Cannot load a required deserialization dependency");
        }
    }
}
