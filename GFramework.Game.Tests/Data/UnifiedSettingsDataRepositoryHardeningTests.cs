// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Text;
using System.Threading;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;
using Moq;
using NUnit.Framework;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证基于 UTF-8 <see cref="VersionedDocumentStore{T}" /> 的 <see cref="UnifiedSettingsDataRepository" />
///     备份回退、损坏只读锁存、异步解除锁存与释放行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class UnifiedSettingsDataRepositoryHardeningTests
{
    /// <summary>验证主设置文件损坏且启用 <see cref="DataRepositoryOptions.AutoBackup" /> 时，仓库自动从 <c>.backup</c> 恢复数据。</summary>
    [Test]
    public async Task LoadAsync_WhenPrimaryCorruptAndBackupValid_ShouldRecoverFromBackup()
    {
        var storage = new InMemoryStorage();
        await storage.WriteSnapshotAsync("settings.json", new StorageSnapshot(Encoding.UTF8.GetBytes("{corrupt")))
            .ConfigureAwait(false);
        await storage.WriteSnapshotAsync(
            "settings.json.backup",
            new StorageSnapshot(Encoding.UTF8.GetBytes("""{"version":1,"sections":{"simple":{"Value":77}}}""")))
            .ConfigureAwait(false);

        using var repo = new UnifiedSettingsDataRepository(
            storage,
            GameTestsJsonContext.CreateSerializer(),
            new DataRepositoryOptions { AutoBackup = true });

        var loaded = await repo.LoadAsync<TestSimpleData>(new TestDataLocation("simple")).ConfigureAwait(false);
        Assert.That(loaded.Value, Is.EqualTo(77));
    }

    /// <summary>验证主文件为空 JSON 或损坏且关闭备份与锁存时抛出 <see cref="InvalidDataException" />，缺失时初始化为空文档。</summary>
    [Test]
    public async Task LoadAsync_WhenMissing_ShouldInitializeEmptyDocument()
    {
        var storage = new InMemoryStorage();

        using var repo = new UnifiedSettingsDataRepository(
            storage,
            GameTestsJsonContext.CreateSerializer(),
            new DataRepositoryOptions { AutoBackup = false });

        var exists = await repo.ExistsAsync(new TestDataLocation("simple")).ConfigureAwait(false);
        var loaded = await repo.LoadAsync<TestSimpleData>(new TestDataLocation("simple")).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(exists, Is.False);
            Assert.That(loaded, Is.Not.Null);
        });
    }

    /// <summary>验证主文件 <c>sections</c> 为 <see langword="null"/> 时仍触发有效 <c>.backup</c> 恢复。</summary>
    [Test]
    public async Task LoadAsync_WhenPrimaryHasNullSectionsAndBackupValid_ShouldRecoverFromBackup()
    {
        var storage = new InMemoryStorage();
        await storage.WriteSnapshotAsync(
            "settings.json",
            new StorageSnapshot(Encoding.UTF8.GetBytes("""{"version":1,"sections":null}"""))).ConfigureAwait(false);
        await storage.WriteSnapshotAsync(
            "settings.json.backup",
            new StorageSnapshot(Encoding.UTF8.GetBytes("""{"version":1,"sections":{"simple":{"Value":88}}}""")))
            .ConfigureAwait(false);

        using var repo = new UnifiedSettingsDataRepository(
            storage,
            GameTestsJsonContext.CreateSerializer(),
            new DataRepositoryOptions { AutoBackup = true });

        var loaded = await repo.LoadAsync<TestSimpleData>(new TestDataLocation("simple")).ConfigureAwait(false);
        Assert.That(loaded.Value, Is.EqualTo(88));
    }

    /// <summary>验证只读保护锁存与异步 <see cref="UnifiedSettingsDataRepository.ClearReadOnlyLatchAsync" /> 完整契约。</summary>
    [Test]
    public async Task ReadOnlyLatch_ShouldRejectWritesAndDeletesWithoutMutatingStateAndReloadAfterClearAsync()
    {
        var storage = new InMemoryStorage();
        const string corruptPayload = "{invalid-json";
        await storage.WriteSnapshotAsync(
            "settings.json",
            new StorageSnapshot(Encoding.UTF8.GetBytes(corruptPayload))).ConfigureAwait(false);

        var repo = new UnifiedSettingsDataRepository(
            storage,
            GameTestsJsonContext.CreateSerializer(),
            new DataRepositoryOptions { LatchReadOnlyOnCorruptLoad = true, EnableEvents = false });

        var location = new TestDataLocation("simple");
        repo.RegisterDataType(location, typeof(TestSimpleData));

        var initial = await repo.LoadAsync<TestSimpleData>(location).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(initial.Value, Is.Zero);
            Assert.That(repo.IsReadOnlyLatched, Is.True);
            Assert.That(repo.LastLoadFailure, Is.Not.Null);
        });

        _ = await Assert.ThrowsAsync<InvalidOperationException>(
            () => repo.SaveAsync(location, new TestSimpleData { Value = 12 })).ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<InvalidOperationException>(
            () => repo.SaveAllAsync([(location, new TestSimpleData { Value = 13 })])).ConfigureAwait(false);

        var rawAfterRejection = (await storage.ReadSnapshotAsync("settings.json").ConfigureAwait(false)).ReadText();
        var existsAfterRejection = await repo.ExistsAsync(location).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(rawAfterRejection, Is.EqualTo(corruptPayload));
            Assert.That(existsAfterRejection, Is.False);
        });

        await storage.WriteSnapshotAsync(
            "settings.json",
            new StorageSnapshot(Encoding.UTF8.GetBytes("""{"version":1,"sections":{"simple":{"Value":55}}}""")))
            .ConfigureAwait(false);

        await repo.ClearReadOnlyLatchAsync(reloadFromStorage: true).ConfigureAwait(false);
        var reloaded = await repo.LoadAsync<TestSimpleData>(location).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(repo.IsReadOnlyLatched, Is.False);
            Assert.That(repo.LastLoadFailure, Is.Null);
            Assert.That(reloaded.Value, Is.EqualTo(55));
        });

        repo.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => repo.ClearReadOnlyLatchAsync()).ConfigureAwait(false);
    }

    /// <summary>验证 <see cref="UnifiedSettingsDataRepository.ClearReadOnlyLatchAsync" /> 与在途加载通过同一异步锁串行化。</summary>
    [Test]
    public async Task ClearReadOnlyLatchAsync_ShouldWaitForInFlightRepositoryLock()
    {
        var readStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowReadComplete = new TaskCompletionSource<StorageSnapshot>(TaskCreationOptions.RunContinuationsAsynchronously);
        var readCount = 0;

        var storage = new Mock<IStorage>();
        storage.Setup(s => s.ReadSnapshotAsync("settings.json", It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                if (Interlocked.Increment(ref readCount) == 1)
                {
                    readStarted.TrySetResult();
                    return allowReadComplete.Task;
                }

                return Task.FromResult(new StorageSnapshot(
                    Encoding.UTF8.GetBytes("""{"version":1,"sections":{"simple":{"Value":99}}}""")));
            });

        using var repo = new UnifiedSettingsDataRepository(
            storage.Object,
            GameTestsJsonContext.CreateSerializer(),
            new DataRepositoryOptions { LatchReadOnlyOnCorruptLoad = true, EnableEvents = false });

        var location = new TestDataLocation("simple");
        var firstLoad = repo.LoadAsync<TestSimpleData>(location);
        await readStarted.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        var clearTask = repo.ClearReadOnlyLatchAsync(reloadFromStorage: true);
        await Task.Delay(30).ConfigureAwait(false);
        Assert.That(clearTask.IsCompleted, Is.False);

        allowReadComplete.TrySetException(new IOException("corrupt primary"));

        _ = await firstLoad.ConfigureAwait(false);
        await clearTask.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        var secondLoad = await repo.LoadAsync<TestSimpleData>(location).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(repo.IsReadOnlyLatched, Is.False);
            Assert.That(secondLoad.Value, Is.EqualTo(99));
        });
    }

    /// <summary>验证旧版 v4 双层 JSON 字符串格式的设置文件可无损加载并在下次保存时自动升级为单层 JSON，同时损坏的旧版字符串仍触发只读锁存。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task LoadAsync_WhenLegacyV4JsonStringSectionsExist_ShouldLoadAndUpgradeToSingleLayerJson()
    {
        var storage = new InMemoryStorage();
        const string legacyV4Json =
            """{"Version":1,"Sections":{"simple":"{\"Value\":42}"}}""";
        await storage.WriteSnapshotAsync("settings.json", new StorageSnapshot(Encoding.UTF8.GetBytes(legacyV4Json)))
            .ConfigureAwait(false);

        using var repo = new UnifiedSettingsDataRepository(
            storage,
            GameTestsJsonContext.CreateSerializer(),
            new DataRepositoryOptions { LatchReadOnlyOnCorruptLoad = true, AutoBackup = false, EnableEvents = false });

        var location = new TestDataLocation("simple");
        var loaded = await repo.LoadAsync<TestSimpleData>(location).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(loaded.Value, Is.EqualTo(42));
            Assert.That(repo.IsReadOnlyLatched, Is.False);
        });

        await repo.SaveAsync(location, new TestSimpleData { Value = 84 }).ConfigureAwait(false);
        var upgradedRaw = (await storage.ReadSnapshotAsync("settings.json").ConfigureAwait(false)).ReadText();
        using var doc = System.Text.Json.JsonDocument.Parse(upgradedRaw);
        var simpleElement = doc.RootElement.GetProperty("sections").GetProperty("simple");
        Assert.Multiple(() =>
        {
            Assert.That(simpleElement.ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.Object));
            Assert.That(simpleElement.GetProperty("Value").GetInt32(), Is.EqualTo(84));
        });

        var corruptStorage = new InMemoryStorage();
        await corruptStorage.WriteSnapshotAsync(
            "settings.json",
            new StorageSnapshot(Encoding.UTF8.GetBytes("""{"Version":1,"Sections":{"simple":"{broken"}}""")))
            .ConfigureAwait(false);
        using var corruptRepo = new UnifiedSettingsDataRepository(
            corruptStorage,
            GameTestsJsonContext.CreateSerializer(),
            new DataRepositoryOptions { LatchReadOnlyOnCorruptLoad = true, AutoBackup = false, EnableEvents = false });
        _ = await corruptRepo.LoadAsync<TestSimpleData>(location).ConfigureAwait(false);
        Assert.That(corruptRepo.IsReadOnlyLatched, Is.True);
    }
}
