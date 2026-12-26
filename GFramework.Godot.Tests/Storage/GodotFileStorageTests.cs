// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using GFramework.Core.Concurrency;
using GFramework.Core.Abstractions.Serializer;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Data;
using GFramework.Godot.Storage;
using NUnit.Framework;
using JsonSerializer = GFramework.Game.Serializer.JsonSerializer;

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
        using var storage = new GodotFileStorage(new JsonSerializer(), lockManager: null, key =>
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
        using var storage = new GodotFileStorage(new JsonSerializer(), lockManager: null, _ => path);

        await storage.WriteAsync(key, 42);

        Assert.That(await storage.ExistsAsync(key), Is.True);
        Assert.That(await storage.ReadAsync<int>(key), Is.EqualTo(42));
        await storage.DeleteAsync(key);
        Assert.That(File.Exists(path), Is.False);
        Assert.That(await storage.ExistsAsync(key), Is.False);
        Assert.That(storage.Read(key, defaultValue: -1), Is.EqualTo(-1));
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
        using var storage = new GodotFileStorage(new JsonSerializer(), locks, _ =>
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
        using var storage = new GodotFileStorage(new JsonSerializer(), locks, _ => path);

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
        using var storage = new GodotFileStorage(new JsonSerializer(), lockManager: null, _ => path);

        Assert.That(await storage.ExistsAsync(key), Is.False);
        await Assert.ThrowsAsync<FileNotFoundException>(() => storage.ReadAsync<int>(key));
        Assert.That(storage.Read(key, defaultValue: 19), Is.EqualTo(19));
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
        using var storage = new GodotFileStorage(new JsonSerializer(), lockManager: null, _ => path);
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
        using var storage = new GodotFileStorage(new JsonSerializer(), lockManager: null, _ => _root);

        Assert.That(await storage.ExistsAsync(key), Is.False);
        Assert.Throws<UnauthorizedAccessException>(() => storage.Read(key, defaultValue: 19));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => storage.DeleteAsync(key));
        Assert.That(Directory.Exists(_root), Is.True);
    }

    /// <summary>A custom serializer's I/O failure must propagate even when a read has a missing-file fallback.</summary>
    [Test]
    public async Task ReadWithDefault_WhenSerializerThrowsFileNotFound_ReportsDeserializerFailure()
    {
        var path = Path.Combine(_root, "slot.json");
        await File.WriteAllTextAsync(path, "42");
        using var storage = new GodotFileStorage(new FailingSerializer(), lockManager: null, _ => path);

        Assert.Throws<FileNotFoundException>(() => storage.Read("user://slot.json", defaultValue: 19));
    }

    /// <summary>A single filename resolves against the working directory without requiring a directory segment.</summary>
    [Test]
    public async Task WriteAsync_SingleSegmentKey_RoundTrips()
    {
        var key = $"gframework-godot-storage-{Guid.NewGuid():N}.json";
        using var storage = new GodotFileStorage(new JsonSerializer(), lockManager: null,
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
        using var storage = new GodotFileStorage(new JsonSerializer(), lockManager: null,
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
        using var storage = new GodotFileStorage(new JsonSerializer(), lockManager: null,
            _ => throw new InvalidOperationException("Resolver must not be called"));

        await Assert.ThrowsAsync<NotSupportedException>(() => storage.DeleteAsync("res://save.json"));
    }

    /// <summary>Resource writes fail explicitly without consulting a native resolver.</summary>
    [Test]
    public async Task WriteAsync_ResourcePath_IsRejectedBeforeNativeResolution()
    {
        using var storage = new GodotFileStorage(new JsonSerializer(), lockManager: null,
            _ => throw new InvalidOperationException("Resolver must not be called"));

        await Assert.ThrowsAsync<NotSupportedException>(() => storage.WriteAsync("res://save.json", 42));
    }

    /// <summary>Lossless backups preserve original bytes and unknown data through user-path resolution.</summary>
    [Test]
    public async Task Snapshot_UserPath_PreservesBytesAndCanRestoreOriginalFile()
    {
        using var storage = new GodotFileStorage(new JsonSerializer(), lockManager: null,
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
            Assert.That(storage.DeserializeSnapshot<int>(backup), Is.EqualTo(42));
        });
    }

    /// <summary>Snapshot restore never writes to the packaged resource namespace.</summary>
    [Test]
    public async Task Snapshot_ResourcePath_IsRejected()
    {
        using var storage = new GodotFileStorage(new JsonSerializer(), lockManager: null,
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
        using var storage = new GodotFileStorage(new JsonSerializer(), lockManager: null, key =>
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
        using var storage = new GodotFileStorage(new JsonSerializer(), lockManager: null,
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
    ///     验证省略 <see cref="ISerializer" /> 时调用类型化序列化接口会抛出明确的 <see cref="InvalidOperationException" />，
    ///     而缺失文件带默认值的读取仍返回默认值。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SerializerlessStorage_TypedMethods_Should_ThrowInvalidOperationException()
    {
        var path = Path.Combine(_root, "typed.json");
        using var storage = new GodotFileStorage(serializer: null, lockManager: null, _ => path);

        Assert.That(storage.Read("user://typed.json", defaultValue: 77), Is.EqualTo(77));

        await storage.WriteSnapshotAsync("user://typed.json", new StorageSnapshot("42"u8.ToArray())).ConfigureAwait(false);
        var snapshot = await storage.ReadSnapshotAsync("user://typed.json").ConfigureAwait(false);

        var writeError = await Assert.ThrowsAsync<InvalidOperationException>(() => storage.WriteAsync("user://typed.json", 42))
            .ConfigureAwait(false);
        var readError = await Assert.ThrowsAsync<InvalidOperationException>(() => storage.ReadAsync<int>("user://typed.json"))
            .ConfigureAwait(false);
        var deserializeError = Assert.Throws<InvalidOperationException>(() => storage.DeserializeSnapshot<int>(snapshot));

        Assert.Multiple(() =>
        {
            Assert.That(writeError, Is.Not.Null);
            Assert.That(readError, Is.Not.Null);
            Assert.That(deserializeError, Is.Not.Null);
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
