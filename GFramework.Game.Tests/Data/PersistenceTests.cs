// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Data.Events;
using GFramework.Game.Data;
using GFramework.Game.Storage;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     覆盖全异步 <see cref="FileStorage" /> 与单层 UTF-8 <see cref="UnifiedSettingsDataRepository" /> 的持久化、备份、事件与迁移行为测试。
/// </summary>
[TestFixture]
[Category("Integration")]
public class PersistenceTests
{
    private static string CreateTempRoot()
    {
        var path = Path.Combine(Path.GetTempPath(), "gframework-persistence", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>验证文件存储能够持久化数据，并拒绝包含路径逃逸的非法键。</summary>
    [Test]
    public async Task FileStorage_PersistsDataAndRejectsIllegalKeys()
    {
        var root = CreateTempRoot();
        using var storage = new FileStorage(root, GameTestsJsonContext.CreateSerializer(), ".json");

        var saved = new TestSimpleData { Value = 5 };
        await storage.WriteAsync("folder/item", saved).ConfigureAwait(false);

        var loaded = await storage.ReadAsync<TestSimpleData>("folder/item").ConfigureAwait(false);
        Assert.That(loaded.Value, Is.EqualTo(saved.Value));

        await Assert.ThrowsAsync<ArgumentException>(() => storage.WriteAsync("../escape", new TestSimpleData())).ConfigureAwait(false);
    }

    /// <summary>验证文件存储目录操作拒绝路径穿越与绝对路径、在释放后抛出异常，且只读查询不会创建空目录。</summary>
    [Test]
    public async Task FileStorage_DirectoryOperations_ShouldRejectTraversalEnforceDisposalAndAvoidSideEffectsOnRead()
    {
        var root = CreateTempRoot();
        var storage = new FileStorage(root, GameTestsJsonContext.CreateSerializer(), ".json");

        try
        {
            Assert.That(await storage.ExistsAsync("phantom/nested/key").ConfigureAwait(false), Is.False);
            Assert.That(Directory.Exists(Path.Combine(root, "phantom")), Is.False);

            var rootedPath = Path.GetTempPath();
            foreach (var invalidPath in new[] { "../escape", "sub/../../escape", rootedPath })
            {
                await Assert.ThrowsAsync<ArgumentException>(() => storage.ListDirectoriesAsync(invalidPath)).ConfigureAwait(false);
                await Assert.ThrowsAsync<ArgumentException>(() => storage.ListFilesAsync(invalidPath)).ConfigureAwait(false);
                await Assert.ThrowsAsync<ArgumentException>(() => storage.DirectoryExistsAsync(invalidPath)).ConfigureAwait(false);
                await Assert.ThrowsAsync<ArgumentException>(() => storage.CreateDirectoryAsync(invalidPath)).ConfigureAwait(false);
            }
        }
        finally
        {
            storage.Dispose();
        }

        await Assert.ThrowsAsync<ObjectDisposedException>(() => storage.ListDirectoriesAsync()).ConfigureAwait(false);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => storage.ListFilesAsync()).ConfigureAwait(false);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => storage.DirectoryExistsAsync("sub")).ConfigureAwait(false);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => storage.CreateDirectoryAsync("sub")).ConfigureAwait(false);
    }

    /// <summary>验证统一设置仓库以单层 UTF-8 JSON 保存、重新加载并批量读取已注册的设置数据。</summary>
    [Test]
    public async Task UnifiedSettingsDataRepository_RoundTripsSingleLayerJsonAndLoadAll()
    {
        var root = CreateTempRoot();
        var serializer = GameTestsJsonContext.CreateSerializer();
        using var storage = new FileStorage(root, serializer, ".json");
        using var repo = new UnifiedSettingsDataRepository(
            storage,
            serializer,
            new DataRepositoryOptions { EnableEvents = false });

        var location = new TestDataLocation("settings/choice");
        repo.RegisterDataType(location, typeof(TestSimpleData));

        var data = new TestSimpleData { Value = 42 };
        await repo.SaveAsync(location, data).ConfigureAwait(false);

        // 验证磁盘文件是单层嵌套 JSON 对象，不再存在双层转义字符串。
        var rawJson = await File.ReadAllTextAsync(Path.Combine(root, "settings.json.json")).ConfigureAwait(false);
        var rootNode = JsonNode.Parse(rawJson)!.AsObject();
        Assert.That(rootNode["sections"]!["settings/choice"], Is.InstanceOf<JsonObject>());

        using var storage2 = new FileStorage(root, serializer, ".json");
        using var repo2 = new UnifiedSettingsDataRepository(
            storage2,
            serializer,
            new DataRepositoryOptions { EnableEvents = false });
        repo2.RegisterDataType(location, typeof(TestSimpleData));

        var loaded = await repo2.LoadAsync<TestSimpleData>(location).ConfigureAwait(false);
        Assert.That(loaded.Value, Is.EqualTo(data.Value));

        var all = await repo2.LoadAllAsync().ConfigureAwait(false);
        Assert.That(all.Keys, Contains.Item(location.Key));
        Assert.That(all[location.Key], Is.TypeOf<TestSimpleData>());
    }

    /// <summary>验证统一设置仓库通过 <see cref="SaveMigrationGraph" /> 自动迁移旧版本单层 JSON 文档。</summary>
    [Test]
    public async Task UnifiedSettingsDataRepository_WithSaveMigrationGraph_ShouldMigrateOldDocument()
    {
        var storage = new InMemoryStorage();
        const string legacyJson = """{"version":1,"sections":{"settings/choice":{"LegacyVal":15}}}""";
        await storage.WriteSnapshotAsync("settings.json", new StorageSnapshot(Encoding.UTF8.GetBytes(legacyJson)))
            .ConfigureAwait(false);

        var graph = new SaveMigrationGraph(
        [
            new SaveMigrationStep(
                1,
                2,
                "Rename LegacyVal to Value",
                static (block, _) =>
                {
                    var sections = block.Data["sections"]!.AsObject();
                    var choice = sections["settings/choice"]!.AsObject();
                    choice["Value"] = choice["LegacyVal"]!.GetValue<int>() * 2;
                    choice.Remove("LegacyVal");
                    block.Version = 2;
                    return Task.FromResult(block);
                }),
        ]);

        using var repo = new UnifiedSettingsDataRepository(
            storage,
            GameTestsJsonContext.Default,
            new DataRepositoryOptions { EnableEvents = false },
            migrationGraph: graph,
            targetVersion: 2);

        var location = new TestDataLocation("settings/choice");
        var loaded = await repo.LoadAsync<TestSimpleData>(location).ConfigureAwait(false);
        Assert.That(loaded.Value, Is.EqualTo(30));
    }

    /// <summary>验证统一设置仓库在批量覆盖时会为整个聚合文件创建单层 JSON 备份，并只发送批量事件。</summary>
    [Test]
    public async Task UnifiedSettingsDataRepository_SaveAllAsync_Should_Create_Backup_And_Emit_Only_Batch_Event()
    {
        var root = CreateTempRoot();
        var serializer = GameTestsJsonContext.CreateSerializer();
        var location1 = new TestDataLocation("settings/graphics");
        var location2 = new TestDataLocation("settings/audio");

        using (var seedStorage = new FileStorage(root, serializer, ".json"))
        using (var seedRepository = new UnifiedSettingsDataRepository(
                   seedStorage,
                   serializer,
                   new DataRepositoryOptions { AutoBackup = true, EnableEvents = false }))
        {
            seedRepository.RegisterDataType(location1, typeof(TestSimpleData));
            seedRepository.RegisterDataType(location2, typeof(TestSimpleData));
            await seedRepository.SaveAsync(location1, new TestSimpleData { Value = 1 }).ConfigureAwait(false);
        }

        using var storage = new FileStorage(root, serializer, ".json");
        var context = new TestEventSink();
        using var repository = new UnifiedSettingsDataRepository(
            storage,
            serializer,
            new DataRepositoryOptions { AutoBackup = true, EnableEvents = true },
            publishEvent: context.Publish);
        repository.RegisterDataType(location1, typeof(TestSimpleData));
        repository.RegisterDataType(location2, typeof(TestSimpleData));

        var savedEventCount = 0;
        var batchEventCount = 0;

        context.RegisterEvent<DataSavedEvent<TestSimpleData>>(_ => savedEventCount++);
        context.RegisterEvent<DataBatchSavedEvent>(_ => batchEventCount++);

        await repository.SaveAllAsync(
        [
            (location1, new TestSimpleData { Value = 2 }),
            (location2, new TestSimpleData { Value = 3 }),
        ]).ConfigureAwait(false);

        var current = await repository.LoadAsync<TestSimpleData>(location1).ConfigureAwait(false);
        var backupJson = await File.ReadAllTextAsync(Path.Combine(root, "settings.json.backup.json")).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(current.Value, Is.EqualTo(2));
            Assert.That(savedEventCount, Is.Zero);
            Assert.That(batchEventCount, Is.EqualTo(1));
            Assert.That(backupJson, Does.Contain("settings/graphics"));
            Assert.That(backupJson, Does.Contain("\"Value\":1"));
        });
    }

    /// <summary>验证统一设置仓库在删除某个 section 时会回写聚合文件，并保留删除前的统一文件备份。</summary>
    [Test]
    public async Task UnifiedSettingsDataRepository_DeleteAsync_Should_Persist_Deletion_And_Create_Backup()
    {
        var root = CreateTempRoot();
        var serializer = GameTestsJsonContext.CreateSerializer();
        var location1 = new TestDataLocation("settings/graphics");
        var location2 = new TestDataLocation("settings/audio");

        using (var storage = new FileStorage(root, serializer, ".json"))
        using (var repository = new UnifiedSettingsDataRepository(
                   storage,
                   serializer,
                   new DataRepositoryOptions { AutoBackup = true, EnableEvents = false }))
        {
            repository.RegisterDataType(location1, typeof(TestSimpleData));
            repository.RegisterDataType(location2, typeof(TestSimpleData));

            await repository.SaveAllAsync(
            [
                (location1, new TestSimpleData { Value = 7 }),
                (location2, new TestSimpleData { Value = 11 }),
            ]).ConfigureAwait(false);
        }

        using var verifyStorage = new FileStorage(root, serializer, ".json");
        using var verifyRepository = new UnifiedSettingsDataRepository(
            verifyStorage,
            serializer,
            new DataRepositoryOptions { AutoBackup = true, EnableEvents = false });
        verifyRepository.RegisterDataType(location1, typeof(TestSimpleData));
        verifyRepository.RegisterDataType(location2, typeof(TestSimpleData));

        await verifyRepository.DeleteAsync(location2).ConfigureAwait(false);

        var remaining = await verifyRepository.LoadAsync<TestSimpleData>(location1).ConfigureAwait(false);
        var removedExists = await verifyRepository.ExistsAsync(location2).ConfigureAwait(false);
        var backupJson = await File.ReadAllTextAsync(Path.Combine(root, "settings.json.backup.json")).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(remaining.Value, Is.EqualTo(7));
            Assert.That(removedExists, Is.False);
            Assert.That(backupJson, Does.Contain("settings/audio"));
            Assert.That(backupJson, Does.Contain("\"Value\":11"));
        });
    }

    /// <summary>验证统一设置仓库在保存提交失败时不会污染内存缓存，并且失败修改不会泄漏到后续无关保存。</summary>
    [Test]
    public async Task UnifiedSettingsDataRepository_SaveAsync_When_Persist_Fails_Should_Keep_Cache_Consistent()
    {
        var root = CreateTempRoot();
        var serializer = GameTestsJsonContext.CreateSerializer();
        var primaryLocation = new TestDataLocation("settings/graphics");
        var secondaryLocation = new TestDataLocation("settings/audio");

        using (var seedStorage = new FileStorage(root, serializer, ".json"))
        using (var seedRepository = new UnifiedSettingsDataRepository(
                   seedStorage,
                   serializer,
                   new DataRepositoryOptions { EnableEvents = false }))
        {
            seedRepository.RegisterDataType(primaryLocation, typeof(TestSimpleData));
            seedRepository.RegisterDataType(secondaryLocation, typeof(TestSimpleData));
            await seedRepository.SaveAsync(primaryLocation, new TestSimpleData { Value = 1 }).ConfigureAwait(false);
        }

        using var innerStorage = new FileStorage(root, serializer, ".json");
        var throwingStorage = new ToggleWriteFailureStorage(innerStorage, "settings.json");
        using var repository = new UnifiedSettingsDataRepository(
            throwingStorage,
            serializer,
            new DataRepositoryOptions { EnableEvents = false });
        repository.RegisterDataType(primaryLocation, typeof(TestSimpleData));
        repository.RegisterDataType(secondaryLocation, typeof(TestSimpleData));

        throwingStorage.ThrowOnWrite = true;
        await Assert.ThrowsAsync<IOException>(
            () => repository.SaveAsync(primaryLocation, new TestSimpleData { Value = 99 })).ConfigureAwait(false);

        var cachedAfterFailure = await repository.LoadAsync<TestSimpleData>(primaryLocation).ConfigureAwait(false);
        Assert.That(cachedAfterFailure.Value, Is.EqualTo(1));

        throwingStorage.ThrowOnWrite = false;
        await repository.SaveAsync(secondaryLocation, new TestSimpleData { Value = 7 }).ConfigureAwait(false);

        using var verifyStorage = new FileStorage(root, serializer, ".json");
        using var verifyRepository = new UnifiedSettingsDataRepository(
            verifyStorage,
            serializer,
            new DataRepositoryOptions { EnableEvents = false });
        verifyRepository.RegisterDataType(primaryLocation, typeof(TestSimpleData));
        verifyRepository.RegisterDataType(secondaryLocation, typeof(TestSimpleData));

        var persistedPrimary = await verifyRepository.LoadAsync<TestSimpleData>(primaryLocation).ConfigureAwait(false);
        var persistedSecondary = await verifyRepository.LoadAsync<TestSimpleData>(secondaryLocation).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(persistedPrimary.Value, Is.EqualTo(1));
            Assert.That(persistedSecondary.Value, Is.EqualTo(7));
        });
    }

    /// <summary>验证统一设置仓库在删除提交失败时不会把未提交删除留在缓存里，也不会泄漏到后续保存。</summary>
    [Test]
    public async Task UnifiedSettingsDataRepository_DeleteAsync_When_Persist_Fails_Should_Keep_Cache_Consistent()
    {
        var root = CreateTempRoot();
        var serializer = GameTestsJsonContext.CreateSerializer();
        var primaryLocation = new TestDataLocation("settings/graphics");
        var secondaryLocation = new TestDataLocation("settings/audio");

        using (var seedStorage = new FileStorage(root, serializer, ".json"))
        using (var seedRepository = new UnifiedSettingsDataRepository(
                   seedStorage,
                   serializer,
                   new DataRepositoryOptions { EnableEvents = false }))
        {
            seedRepository.RegisterDataType(primaryLocation, typeof(TestSimpleData));
            seedRepository.RegisterDataType(secondaryLocation, typeof(TestSimpleData));
            await seedRepository.SaveAllAsync(
            [
                (primaryLocation, new TestSimpleData { Value = 3 }),
                (secondaryLocation, new TestSimpleData { Value = 5 }),
            ]).ConfigureAwait(false);
        }

        using var innerStorage = new FileStorage(root, serializer, ".json");
        var throwingStorage = new ToggleWriteFailureStorage(innerStorage, "settings.json");
        using var repository = new UnifiedSettingsDataRepository(
            throwingStorage,
            serializer,
            new DataRepositoryOptions { EnableEvents = false });
        repository.RegisterDataType(primaryLocation, typeof(TestSimpleData));
        repository.RegisterDataType(secondaryLocation, typeof(TestSimpleData));

        throwingStorage.ThrowOnWrite = true;
        await Assert.ThrowsAsync<IOException>(
            () => repository.DeleteAsync(secondaryLocation)).ConfigureAwait(false);

        Assert.That(await repository.ExistsAsync(secondaryLocation).ConfigureAwait(false), Is.True);

        throwingStorage.ThrowOnWrite = false;
        await repository.SaveAsync(primaryLocation, new TestSimpleData { Value = 9 }).ConfigureAwait(false);

        using var verifyStorage = new FileStorage(root, serializer, ".json");
        using var verifyRepository = new UnifiedSettingsDataRepository(
            verifyStorage,
            serializer,
            new DataRepositoryOptions { EnableEvents = false });
        verifyRepository.RegisterDataType(primaryLocation, typeof(TestSimpleData));
        verifyRepository.RegisterDataType(secondaryLocation, typeof(TestSimpleData));

        var persistedPrimary = await verifyRepository.LoadAsync<TestSimpleData>(primaryLocation).ConfigureAwait(false);
        var persistedSecondary = await verifyRepository.LoadAsync<TestSimpleData>(secondaryLocation).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(persistedPrimary.Value, Is.EqualTo(9));
            Assert.That(persistedSecondary.Value, Is.EqualTo(5));
        });
    }

    /// <summary>验证统一设置仓库在启用事件时，只为显式仓库操作发送加载、保存、批量保存和删除事件。</summary>
    [Test]
    public async Task UnifiedSettingsDataRepository_WithEvents_Should_Emit_Only_Public_Operation_Events()
    {
        var root = CreateTempRoot();
        var serializer = GameTestsJsonContext.CreateSerializer();
        using var storage = new FileStorage(root, serializer, ".json");
        var context = new TestEventSink();
        using var repository = new UnifiedSettingsDataRepository(
            storage,
            serializer,
            new DataRepositoryOptions { AutoBackup = true, EnableEvents = true },
            publishEvent: context.Publish);

        var location1 = new TestDataLocation("settings/graphics");
        var location2 = new TestDataLocation("settings/audio");
        repository.RegisterDataType(location1, typeof(TestSimpleData));
        repository.RegisterDataType(location2, typeof(TestSimpleData));

        var loadedEventCount = 0;
        var savedEventCount = 0;
        var batchEventCount = 0;
        var deletedEventCount = 0;

        context.RegisterEvent<DataLoadedEvent<TestSimpleData>>(_ => loadedEventCount++);
        context.RegisterEvent<DataSavedEvent<TestSimpleData>>(_ => savedEventCount++);
        context.RegisterEvent<DataBatchSavedEvent>(_ => batchEventCount++);
        context.RegisterEvent<DataDeletedEvent>(_ => deletedEventCount++);

        _ = await repository.LoadAsync<TestSimpleData>(location1).ConfigureAwait(false);
        await repository.SaveAsync(location1, new TestSimpleData { Value = 5 }).ConfigureAwait(false);
        await repository.SaveAllAsync(
        [
            (location1, new TestSimpleData { Value = 6 }),
            (location2, new TestSimpleData { Value = 7 }),
        ]).ConfigureAwait(false);
        await repository.DeleteAsync(location2).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(loadedEventCount, Is.EqualTo(1));
            Assert.That(savedEventCount, Is.EqualTo(1));
            Assert.That(batchEventCount, Is.EqualTo(1));
            Assert.That(deletedEventCount, Is.EqualTo(1));
        });
    }

    private sealed class TestEventSink
    {
        private readonly Dictionary<Type, List<Action<object>>> _handlers = [];

        /// <summary>注册测试用事件处理器。</summary>
        public void RegisterEvent<T>(Action<T> handler)
        {
            if (!_handlers.TryGetValue(typeof(T), out var handlers))
            {
                handlers = [];
                _handlers.Add(typeof(T), handlers);
            }

            handlers.Add(value => handler((T)value));
        }

        /// <summary>发布测试用通知事件。</summary>
        public void Publish(object notification)
        {
            if (!_handlers.TryGetValue(notification.GetType(), out var handlers))
                return;
            foreach (var handler in handlers)
                handler(notification);
        }
    }

    private sealed class ToggleWriteFailureStorage(IStorage innerStorage, string failingKey) : IStorage
    {
        public bool ThrowOnWrite
        {
            get; set;
        }

        /// <inheritdoc />
        public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) =>
            innerStorage.ExistsAsync(key, cancellationToken);

        /// <inheritdoc />
        public Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken = default) =>
            innerStorage.ReadAsync<T>(key, cancellationToken);

        /// <inheritdoc />
        public Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default)
        {
            ThrowIfNeeded(key);
            return innerStorage.WriteAsync(key, value, cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteAsync(string key, CancellationToken cancellationToken = default) =>
            innerStorage.DeleteAsync(key, cancellationToken);

        /// <inheritdoc />
        public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default) =>
            innerStorage.ReadSnapshotAsync(key, cancellationToken);

        /// <inheritdoc />
        public Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            ThrowIfNeeded(key);
            return innerStorage.WriteSnapshotAsync(key, snapshot, cancellationToken);
        }

        /// <inheritdoc />
        public Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            ThrowIfNeeded(key);
            return innerStorage.TryCreateSnapshotAsync(key, snapshot, cancellationToken);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "", CancellationToken cancellationToken = default) =>
            innerStorage.ListDirectoriesAsync(path, cancellationToken);

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListFilesAsync(string path = "", CancellationToken cancellationToken = default) =>
            innerStorage.ListFilesAsync(path, cancellationToken);

        /// <inheritdoc />
        public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default) =>
            innerStorage.DirectoryExistsAsync(path, cancellationToken);

        /// <inheritdoc />
        public Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default) =>
            innerStorage.CreateDirectoryAsync(path, cancellationToken);

        private void ThrowIfNeeded(string key)
        {
            if (ThrowOnWrite && string.Equals(key, failingKey, StringComparison.Ordinal))
            {
                throw new IOException("Simulated unified settings write failure.");
            }
        }
    }
}
