// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;
using NUnit.Framework;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证 <see cref="SaveCatalogStore{TEntry, TPayload}" /> 的可选目录头部元数据、仅更新元数据免重写载荷、
///     内置并发闸门、保留与固定槽位驱逐、<see cref="SaveMigrationGraph" /> 载荷透明迁移以及孤立载荷清理能力。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SaveCatalogStoreEnhancementsTests
{
    private sealed record CatalogSlotEntry(
        string SlotId,
        string PayloadKey,
        string Label,
        bool IsPinned = false,
        long Timestamp = 0);

    private sealed record SlotPayload(int Version, string Name, int Score);

    /// <summary>验证带头部元数据的 JSON 封装往返持久化，以及对旧版无头部裸数组目录 JSON 的向后兼容加载。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task CatalogHeader_Should_RoundTripAndLoadLegacyBareArrayJson()
    {
        var storage = new InMemoryStorage();
        const string legacyJson = """[{"SlotId":"s1","PayloadKey":"saves/s1.json","Label":"Legacy","IsPinned":false,"Timestamp":10}]""";
        await storage.WriteSnapshotAsync("saves/catalog.json", new StorageSnapshot(Encoding.UTF8.GetBytes(legacyJson)))
            .ConfigureAwait(false);
        await storage.WriteSnapshotAsync("saves/s1.json", new StorageSnapshot(SerializePayloadUtf8(new SlotPayload(3, "Hero", 100)).ToArray()))
            .ConfigureAwait(false);

        using (var store = CreateJsonEnvelopeStore(storage, "saves/catalog.json"))
        {
            var status = await store.LoadCatalogAsync().ConfigureAwait(false);
            var updatedHeader = await store.UpdateCatalogHeaderAsync(header =>
            {
                header.FormatVersion = 2;
                header.ActiveSlotId = "s1";
                header.UpdatedAtUtc = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
                header.Metadata["region"] = "eu";
            }).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(status, Is.EqualTo(DocumentLoadStatus.Valid));
                Assert.That(store.Entries, Has.Count.EqualTo(1));
                Assert.That(updatedHeader, Is.True);
                Assert.That(store.Header.FormatVersion, Is.EqualTo(2));
                Assert.That(store.Header.ActiveSlotId, Is.EqualTo("s1"));
                Assert.That(store.Header.Metadata["region"], Is.EqualTo("eu"));
            });
        }

        // 重新打开目录验证头部元数据与条目均被完整持久化。
        using var reopened = CreateJsonEnvelopeStore(storage, "saves/catalog.json");
        _ = await reopened.LoadCatalogAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(reopened.SupportsHeaderPersistence, Is.True);
            Assert.That(reopened.Header.FormatVersion, Is.EqualTo(2));
            Assert.That(reopened.Header.ActiveSlotId, Is.EqualTo("s1"));
            Assert.That(reopened.Header.UpdatedAtUtc, Is.EqualTo(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero)));
            Assert.That(reopened.Header.Metadata["region"], Is.EqualTo("eu"));
            Assert.That(reopened.FindEntry("s1")?.Label, Is.EqualTo("Legacy"));
        });
    }

    /// <summary>验证旧版仅条目委托构造函数不支持持久化目录头部，调用 UpdateCatalogHeaderAsync 时显式抛出 NotSupportedException。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task UpdateCatalogHeaderAsync_Should_ThrowNotSupportedExceptionForLegacyEntriesOnlyConstructors()
    {
        var storage = new InMemoryStorage();
        using var textStore = new SaveCatalogStore<CatalogSlotEntry, SlotPayload>(
            storage,
            "saves/legacy_text_catalog.json",
            static entries => JsonSerializer.Serialize(entries),
            static text =>
            {
                var entries = JsonSerializer.Deserialize<List<CatalogSlotEntry>>(text);
                return entries is not null
                    ? DocumentParseResult.Valid(entries)
                    : DocumentParseResult.Corrupt<List<CatalogSlotEntry>>("Null catalog entries.");
            },
            static entry => entry.SlotId,
            static entry => entry.PayloadKey,
            static payload => Encoding.UTF8.GetString(SerializePayloadUtf8(payload).Span),
            static text => ParsePayloadUtf8(Encoding.UTF8.GetBytes(text)));

        using var utf8Store = new SaveCatalogStore<CatalogSlotEntry, SlotPayload>(
            storage,
            "saves/legacy_utf8_catalog.json",
            SerializeEntriesUtf8,
            ParseEntriesUtf8,
            static entry => entry.SlotId,
            static entry => entry.PayloadKey,
            SerializePayloadUtf8,
            ParsePayloadUtf8);

        var delegateInvoked = false;
        var textException = Assert.ThrowsAsync<NotSupportedException>(() =>
            textStore.UpdateCatalogHeaderAsync(header =>
            {
                delegateInvoked = true;
                header.ActiveSlotId = "s1";
            }));
        var utf8Exception = Assert.ThrowsAsync<NotSupportedException>(() =>
            utf8Store.UpdateCatalogHeaderAsync(header =>
            {
                delegateInvoked = true;
                header.FormatVersion = 2;
            }));

        Assert.Multiple(() =>
        {
            Assert.That(textStore.SupportsHeaderPersistence, Is.False);
            Assert.That(utf8Store.SupportsHeaderPersistence, Is.False);
            Assert.That(textException, Is.Not.Null);
            Assert.That(utf8Exception, Is.Not.Null);
            Assert.That(delegateInvoked, Is.False);
            Assert.That(textStore.Header.ActiveSlotId, Is.Null);
            Assert.That(utf8Store.Header.FormatVersion, Is.EqualTo(1));
        });

        await Task.CompletedTask.ConfigureAwait(false);
    }

    /// <summary>验证仅更新条目元数据与目录头部时不读取也不重写重型载荷文件，并拒绝偷偷篡改槽位标识或载荷键。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task HeaderOnlyMetadataUpdate_Should_NotTouchPayloadFileAndValidateIdentity()
    {
        var tracking = new OperationTrackingStorage(new InMemoryStorage());
        using var store = CreateJsonEnvelopeStore(tracking, "saves/catalog.json");

        _ = await store.SaveSlotAsync(
            new CatalogSlotEntry("s1", "saves/slot_1.json", "Initial", IsPinned: false, Timestamp: 1),
            new SlotPayload(3, "Alpha", 50)).ConfigureAwait(false);
        tracking.ResetCounts();

        var entryUpdated = await store.UpdateEntryMetadataAsync(
            "s1",
            static e => e with { Label = "Renamed", IsPinned = true }).ConfigureAwait(false);
        var headerUpdated = await store.UpdateCatalogHeaderAsync(static h => h.ActiveSlotId = "s1")
            .ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(entryUpdated, Is.True);
            Assert.That(headerUpdated, Is.True);
            Assert.That(store.FindEntry("s1")?.Label, Is.EqualTo("Renamed"));
            Assert.That(store.FindEntry("s1")?.IsPinned, Is.True);
            Assert.That(tracking.GetAccessCount("saves/slot_1.json"), Is.Zero);
            Assert.That(tracking.GetAccessCount("saves/catalog.json"), Is.GreaterThan(0));
        });

        _ = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            store.UpdateEntryMetadataAsync("s1", static e => e with { SlotId = "s2" })).ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            store.UpdateEntryMetadataAsync("s1", static e => e with { PayloadKey = "saves/other.json" })).ConfigureAwait(false);
    }

    /// <summary>验证并发保存、巡检与元数据更新在内置并发闸门保护下不会丢失条目或抛出集合并发修改异常。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task BuiltInConcurrencyGate_Should_SerializeParallelMutationsSafely()
    {
        var storage = new InMemoryStorage();
        using var store = CreateJsonEnvelopeStore(storage, "saves/catalog.json");

        var tasks = Enumerable.Range(1, 16).Select(index => Task.Run(async () =>
        {
            var slotId = string.Create(CultureInfo.InvariantCulture, $"slot-{index}");
            var payloadKey = string.Create(CultureInfo.InvariantCulture, $"saves/slot_{index}.json");
            var label = string.Create(CultureInfo.InvariantCulture, $"Label {index}");
            var runName = string.Create(CultureInfo.InvariantCulture, $"Run {index}");
            var saved = await store.SaveSlotAsync(
                new CatalogSlotEntry(slotId, payloadKey, label, Timestamp: index),
                new SlotPayload(3, runName, index * 10)).ConfigureAwait(false);
            Assert.That(saved, Is.True);

            _ = await store.UpdateEntryMetadataAsync(slotId, static e => e with { Label = e.Label + "!" })
                .ConfigureAwait(false);
        }));

        await Task.WhenAll(tasks).ConfigureAwait(false);

        var health = await store.InspectAllSlotsAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(store.Entries, Has.Count.EqualTo(16));
            Assert.That(health.Values.All(static status => status == SaveCatalogSlotStatus.Valid), Is.True);
        });
    }

    /// <summary>验证保留上限与固定槽位谓词自动驱逐最旧未固定条目、保护固定条目并支持按比较器显式执行保留清理。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task RetentionAndPinnedEviction_Should_ProtectPinnedEntriesAndRemoveEvictedPayloads()
    {
        var storage = new InMemoryStorage();
        using var store = CreateJsonEnvelopeStore(storage, "saves/catalog.json");
        store.MaxEntries = 2;
        store.IsPinnedPredicate = static entry => entry.IsPinned;
        store.EvictionOrderComparer = Comparer<CatalogSlotEntry>.Create(static (a, b) => a.Timestamp.CompareTo(b.Timestamp));

        _ = await store.SaveSlotAsync(
            new CatalogSlotEntry("pinned", "saves/pinned.json", "Pinned", IsPinned: true, Timestamp: 1),
            new SlotPayload(3, "P", 1)).ConfigureAwait(false);
        _ = await store.SaveSlotAsync(
            new CatalogSlotEntry("old", "saves/old.json", "Old", IsPinned: false, Timestamp: 2),
            new SlotPayload(3, "O", 2)).ConfigureAwait(false);
        _ = await store.SaveSlotAsync(
            new CatalogSlotEntry("new", "saves/new.json", "New", IsPinned: false, Timestamp: 3),
            new SlotPayload(3, "N", 3)).ConfigureAwait(false);

        // pinned 虽最旧但受保护，应驱逐 old 并保留 pinned 与 new。
        Assert.Multiple(() =>
        {
            Assert.That(store.Entries.Select(static e => e.SlotId), Is.EqualTo((string[])["pinned", "new"]));
            Assert.That(storage.TryGetSnapshot("saves/old.json", out _), Is.False);
            Assert.That(storage.TryGetSnapshot("saves/pinned.json", out _), Is.True);
            Assert.That(storage.TryGetSnapshot("saves/new.json", out _), Is.True);
        });

        // 下调上限并显式执行保留 pass：只驱逐未固定的 new，保留 pinned。
        store.MaxEntries = 1;
        var evicted = await store.ApplyRetentionAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(evicted, Is.EqualTo((string[])["new"]));
            Assert.That(store.Entries.Select(static e => e.SlotId), Is.EqualTo((string[])["pinned"]));
            Assert.That(storage.TryGetSnapshot("saves/new.json", out _), Is.False);
        });

        Assert.Throws<ArgumentOutOfRangeException>(() => store.MaxEntries = 0);
    }

    /// <summary>验证 <see cref="SaveCatalogStore{TEntry, TPayload}.PayloadMigrationGraph" /> 在读取旧版槽位载荷时透明执行多跳迁移，并拦截未授权的有损迁移。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task PayloadMigrationGraph_Should_MigrateSlotPayloadTransparentlyAndRespectLossyPolicy()
    {
        var storage = new InMemoryStorage();
        using var store = CreateJsonEnvelopeStore(storage, "saves/catalog.json");
        store.PayloadMigrationGraph = CreateTwoHopMigrationGraph();
        store.PayloadTargetVersion = 3;

        _ = await store.SaveSlotAsync(
            new CatalogSlotEntry("legacy", "saves/legacy.json", "Legacy"),
            new SlotPayload(3, "Temp", 1)).ConfigureAwait(false);

        // 将底层载荷替换为 v1 旧格式 JSON。
        await storage.WriteSnapshotAsync(
            "saves/legacy.json",
            new StorageSnapshot(Encoding.UTF8.GetBytes("""{"version":1,"title":"MigratedHero"}""")))
            .ConfigureAwait(false);

        var loaded = await store.LoadSlotAsync("legacy").ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(loaded.Status, Is.EqualTo(SaveCatalogSlotStatus.Valid));
            Assert.That(loaded.Payload, Is.EqualTo(new SlotPayload(3, "MigratedHero", 77)));
        });

        // 切换为包含有损步骤的迁移图：默认阻止自动有损迁移，允许后可成功加载。
        store.PayloadMigrationGraph = CreateLossyMigrationGraph();

        var blocked = await store.LoadSlotAsync("legacy").ConfigureAwait(false);
        store.AllowLossyPayloadAutoMigration = true;
        var allowed = await store.LoadSlotAsync("legacy").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(blocked.Status, Is.EqualTo(SaveCatalogSlotStatus.IncompatibleVersion));
            Assert.That(allowed.Status, Is.EqualTo(SaveCatalogSlotStatus.Valid));
            Assert.That(allowed.Payload?.Name, Is.EqualTo("MigratedHero"));
        });
    }

    private static SaveMigrationGraph CreateTwoHopMigrationGraph() => new(
    [
        new SaveMigrationStep(
            1,
            2,
            "Rename title to name",
            static (block, _) =>
            {
                block.Data["name"] = block.Data["title"]?.GetValue<string>() ?? "Unknown";
                block.Data.Remove("title");
                block.Version = 2;
                return Task.FromResult(block);
            }),
        new SaveMigrationStep(
            2,
            3,
            "Add default score",
            static (block, _) =>
            {
                block.Data["score"] = 77;
                block.Version = 3;
                return Task.FromResult(block);
            }),
    ]);

    private static SaveMigrationGraph CreateLossyMigrationGraph() => new(
    [
        new SaveMigrationStep(
            1,
            3,
            "Lossy jump",
            static (block, _) =>
            {
                block.Data["name"] = block.Data["title"]?.GetValue<string>() ?? "Lossy";
                block.Data["score"] = 0;
                block.Version = 3;
                return Task.FromResult(block);
            },
            isLossy: true),
    ]);

    /// <summary>验证孤立载荷清理移除未引用文件、保护活跃槽位与目录本身、支持过滤谓词，并在目录损坏时拒绝清理。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SweepOrphanPayloadsAsync_Should_RemoveOrphansProtectCatalogAndRefuseWhenCatalogCorrupt()
    {
        var storage = new InMemoryStorage();
        using var store = CreateJsonEnvelopeStore(storage, "saves/catalog.json");

        _ = await store.SaveSlotAsync(
            new CatalogSlotEntry("s1", "saves/slot_1.json", "Active"),
            new SlotPayload(3, "Active", 10)).ConfigureAwait(false);

        await storage.WriteSnapshotAsync("saves/orphan_a.json", new StorageSnapshot("orphan"u8.ToArray())).ConfigureAwait(false);
        await storage.WriteSnapshotAsync("saves/orphan_b.json", new StorageSnapshot("orphan"u8.ToArray())).ConfigureAwait(false);
        await storage.WriteSnapshotAsync("saves/keep.txt", new StorageSnapshot("keep"u8.ToArray())).ConfigureAwait(false);

        var sweep = await store.SweepOrphanPayloadsAsync(
            payloadDirectory: "saves",
            predicate: static key => key.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            .ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(sweep.ScannedCount, Is.EqualTo(5));
            Assert.That(sweep.SweptCount, Is.EqualTo(2));
            Assert.That(sweep.SweptKeys, Is.EquivalentTo((string[])["saves/orphan_a.json", "saves/orphan_b.json"]));
            Assert.That(sweep.FailedKeys, Is.Empty);
            Assert.That(storage.TryGetSnapshot("saves/catalog.json", out _), Is.True);
            Assert.That(storage.TryGetSnapshot("saves/slot_1.json", out _), Is.True);
            Assert.That(storage.TryGetSnapshot("saves/keep.txt", out _), Is.True);
            Assert.That(storage.TryGetSnapshot("saves/orphan_a.json", out _), Is.False);
        });

        // 模拟目录损坏后重新加载：清理必须抛出 InvalidOperationException，避免误删所有槽位文件。
        await storage.WriteSnapshotAsync("saves/catalog.json", new StorageSnapshot("{bad-json"u8.ToArray())).ConfigureAwait(false);
        _ = await store.LoadCatalogAsync().ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => store.SweepOrphanPayloadsAsync("saves"))
            .ConfigureAwait(false);
        Assert.That(storage.TryGetSnapshot("saves/slot_1.json", out _), Is.True);
    }

    /// <summary>验证共享底层存储的双 <see cref="SaveCatalogStore{TEntry, TPayload}" /> 实例在清理孤立载荷前会刷新目录，不误删另一实例新保存的载荷。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SweepOrphanPayloadsAsync_WithTwoStoresSharingStorage_Should_RefreshCatalogAndProtectNewSlot()
    {
        var storage = new InMemoryStorage();
        using var storeA = CreateJsonEnvelopeStore(storage, "saves/catalog.json");
        using var storeB = CreateJsonEnvelopeStore(storage, "saves/catalog.json");

        _ = await storeA.SaveSlotAsync(
            new CatalogSlotEntry("s1", "saves/slot_1.json", "Slot 1"),
            new SlotPayload(3, "Hero1", 10)).ConfigureAwait(false);

        // storeA 已缓存仅含 s1 的目录；此时 storeB 写入新槽位 s2 并额外存在一个真正的孤立文件。
        _ = await storeB.SaveSlotAsync(
            new CatalogSlotEntry("s2", "saves/slot_2.json", "Slot 2"),
            new SlotPayload(3, "Hero2", 20)).ConfigureAwait(false);
        await storage.WriteSnapshotAsync("saves/orphan.json", new StorageSnapshot("orphan"u8.ToArray()))
            .ConfigureAwait(false);

        var sweep = await storeA.SweepOrphanPayloadsAsync("saves").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(sweep.SweptKeys, Is.EqualTo((string[])["saves/orphan.json"]));
            Assert.That(storage.TryGetSnapshot("saves/slot_1.json", out _), Is.True);
            Assert.That(storage.TryGetSnapshot("saves/slot_2.json", out _), Is.True);
            Assert.That(storage.TryGetSnapshot("saves/orphan.json", out _), Is.False);
            Assert.That(storeA.Entries.Select(static e => e.SlotId), Is.EquivalentTo((string[])["s1", "s2"]));
        });
    }

    /// <summary>
    ///     验证跨实例目录协调锁可彻底消除并发保存与孤立载荷清理间的 TOCTOU 竞态：
    ///     当 Store B 已写出槽位载荷但尚未提交目录索引时，共享同一底层存储的 Store A 调用
    ///     <see cref="SaveCatalogStore{TEntry, TPayload}.SweepOrphanPayloadsAsync" />（以及通过 <see cref="ScopedStorage" />
    ///     访问同一目录的 Store C）必须等待 Store B 落盘完成且绝不误删其载荷。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SweepOrphanPayloadsAsync_ConcurrentWithAnotherStoreSave_Should_WaitAndNeverDeleteInFlightPayload()
    {
        var backing = new InMemoryStorage();
        var gatedStorage = new WriteGatedStorage(backing, pausedWriteKey: "saves/slot_b.json");
        await backing.WriteSnapshotAsync("saves/orphan.json", new StorageSnapshot("orphan"u8.ToArray()))
            .ConfigureAwait(false);

        using var storeA = CreateJsonEnvelopeStore(gatedStorage, "saves/catalog.json");
        using var storeB = CreateJsonEnvelopeStore(gatedStorage, "saves/catalog.json");
        using var scopedStoreC = CreateJsonEnvelopeStore(new ScopedStorage(gatedStorage, "saves"), "catalog.json");

        var saveTask = storeB.SaveSlotAsync(
            new CatalogSlotEntry("slot_b", "saves/slot_b.json", "InFlight"),
            new SlotPayload(3, "HeroB", 42));

        // 等待 Store B 将 saves/slot_b.json 写入底层存储后暂停在目录提交之前。
        await gatedStorage.PausedWriteEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        Assert.That(backing.TryGetSnapshot("saves/slot_b.json", out _), Is.True);

        // 此时 Store A 并发发起孤立载荷清理、Store C（ScopedStorage）发起加载，均必须被跨实例协调锁阻塞直到 Store B 完成目录持久化。
        var sweepTask = storeA.SweepOrphanPayloadsAsync("saves");
        var scopedLoadTask = scopedStoreC.LoadCatalogAsync();
        var completedEarly = await Task.WhenAny(sweepTask, scopedLoadTask, Task.Delay(120)).ConfigureAwait(false);
        Assert.That(completedEarly, Is.Not.SameAs(sweepTask));
        Assert.That(completedEarly, Is.Not.SameAs(scopedLoadTask));

        // 放行 Store B 完成目录提交，随后验证 Store A 仅清理 orphan.json、保留 slot_b.json，且 ScopedStorage 实例立即可见 slot_b。
        gatedStorage.ReleasePausedWrite.TrySetResult();

        var saved = await saveTask.ConfigureAwait(false);
        var sweep = await sweepTask.ConfigureAwait(false);
        var scopedStatus = await scopedLoadTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(saved, Is.True);
            Assert.That(scopedStatus, Is.EqualTo(DocumentLoadStatus.Valid));
            Assert.That(sweep.SweptKeys, Is.EqualTo((string[])["saves/orphan.json"]));
            Assert.That(backing.TryGetSnapshot("saves/slot_b.json", out _), Is.True);
            Assert.That(backing.TryGetSnapshot("saves/orphan.json", out _), Is.False);
            Assert.That(storeA.FindEntry("slot_b"), Is.Not.Null);
            Assert.That(scopedStoreC.FindEntry("slot_b"), Is.Not.Null);
            Assert.That(VersionedDocumentStoreLocks.GetActiveGateCount(gatedStorage), Is.Zero);
        });
    }

    /// <summary>验证仅元数据更新在载荷键仅变更大小写时严格按序拒绝，防止在区分大小写的文件系统上造成槽位失配。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task UpdateEntryMetadataAsync_WithPayloadKeyCaseChange_Should_ThrowInvalidOperationException()
    {
        var storage = new InMemoryStorage();
        using var store = CreateJsonEnvelopeStore(storage, "saves/catalog.json");
        _ = await store.SaveSlotAsync(
            new CatalogSlotEntry("slot1", "saves/slot_1.json", "Original"),
            new SlotPayload(3, "Hero", 5)).ConfigureAwait(false);

        _ = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            store.UpdateEntryMetadataAsync(
                "slot1",
                static entry => entry with
                {
                    PayloadKey = "saves/Slot_1.json",
                })).ConfigureAwait(false);
    }

    private static SaveCatalogStore<CatalogSlotEntry, SlotPayload> CreateJsonEnvelopeStore(
        IStorage storage,
        string catalogKey)
    {
        var codec = SaveCatalogStoreCodec.CreateJsonEnvelopeUtf8(
            SerializeEntriesUtf8,
            ParseEntriesUtf8,
            static e => e.SlotId,
            static e => e.PayloadKey,
            SerializePayloadUtf8,
            ParsePayloadUtf8);
        return new SaveCatalogStore<CatalogSlotEntry, SlotPayload>(storage, catalogKey, codec);
    }

    private static ReadOnlyMemory<byte> SerializeEntriesUtf8(IReadOnlyList<CatalogSlotEntry> entries) =>
        JsonSerializer.SerializeToUtf8Bytes(entries);

    private static DocumentParseResult<List<CatalogSlotEntry>> ParseEntriesUtf8(ReadOnlyMemory<byte> utf8)
    {
        var entries = JsonSerializer.Deserialize<List<CatalogSlotEntry>>(utf8.Span);
        return entries is not null
            ? DocumentParseResult.Valid(entries)
            : DocumentParseResult.Corrupt<List<CatalogSlotEntry>>("Null catalog entries.");
    }

    private static ReadOnlyMemory<byte> SerializePayloadUtf8(SlotPayload payload) =>
        Encoding.UTF8.GetBytes(
            string.Create(
                CultureInfo.InvariantCulture,
                $"{{\"version\":{payload.Version},\"name\":\"{payload.Name}\",\"score\":{payload.Score}}}"));

    private static DocumentParseResult<SlotPayload> ParsePayloadUtf8(ReadOnlyMemory<byte> utf8)
    {
        using var doc = JsonDocument.Parse(utf8);
        var root = doc.RootElement;
        var version = root.GetProperty("version").GetInt32();
        if (version != 3)
        {
            return DocumentParseResult.IncompatibleVersion<SlotPayload>("Expected v3");
        }

        var name = root.GetProperty("name").GetString() ?? string.Empty;
        var score = root.GetProperty("score").GetInt32();
        return DocumentParseResult.Valid(new SlotPayload(version, name, score));
    }

    /// <summary>记录每个存储键被读写次数的测试包装器，用于验证仅更新目录元数据时零载荷 I/O。</summary>
    private sealed class OperationTrackingStorage(InMemoryStorage inner) : IStorage
    {
        private readonly Dictionary<string, int> _accessCounts = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>清空访问计数。</summary>
        public void ResetCounts() => _accessCounts.Clear();

        /// <summary>获取指定键的累计访问次数。</summary>
        /// <param name="key">存储键。</param>
        /// <returns>累计访问次数。</returns>
        public int GetAccessCount(string key) => _accessCounts.TryGetValue(key, out var count) ? count : 0;

        private void Record(string key)
        {
            _accessCounts[key] = _accessCounts.TryGetValue(key, out var count) ? count + 1 : 1;
        }

        /// <inheritdoc />
        public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
        {
            Record(key);
            return inner.ExistsAsync(key, cancellationToken);
        }

        /// <inheritdoc />
        public Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken = default)
        {
            Record(key);
            return inner.ReadAsync<T>(key, cancellationToken);
        }

        /// <inheritdoc />
        public Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default)
        {
            Record(key);
            return inner.WriteAsync(key, value, cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
        {
            Record(key);
            return inner.DeleteAsync(key, cancellationToken);
        }

        /// <inheritdoc />
        public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default)
        {
            Record(key);
            return inner.ReadSnapshotAsync(key, cancellationToken);
        }

        /// <inheritdoc />
        public Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            Record(key);
            return inner.WriteSnapshotAsync(key, snapshot, cancellationToken);
        }

        /// <inheritdoc />
        public Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            Record(key);
            return inner.TryCreateSnapshotAsync(key, snapshot, cancellationToken);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "", CancellationToken cancellationToken = default) =>
            inner.ListDirectoriesAsync(path, cancellationToken);

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListFilesAsync(string path = "", CancellationToken cancellationToken = default) =>
            inner.ListFilesAsync(path, cancellationToken);

        /// <inheritdoc />
        public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default) =>
            inner.DirectoryExistsAsync(path, cancellationToken);

        /// <inheritdoc />
        public Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default) =>
            inner.CreateDirectoryAsync(path, cancellationToken);
    }

    /// <summary>在写入指定键后暂停等待外部放行的测试存储包装器，用于确定性复现跨实例保存与清理竞态窗口。</summary>
    private sealed class WriteGatedStorage(InMemoryStorage inner, string pausedWriteKey) : IStorage
    {
        /// <summary>当目标键快照写入底层存储并进入暂停点时完成的信号。</summary>
        public TaskCompletionSource PausedWriteEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>释放暂停点以继续后续目录持久化的控制信号。</summary>
        public TaskCompletionSource ReleasePausedWrite { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <inheritdoc />
        public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) =>
            inner.ExistsAsync(key, cancellationToken);

        /// <inheritdoc />
        public Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken = default) =>
            inner.ReadAsync<T>(key, cancellationToken);

        /// <inheritdoc />
        public Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default) =>
            inner.WriteAsync(key, value, cancellationToken);

        /// <inheritdoc />
        public Task DeleteAsync(string key, CancellationToken cancellationToken = default) =>
            inner.DeleteAsync(key, cancellationToken);

        /// <inheritdoc />
        public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default) =>
            inner.ReadSnapshotAsync(key, cancellationToken);

        /// <inheritdoc />
        public async Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            await inner.WriteSnapshotAsync(key, snapshot, cancellationToken).ConfigureAwait(false);
            if (string.Equals(key, pausedWriteKey, StringComparison.OrdinalIgnoreCase))
            {
                PausedWriteEntered.TrySetResult();
                await ReleasePausedWrite.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            var created = await inner.TryCreateSnapshotAsync(key, snapshot, cancellationToken).ConfigureAwait(false);
            if (created && string.Equals(key, pausedWriteKey, StringComparison.OrdinalIgnoreCase))
            {
                PausedWriteEntered.TrySetResult();
                await ReleasePausedWrite.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            }

            return created;
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "", CancellationToken cancellationToken = default) =>
            inner.ListDirectoriesAsync(path, cancellationToken);

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListFilesAsync(string path = "", CancellationToken cancellationToken = default) =>
            inner.ListFilesAsync(path, cancellationToken);

        /// <inheritdoc />
        public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default) =>
            inner.DirectoryExistsAsync(path, cancellationToken);

        /// <inheritdoc />
        public Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default) =>
            inner.CreateDirectoryAsync(path, cancellationToken);
    }
}
