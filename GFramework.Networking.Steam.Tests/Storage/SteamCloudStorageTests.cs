// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Serializer;
using GFramework.Core.Abstractions.Storage;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Storage;
using NUnit.Framework;

namespace GFramework.Networking.Steam.Tests.Storage;

/// <summary>
///     验证 <see cref="ISteamRemoteStorage" />、<see cref="InMemorySteamRemoteStorage" />、
///     <see cref="NullSteamRemoteStorage" /> 与全异步 <see cref="SteamCloudStorage" /> 的读写、原始字节快照、排他建档、配额与路径校验契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed partial class SteamCloudStorageTests
{
    /// <summary>验证内存 Steam Cloud 后端支持读写、配额统计、超额拒绝、云开关门控与删除。</summary>
    [Test]
    public void InMemorySteamRemoteStorage_ShouldEnforceQuotaAndCloudFlags()
    {
        var remote = new InMemorySteamRemoteStorage(totalQuotaBytes: 16);
        var small = new byte[10];
        var overflow = new byte[10];

        var wroteFirst = remote.WriteAllBytes("slot1/save.dat", small);
        var wroteOverflow = remote.WriteAllBytes("slot2/save.dat", overflow);
        var gotQuota = remote.TryGetQuota(out var quota);

        remote.IsCloudEnabledForApp = false;
        var wroteDisabled = remote.WriteAllBytes("slot1/save.dat", [1, 2]);
        remote.IsCloudEnabledForApp = true;

        var deleted = remote.DeleteFile("slot1/save.dat");

        Assert.Multiple(() =>
        {
            Assert.That(wroteFirst, Is.True);
            Assert.That(wroteOverflow, Is.False);
            Assert.That(gotQuota, Is.True);
            Assert.That(quota.TotalBytes, Is.EqualTo(16UL));
            Assert.That(quota.UsedBytes, Is.EqualTo(10UL));
            Assert.That(quota.AvailableBytes, Is.EqualTo(6UL));
            Assert.That(wroteDisabled, Is.False);
            Assert.That(deleted, Is.True);
            Assert.That(remote.FileExists("slot1/save.dat"), Is.False);
        });
    }

    /// <summary>验证 SteamCloudStorage 实现全异步 IStorage，支持原始字节、字符串、自定义序列化对象、一等快照与虚拟目录列举。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SteamCloudStorage_ShouldSupportBinaryTextSnapshotsTypedPayloadsAndVirtualDirectories()
    {
        var remote = new InMemorySteamRemoteStorage();
        var storage = new SteamCloudStorage(remote, new AotJsonSerializer(), keyPrefix: "profile");

        await storage.CreateDirectoryAsync("saves/slot1").ConfigureAwait(false);
        await storage.WriteAsync("raw.bin", new byte[] { 1, 2, 3, 4 }).ConfigureAwait(false);
        await storage.WriteAsync("notes.txt", "hello-cloud").ConfigureAwait(false);
        await storage.WriteAsync("saves/slot1/data.json", new CloudProfileDto("Ada", 9)).ConfigureAwait(false);
        await storage.WriteAsync("saves/slot2/data.json", new CloudProfileDto("Grace", 12)).ConfigureAwait(false);

        var firstSnap = new StorageSnapshot(Encoding.UTF8.GetBytes("{\"v\":1}"));
        var secondSnap = new StorageSnapshot(Encoding.UTF8.GetBytes("{\"v\":2}"));
        var createdFirst = await storage.TryCreateSnapshotAsync("meta.json", firstSnap).ConfigureAwait(false);
        var createdSecond = await storage.TryCreateSnapshotAsync("meta.json", secondSnap).ConfigureAwait(false);
        var loadedSnap = await storage.ReadSnapshotAsync("meta.json").ConfigureAwait(false);
        await storage.WriteSnapshotAsync("meta.json", secondSnap).ConfigureAwait(false);
        var overwrittenSnap = await storage.ReadSnapshotAsync("meta.json").ConfigureAwait(false);

        var raw = await storage.ReadAsync<byte[]>("raw.bin").ConfigureAwait(false);
        var text = await storage.ReadAsync<string>("notes.txt").ConfigureAwait(false);
        var dto = await storage.ReadAsync<CloudProfileDto>("saves/slot1/data.json").ConfigureAwait(false);
        var rootFiles = await storage.ListFilesAsync().ConfigureAwait(false);
        var saveDirs = await storage.ListDirectoriesAsync("saves").ConfigureAwait(false);
        var savesExists = await storage.DirectoryExistsAsync("saves").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(createdFirst, Is.True);
            Assert.That(createdSecond, Is.False);
            Assert.That(loadedSnap.Fingerprint, Is.EqualTo(firstSnap.Fingerprint));
            Assert.That(overwrittenSnap.Fingerprint, Is.EqualTo(secondSnap.Fingerprint));
            Assert.That(raw, Is.EqualTo((byte[])[1, 2, 3, 4]));
            Assert.That(text, Is.EqualTo("hello-cloud"));
            Assert.That(dto, Is.EqualTo(new CloudProfileDto("Ada", 9)));
            Assert.That(rootFiles, Is.EqualTo((string[])["meta.json", "notes.txt", "raw.bin"]));
            Assert.That(saveDirs, Is.EqualTo((string[])["slot1", "slot2"]));
            Assert.That(savesExists, Is.True);
            Assert.That(remote.FileExists("profile/saves/slot1/data.json"), Is.True);
        });

        await storage.DeleteAsync("notes.txt").ConfigureAwait(false);
        Assert.That(await storage.ExistsAsync("notes.txt").ConfigureAwait(false), Is.False);
    }

    /// <summary>验证 SteamCloudStorage 拒绝路径穿越、空键、取消令牌以及未提供序列化器时的对象读写，且 NullSteamRemoteStorage 安全降级。</summary>
    [Test]
    public async Task SteamCloudStorage_AndNullRemote_ShouldRejectInvalidPathsCancellationAndDegradeSafely()
    {
        var remote = new InMemorySteamRemoteStorage();
        var rawOnlyStorage = new SteamCloudStorage(remote);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync().ConfigureAwait(false);

        _ = await Assert.ThrowsAsync<ArgumentException>(() => rawOnlyStorage.ExistsAsync("../escape", CancellationToken.None)).ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<ArgumentException>(() => rawOnlyStorage.ExistsAsync("C:bad", CancellationToken.None)).ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<FileNotFoundException>(() => rawOnlyStorage.ReadAsync<string>("missing", CancellationToken.None)).ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => rawOnlyStorage.WriteAsync("dto", new CloudProfileDto("A", 1), CancellationToken.None)).ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<OperationCanceledException>(() => rawOnlyStorage.ExistsAsync("any", cts.Token)).ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<OperationCanceledException>(() => rawOnlyStorage.ReadSnapshotAsync("any", cts.Token)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(NullSteamRemoteStorage.Instance.IsAvailable, Is.False);
            Assert.That(NullSteamRemoteStorage.Instance.FileExists("any"), Is.False);
            Assert.That(NullSteamRemoteStorage.Instance.ReadAllBytes("any"), Is.Null);
            Assert.That(NullSteamRemoteStorage.Instance.WriteAllBytes("any", Encoding.UTF8.GetBytes("x")), Is.False);
            Assert.That(NullSteamRemoteStorage.Instance.ListFiles(), Is.Empty);
            Assert.That(NullSteamRemoteStorage.Instance.TryGetQuota(out _), Is.False);
        });
    }

    /// <summary>验证共享同一 <see cref="ISteamRemoteStorage" /> 后端的两个 <see cref="SteamCloudStorage" /> 实例并发调用 <see cref="SteamCloudStorage.TryCreateSnapshotAsync" /> 时严格互斥，不会双双返回成功并互相覆写。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task TryCreateSnapshotAsync_TwoWrappersSharingOneBackend_ShouldSerializeExclusively()
    {
        var backend = new SlowProbeSteamRemoteStorage();
        var storageA = new SteamCloudStorage(backend, keyPrefix: "shared");
        var storageB = new SteamCloudStorage(backend, keyPrefix: "shared");
        var snapA = new StorageSnapshot(Encoding.UTF8.GetBytes("payload-from-A"));
        var snapB = new StorageSnapshot(Encoding.UTF8.GetBytes("payload-from-B"));

        using var startBarrier = new Barrier(2);
        var taskA = Task.Run(async () =>
        {
            startBarrier.SignalAndWait();
            return await storageA.TryCreateSnapshotAsync("race.bin", snapA).ConfigureAwait(false);
        });
        var taskB = Task.Run(async () =>
        {
            startBarrier.SignalAndWait();
            return await storageB.TryCreateSnapshotAsync("race.bin", snapB).ConfigureAwait(false);
        });

        var results = await Task.WhenAll(taskA, taskB).ConfigureAwait(false);
        var persisted = await storageA.ReadSnapshotAsync("race.bin").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(results.Count(static r => r), Is.EqualTo(1));
            Assert.That(results.Count(static r => !r), Is.EqualTo(1));
            Assert.That(backend.WriteCount, Is.EqualTo(1));
            Assert.That(persisted.Fingerprint, Is.EqualTo(results[0] ? snapA.Fingerprint : snapB.Fingerprint));
        });
    }

    /// <summary>
    ///     验证 Steam 离线（<c>!IsAvailable</c>）时 <see cref="SteamCloudStorage" /> 抛出 <see cref="IOException" />
    ///     而非 <see cref="FileNotFoundException" />（避免上层 <c>VersionedDocumentStore</c> 误判为 <c>Missing</c>），
    ///     且文件存在但 <see cref="ISteamRemoteStorage.DeleteFile" /> 返回 <see langword="false" /> 时 <see cref="SteamCloudStorage.DeleteAsync" /> 抛出 <see cref="IOException" />。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SteamCloudStorage_WhenOfflineOrDeleteFails_ShouldThrowIOExceptionNotFileNotFound()
    {
        var offlineStorage = new SteamCloudStorage(NullSteamRemoteStorage.Instance);

        var readEx = await Assert.ThrowsAsync<IOException>(() => offlineStorage.ReadAsync<string>("save.json")).ConfigureAwait(false);
        var snapEx = await Assert.ThrowsAsync<IOException>(() => offlineStorage.ReadSnapshotAsync("save.json")).ConfigureAwait(false);
        var writeEx = await Assert.ThrowsAsync<IOException>(() => offlineStorage.WriteAsync("save.json", "payload")).ConfigureAwait(false);
        var writeSnapEx = await Assert.ThrowsAsync<IOException>(() =>
            offlineStorage.WriteSnapshotAsync("save.json", new StorageSnapshot([1, 2, 3]))).ConfigureAwait(false);
        var tryCreateEx = await Assert.ThrowsAsync<IOException>(() =>
            offlineStorage.TryCreateSnapshotAsync("save.json", new StorageSnapshot([1, 2, 3]))).ConfigureAwait(false);
        var deleteOfflineEx = await Assert.ThrowsAsync<IOException>(() => offlineStorage.DeleteAsync("save.json")).ConfigureAwait(false);

        var failingDeleteBackend = new FailingDeleteRemoteStorage();
        failingDeleteBackend.WriteAllBytes("locked.dat", [9, 8, 7]);
        var deleteStorage = new SteamCloudStorage(failingDeleteBackend);
        var deleteFailedEx = await Assert.ThrowsAsync<IOException>(() => deleteStorage.DeleteAsync("locked.dat")).ConfigureAwait(false);
        await deleteStorage.DeleteAsync("absent.dat").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(readEx, Is.TypeOf<IOException>());
            Assert.That(snapEx, Is.TypeOf<IOException>());
            Assert.That(writeEx, Is.TypeOf<IOException>());
            Assert.That(writeSnapEx, Is.TypeOf<IOException>());
            Assert.That(tryCreateEx, Is.TypeOf<IOException>());
            Assert.That(deleteOfflineEx, Is.TypeOf<IOException>());
            Assert.That(deleteFailedEx, Is.TypeOf<IOException>());
        });
    }

    /// <summary>
    ///     验证 <see cref="SteamworksRemoteStorage" /> 在后台线程调用时通过 <see cref="SteamMainThreadDispatcher" />
    ///     封送回 Steam 主线程执行原生委托。
    /// </summary>
    [Test]
    public void SteamworksRemoteStorage_ExecuteOnMainThread_ShouldMarshalBackgroundCallsToOwnerThread()
    {
        var dispatcher = new SteamMainThreadDispatcher();
        var ownerThreadId = Environment.CurrentManagedThreadId;
        dispatcher.BindCurrentThread();
        var storage = new SteamworksRemoteStorage(
            static () => true,
            log: null,
            mainThreadDispatcher: dispatcher,
            operationTimeout: TimeSpan.FromSeconds(5));

        var executedThreadId = 0;
        var bgTask = Task.Run(() =>
            storage.ExecuteOnMainThread(
                () =>
                {
                    executedThreadId = Environment.CurrentManagedThreadId;
                    return 42;
                },
                fallback: -1,
                operationLabel: "TestMarshal"));

        // 保持在已绑定的主线程上等待入队并排空，避免 async await 切换到其他线程池线程。
        Assert.That(SpinWait.SpinUntil(() => dispatcher.PendingActionCount > 0, TimeSpan.FromSeconds(3)), Is.True);
        dispatcher.Drain();
        var result = bgTask.GetAwaiter().GetResult();

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(42));
            Assert.That(executedThreadId, Is.EqualTo(ownerThreadId));
        });
    }

    /// <summary>
    ///     验证 Steam 主线程调度超时时，<see cref="SteamworksRemoteStorage" /> 将失败传播为 <see cref="IOException" />
    ///     而非吞掉为 <see langword="false" />/<see langword="null" />：
    ///     不会令 <see cref="SteamCloudStorage.ReadAsync{T}" />/<see cref="SteamCloudStorage.ReadSnapshotAsync" /> 误抛 <see cref="FileNotFoundException" />，
    ///     不会令 <see cref="SteamCloudStorage.TryCreateSnapshotAsync" /> 误判缺失并覆盖现有存档，
    ///     同时正常排空下对真实不存在的文件仍保持抛出 <see cref="FileNotFoundException" />。
    /// </summary>
    [Test]
    public void SteamworksRemoteStorage_WhenMainThreadDispatchTimesOut_ShouldThrowIOExceptionAndNeverOverwriteOrReportMissing()
    {
        var dispatcher = new SteamMainThreadDispatcher();
        dispatcher.BindCurrentThread();
        var backing = new InMemorySteamRemoteStorage();
        var originalBytes = Encoding.UTF8.GetBytes("{\"slot\":1,\"hp\":100}");
        Assert.That(backing.WriteAllBytes("saves/slot1.json", originalBytes), Is.True);

        var remote = new SteamworksRemoteStorage(
            static () => true,
            log: null,
            mainThreadDispatcher: dispatcher,
            operationTimeout: TimeSpan.FromMilliseconds(40),
            innerOperations: backing);
        var storage = new SteamCloudStorage(remote, keyPrefix: "saves");

        // 后台线程发起调用，但已绑定的主线程不排空队列，迫使主线程封送超时。
        var readEx = Task.Run(() => Assert.ThrowsAsync<IOException>(() => storage.ReadAsync<string>("slot1.json")))
            .GetAwaiter().GetResult();
        var readSnapEx = Task.Run(() => Assert.ThrowsAsync<IOException>(() => storage.ReadSnapshotAsync("slot1.json")))
            .GetAwaiter().GetResult();
        var createEx = Task.Run(() => Assert.ThrowsAsync<IOException>(() =>
                storage.TryCreateSnapshotAsync("slot1.json", new StorageSnapshot(Encoding.UTF8.GetBytes("OVERWRITE")))))
            .GetAwaiter().GetResult();
        var deleteEx = Task.Run(() => Assert.ThrowsAsync<IOException>(() => storage.DeleteAsync("slot1.json")))
            .GetAwaiter().GetResult();
        var existsEx = Task.Run(() => Assert.ThrowsAsync<IOException>(() => storage.ExistsAsync("slot1.json")))
            .GetAwaiter().GetResult();

        // 排空此前因超时被原子放弃的排队项，确保后续主线程调用正常工作且原存档完好无损。
        dispatcher.Drain();
        var missingEx = Assert.ThrowsAsync<FileNotFoundException>(() => storage.ReadAsync<string>("confirmed-missing.json"))
            .GetAwaiter().GetResult();
        var persistedBytes = backing.ReadAllBytes("saves/slot1.json");

        Assert.Multiple(() =>
        {
            Assert.That(readEx, Is.TypeOf<IOException>());
            Assert.That(readSnapEx, Is.TypeOf<IOException>());
            Assert.That(createEx, Is.TypeOf<IOException>());
            Assert.That(deleteEx, Is.TypeOf<IOException>());
            Assert.That(existsEx, Is.TypeOf<IOException>());
            Assert.That(missingEx, Is.TypeOf<FileNotFoundException>());
            Assert.That(persistedBytes, Is.EqualTo(originalBytes));
        });
    }

    /// <summary>
    ///     验证后台线程与 Steam 主线程并发通过共享 <see cref="SteamworksRemoteStorage" /> 调用
    ///     <see cref="SteamCloudStorage.TryCreateSnapshotAsync" /> 时不会发生交叉持锁死锁，且仍保持严格排他建档语义。
    /// </summary>
    [Test]
    public void SteamCloudStorage_TryCreateSnapshotAsync_ConcurrentMainThreadAndBackground_ShouldNotDeadlockAndRemainExclusive()
    {
        var dispatcher = new SteamMainThreadDispatcher();
        dispatcher.BindCurrentThread();
        var backing = new InMemorySteamRemoteStorage();
        var remote = new SteamworksRemoteStorage(
            static () => true,
            log: null,
            mainThreadDispatcher: dispatcher,
            operationTimeout: TimeSpan.FromSeconds(5),
            innerOperations: backing);

        var storageMain = new SteamCloudStorage(remote, keyPrefix: "race");
        var storageBg = new SteamCloudStorage(remote, keyPrefix: "race");
        var mainSnap = new StorageSnapshot(Encoding.UTF8.GetBytes("from-main-thread"));
        var bgSnap = new StorageSnapshot(Encoding.UTF8.GetBytes("from-bg-thread"));

        // 1. 后台线程先发起 TryCreateSnapshotAsync 并阻塞在等待 Steam 主线程排空。
        var bgTask = Task.Run(() => storageBg.TryCreateSnapshotAsync("slot.bin", bgSnap));
        Assert.That(SpinWait.SpinUntil(() => dispatcher.PendingActionCount > 0, TimeSpan.FromSeconds(3)), Is.True);

        // 2. 在主线程排空前，主线程自身也调用 TryCreateSnapshotAsync；若后台线程跨调度持锁此处将死锁。
        var mainCreated = storageMain.TryCreateSnapshotAsync("slot.bin", mainSnap).GetAwaiter().GetResult();

        // 3. 主线程随后排空队列，后台线程的原子建档在主线程看到文件已存在并干净返回 false，不覆写主线程写入。
        dispatcher.Drain();
        Assert.That(bgTask.Wait(TimeSpan.FromSeconds(3)), Is.True);
        var bgCreated = bgTask.GetAwaiter().GetResult();
        var persisted = storageMain.ReadSnapshotAsync("slot.bin").GetAwaiter().GetResult();

        Assert.Multiple(() =>
        {
            Assert.That(mainCreated, Is.True);
            Assert.That(bgCreated, Is.False);
            Assert.That(persisted.Fingerprint, Is.EqualTo(mainSnap.Fingerprint));
        });
    }

    private sealed class FailingDeleteRemoteStorage : ISteamRemoteStorage
    {
        private readonly InMemorySteamRemoteStorage _inner = new();

        /// <inheritdoc />
        public bool IsAvailable => _inner.IsAvailable;

        /// <inheritdoc />
        public bool IsCloudEnabledForAccount => _inner.IsCloudEnabledForAccount;

        /// <inheritdoc />
        public bool IsCloudEnabledForApp => _inner.IsCloudEnabledForApp;

        /// <inheritdoc />
        public bool FileExists(string fileName) => _inner.FileExists(fileName);

        /// <inheritdoc />
        public int GetFileSize(string fileName) => _inner.GetFileSize(fileName);

        /// <inheritdoc />
        public byte[]? ReadAllBytes(string fileName) => _inner.ReadAllBytes(fileName);

        /// <inheritdoc />
        public bool WriteAllBytes(string fileName, byte[] data) => _inner.WriteAllBytes(fileName, data);

        /// <inheritdoc />
        public bool DeleteFile(string fileName) => false;

        /// <inheritdoc />
        public IReadOnlyList<SteamCloudFileInfo> ListFiles() => _inner.ListFiles();

        /// <inheritdoc />
        public bool TryGetQuota(out SteamCloudQuota quota) => _inner.TryGetQuota(out quota);
    }

    /// <summary>云存档序列化测试模型。</summary>
    /// <param name="Name">玩家名称。</param>
    /// <param name="Level">等级。</param>
    private sealed record CloudProfileDto(string Name, int Level);

    [JsonSerializable(typeof(CloudProfileDto))]
    private sealed partial class CloudTestJsonContext : JsonSerializerContext;

    /// <summary>基于源生成 System.Text.Json 元数据的测试序列化器。</summary>
    private sealed class AotJsonSerializer : ISerializer
    {
        private static readonly JsonSerializerOptions s_options = new()
        {
            TypeInfoResolver = CloudTestJsonContext.Default,
        };

        /// <inheritdoc />
        public string Serialize<T>(T value) =>
            JsonSerializer.Serialize(value, s_options.GetTypeInfo(typeof(T)));

        /// <inheritdoc />
        public T Deserialize<T>(string data) =>
            (T)JsonSerializer.Deserialize(data, s_options.GetTypeInfo(typeof(T)))!;
    }

    /// <summary>在存在性探测与写入之间注入微小窗口的测试后端，用于放大并发竞争并验证跨包装器互斥锁有效性。</summary>
    private sealed class SlowProbeSteamRemoteStorage : ISteamRemoteStorage
    {
        private readonly InMemorySteamRemoteStorage _inner = new();
        private int _writeCount;

        /// <summary>获取实际写入次数。</summary>
        public int WriteCount => Volatile.Read(ref _writeCount);

        /// <inheritdoc />
        public bool IsAvailable => _inner.IsAvailable;

        /// <inheritdoc />
        public bool IsCloudEnabledForAccount => _inner.IsCloudEnabledForAccount;

        /// <inheritdoc />
        public bool IsCloudEnabledForApp => _inner.IsCloudEnabledForApp;

        /// <inheritdoc />
        public bool FileExists(string fileName)
        {
            var exists = _inner.FileExists(fileName);
            if (!exists)
            {
                Thread.Sleep(20);
            }

            return exists;
        }

        /// <inheritdoc />
        public int GetFileSize(string fileName) => _inner.GetFileSize(fileName);

        /// <inheritdoc />
        public byte[]? ReadAllBytes(string fileName) => _inner.ReadAllBytes(fileName);

        /// <inheritdoc />
        public bool WriteAllBytes(string fileName, byte[] data)
        {
            Interlocked.Increment(ref _writeCount);
            return _inner.WriteAllBytes(fileName, data);
        }

        /// <inheritdoc />
        public bool DeleteFile(string fileName) => _inner.DeleteFile(fileName);

        /// <inheritdoc />
        public IReadOnlyList<SteamCloudFileInfo> ListFiles() => _inner.ListFiles();

        /// <inheritdoc />
        public bool TryGetQuota(out SteamCloudQuota quota) => _inner.TryGetQuota(out quota);
    }
}
