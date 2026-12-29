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
