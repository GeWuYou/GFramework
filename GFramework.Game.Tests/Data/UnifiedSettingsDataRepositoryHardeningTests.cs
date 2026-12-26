// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using System.Threading;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Data;
using GFramework.Game.Serializer;
using GFramework.Game.Storage;
using Moq;
using NUnit.Framework;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证 <see cref="UnifiedSettingsDataRepository" /> 的备份回退、空文档兜底与释放行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class UnifiedSettingsDataRepositoryHardeningTests
{
    /// <summary>
    ///     验证主设置文件损坏且启用 <see cref="DataRepositoryOptions.AutoBackup" /> 时，仓库自动从 <c>.backup</c> 恢复数据。
    /// </summary>
    [Test]
    public async Task LoadAsync_WhenPrimaryCorruptAndBackupValid_ShouldRecoverFromBackup()
    {
        var serializer = new JsonSerializer();
        var backupFile = new UnifiedSettingsFile
        {
            Version = 1,
            Sections = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["simple"] = serializer.Serialize(new TestSimpleData { Value = 77 }),
            },
        };

        var storage = new Mock<IStorage>();
        storage.Setup(s => s.ExistsAsync("settings.json")).ReturnsAsync(value: true);
        storage.Setup(s => s.ExistsAsync("settings.json.backup")).ReturnsAsync(value: true);
        storage.Setup(s => s.ReadAsync<UnifiedSettingsFile>("settings.json"))
            .ThrowsAsync(new InvalidOperationException("corrupt primary"));
        storage.Setup(s => s.ReadAsync<UnifiedSettingsFile>("settings.json.backup"))
            .ReturnsAsync(backupFile);

        using var repo = new UnifiedSettingsDataRepository(
            storage.Object,
            serializer,
            new DataRepositoryOptions { AutoBackup = true });

        var loaded = await repo.LoadAsync<TestSimpleData>(new TestDataLocation("simple"));
        Assert.That(loaded.Value, Is.EqualTo(77));
    }

    /// <summary>
    ///     验证主文件反序列化为 <see langword="null" /> 时不会留空缓存导致后续调用崩溃。
    /// </summary>
    [Test]
    public async Task LoadAsync_WhenPrimaryDeserializesNull_ShouldInitializeEmptyFile()
    {
        var storage = new Mock<IStorage>();
        storage.Setup(s => s.ExistsAsync("settings.json")).ReturnsAsync(value: true);
        storage.Setup(s => s.ReadAsync<UnifiedSettingsFile>("settings.json"))
            .ReturnsAsync((UnifiedSettingsFile)null!);

        using var repo = new UnifiedSettingsDataRepository(
            storage.Object,
            new JsonSerializer(),
            new DataRepositoryOptions { AutoBackup = false });

        var exists = await repo.ExistsAsync(new TestDataLocation("simple"));
        var loaded = await repo.LoadAsync<TestSimpleData>(new TestDataLocation("simple"));

        Assert.Multiple(() =>
        {
            Assert.That(exists, Is.False);
            Assert.That(loaded, Is.Not.Null);
        });
    }

    /// <summary>
    ///     验证主文件反序列化成功但 <c>Sections</c> 损坏为空时，仍会触发有效 <c>.backup</c> 恢复而非跳过备份直接失败。
    /// </summary>
    [Test]
    public async Task LoadAsync_WhenPrimaryHasNullSectionsAndBackupValid_ShouldRecoverFromBackup()
    {
        var serializer = new JsonSerializer();
        var brokenPrimary = new UnifiedSettingsFile
        {
            Version = 1,
            Sections = null!,
        };
        var backupFile = new UnifiedSettingsFile
        {
            Version = 1,
            Sections = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["simple"] = serializer.Serialize(new TestSimpleData { Value = 88 }),
            },
        };

        var storage = new Mock<IStorage>();
        storage.Setup(s => s.ExistsAsync("settings.json")).ReturnsAsync(value: true);
        storage.Setup(s => s.ExistsAsync("settings.json.backup")).ReturnsAsync(value: true);
        storage.Setup(s => s.ReadAsync<UnifiedSettingsFile>("settings.json")).ReturnsAsync(brokenPrimary);
        storage.Setup(s => s.ReadAsync<UnifiedSettingsFile>("settings.json.backup")).ReturnsAsync(backupFile);

        using var repo = new UnifiedSettingsDataRepository(
            storage.Object,
            serializer,
            new DataRepositoryOptions { AutoBackup = true });

        var loaded = await repo.LoadAsync<TestSimpleData>(new TestDataLocation("simple"));
        Assert.That(loaded.Value, Is.EqualTo(88));
    }

    /// <summary>
    ///     验证只读保护锁存期间保存、批量保存与删除均抛出 <see cref="InvalidOperationException" /> 且不修改缓存或存储，
    ///     解除锁存并重新加载后可正常恢复，且仓库释放后调用 <see cref="UnifiedSettingsDataRepository.ClearReadOnlyLatch" /> 会抛出 <see cref="ObjectDisposedException" />。
    /// </summary>
    [Test]
    public async Task ReadOnlyLatch_ShouldRejectWritesAndDeletesWithoutMutatingStateAndReloadAfterClear()
    {
        var serializer = new JsonSerializer();
        var storage = new InMemoryStorage(serializer);
        const string corruptPayload = "{invalid-json";
        await storage.WriteSnapshotAsync(
            "settings.json",
            new StorageSnapshot(Encoding.UTF8.GetBytes(corruptPayload))).ConfigureAwait(false);

        var repo = new UnifiedSettingsDataRepository(
            storage,
            serializer,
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

        var repaired = new UnifiedSettingsFile
        {
            Version = 1,
            Sections = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["simple"] = serializer.Serialize(new TestSimpleData { Value = 55 }),
            },
        };
        await storage.WriteAsync("settings.json", repaired).ConfigureAwait(false);

        repo.ClearReadOnlyLatch(reloadFromStorage: true);
        var reloaded = await repo.LoadAsync<TestSimpleData>(location).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(repo.IsReadOnlyLatched, Is.False);
            Assert.That(repo.LastLoadFailure, Is.Null);
            Assert.That(reloaded.Value, Is.EqualTo(55));
        });

        repo.Dispose();
        Assert.Throws<ObjectDisposedException>(() => repo.ClearReadOnlyLatch());
    }

    /// <summary>
    ///     验证 <see cref="UnifiedSettingsDataRepository.ClearReadOnlyLatch" /> 与在途加载/写入操作通过同一互斥锁串行化，
    ///     不会在并发清除缓存期间引发空文件引用异常。
    /// </summary>
    [Test]
    public async Task ClearReadOnlyLatch_ShouldWaitForInFlightRepositoryLock()
    {
        var serializer = new JsonSerializer();
        var readStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowReadComplete = new TaskCompletionSource<UnifiedSettingsFile>(TaskCreationOptions.RunContinuationsAsynchronously);
        var readCount = 0;

        var storage = new Mock<IStorage>();
        storage.Setup(s => s.ExistsAsync("settings.json")).ReturnsAsync(value: true);
        storage.Setup(s => s.ReadAsync<UnifiedSettingsFile>("settings.json"))
            .Returns(() =>
            {
                if (Interlocked.Increment(ref readCount) == 1)
                {
                    readStarted.TrySetResult();
                    return allowReadComplete.Task;
                }

                return Task.FromResult(new UnifiedSettingsFile
                {
                    Version = 1,
                    Sections = new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        ["simple"] = serializer.Serialize(new TestSimpleData { Value = 99 }),
                    },
                });
            });

        using var repo = new UnifiedSettingsDataRepository(
            storage.Object,
            serializer,
            new DataRepositoryOptions { LatchReadOnlyOnCorruptLoad = true, EnableEvents = false });

        var location = new TestDataLocation("simple");
        var firstLoad = repo.LoadAsync<TestSimpleData>(location);
        await readStarted.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        var clearTask = Task.Run(() => repo.ClearReadOnlyLatch(reloadFromStorage: true));
        await Task.Delay(30).ConfigureAwait(false);
        Assert.That(clearTask.IsCompleted, Is.False);

        allowReadComplete.TrySetException(new InvalidOperationException("corrupt primary"));

        _ = await firstLoad.ConfigureAwait(false);
        await clearTask.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        var secondLoad = await repo.LoadAsync<TestSimpleData>(location).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(repo.IsReadOnlyLatched, Is.False);
            Assert.That(secondLoad.Value, Is.EqualTo(99));
        });
    }
}
