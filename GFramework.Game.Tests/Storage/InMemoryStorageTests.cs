// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using System.Text;
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

namespace GFramework.Game.Tests.Storage;

/// <summary>
///     验证 <see cref="InMemoryStorage" /> 的对象读写、快照备份、URI 键兼容、虚拟目录与线程安全行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class InMemoryStorageTests
{
    /// <summary>
    ///     验证对象读写、缺失键异常与默认值回退语义。
    /// </summary>
    [Test]
    public async Task ReadWriteDelete_Should_RoundTripAndHandleMissingKeys()
    {
        var storage = new InMemoryStorage(new JsonSerializer());

        Assert.Multiple(() =>
        {
            Assert.That(storage.Exists("profile/score"), Is.False);
            Assert.That(storage.Read("profile/score", 99), Is.EqualTo(99));
            Assert.Throws<FileNotFoundException>(() => storage.Read<int>("profile/score"));
        });

        await storage.WriteAsync("profile/score", 42).ConfigureAwait(false);
        var exists = await storage.ExistsAsync("profile/score").ConfigureAwait(false);
        var readValue = await storage.ReadAsync<int>("profile/score").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(exists, Is.True);
            Assert.That(readValue, Is.EqualTo(42));
            Assert.That(storage.Count, Is.EqualTo(1));
        });

        await storage.DeleteAsync("profile/score").ConfigureAwait(false);
        Assert.That(await storage.ExistsAsync("profile/score").ConfigureAwait(false), Is.False);
    }

    /// <summary>
    ///     验证无序列化器构造时仅允许快照备份操作，并在调用对象读写时给出清晰异常。
    /// </summary>
    [Test]
    public async Task SnapshotOnlyMode_Should_SupportBackupAndRejectTypedSerialization()
    {
        var storage = new InMemoryStorage();
        var raw = new StorageSnapshot(Encoding.UTF8.GetBytes("""{"version":1}"""));

        await storage.WriteSnapshotAsync("user://campaign_progress.json", raw).ConfigureAwait(false);
        var loaded = await storage.ReadSnapshotAsync("user://campaign_progress.json").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(loaded.Fingerprint, Is.EqualTo(raw.Fingerprint));
            Assert.That(loaded.ReadText(), Is.EqualTo("""{"version":1}"""));
            Assert.Throws<InvalidOperationException>(() => storage.Write("k", 1));
            Assert.Throws<InvalidOperationException>(() => storage.Read<int>("user://campaign_progress.json"));
            Assert.Throws<InvalidOperationException>(() => storage.DeserializeSnapshot<int>(loaded));
        });
    }

    /// <summary>
    ///     验证路径逃逸与空键被拒绝，同时兼容 <c>user://</c> 等前缀路径与虚拟目录枚举。
    /// </summary>
    [Test]
    public async Task DirectoriesAndKeyValidation_Should_WorkConsistently()
    {
        var storage = new InMemoryStorage(new JsonSerializer());
        await storage.CreateDirectoryAsync("saves/slot_empty").ConfigureAwait(false);
        await storage.WriteAsync("saves/slot_1/meta", 1).ConfigureAwait(false);
        await storage.WriteAsync("saves/readme", "ok").ConfigureAwait(false);
        await storage.WriteAsync("user://settings.json", "cfg").ConfigureAwait(false);

        var dirs = await storage.ListDirectoriesAsync("saves").ConfigureAwait(false);
        var files = await storage.ListFilesAsync("saves").ConfigureAwait(false);
        var userFiles = await storage.ListFilesAsync("user://").ConfigureAwait(false);

        var rootExists = await storage.DirectoryExistsAsync(string.Empty).ConfigureAwait(false);
        var slotExists = await storage.DirectoryExistsAsync("saves/slot_1").ConfigureAwait(false);
        var missingExists = await storage.DirectoryExistsAsync("missing_dir").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dirs, Is.EqualTo((string[])["slot_1", "slot_empty"]));
            Assert.That(files, Is.EqualTo((string[])["readme"]));
            Assert.That(userFiles, Is.EqualTo((string[])["settings.json"]));
            Assert.That(rootExists, Is.True);
            Assert.That(slotExists, Is.True);
            Assert.That(missingExists, Is.False);
            Assert.Throws<ArgumentException>(() => storage.Exists(" "));
            Assert.Throws<ArgumentException>(() => storage.Exists("../secret"));
        });

        storage.Clear();
        Assert.That(storage.Count, Is.Zero);
    }

    /// <summary>
    ///     验证多线程并发读写与快照访问保持线程安全且无状态损坏。
    /// </summary>
    [Test]
    public async Task ConcurrentOperations_Should_RemainThreadSafe()
    {
        var storage = new InMemoryStorage(new JsonSerializer());
        var tasks = Enumerable.Range(0, 32).Select(async index =>
        {
            var key = string.Create(CultureInfo.InvariantCulture, $"worker/{index}");
            await storage.WriteAsync(key, index).ConfigureAwait(false);
            var readBack = await storage.ReadAsync<int>(key).ConfigureAwait(false);
            var snap = await storage.ReadSnapshotAsync(key).ConfigureAwait(false);
            Assert.That(readBack, Is.EqualTo(index));
            Assert.That(snap.Fingerprint, Is.Not.Empty);
        });

        await Task.WhenAll(tasks).ConfigureAwait(false);
        Assert.That(storage.Count, Is.EqualTo(32));
    }
}
