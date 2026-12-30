// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Text.Json;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     在真实临时文件系统的 <see cref="FileStorage" /> 上验证 <see cref="SaveCatalogStore{TEntry, TPayload}.SweepOrphanPayloadsAsync" />
///     与扩展名处理协同工作的集成测试。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class SaveCatalogStoreFileStorageSweepTests
{
    private sealed record FileSlotEntry(string SlotId, string PayloadKey);

    private sealed record FileSlotPayload(string Value);

    private string _tempRoot = null!;

    /// <summary>创建临时测试根目录。</summary>
    [SetUp]
    public void SetUp()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "gframework-catalog-sweep", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }

    /// <summary>清理临时测试根目录。</summary>
    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    /// <summary>验证在带 <c>.json</c> 后缀的 <see cref="FileStorage" /> 上清理孤立载荷不会因扩展名翻倍而漏删。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SweepOrphanPayloadsAsync_OnFileStorageWithExtension_Should_DeleteRealOrphanFiles()
    {
        using var fileStorage = new FileStorage(_tempRoot, extension: ".json");
        var codec = SaveCatalogStoreCodec.CreateJsonEnvelopeText(
            static entries => JsonSerializer.Serialize(entries),
            static raw => DocumentParseResult.Valid(JsonSerializer.Deserialize<List<FileSlotEntry>>(raw) ?? []),
            static e => e.SlotId,
            static e => e.PayloadKey,
            static p => p.Value,
            static raw => DocumentParseResult.Valid(new FileSlotPayload(raw)));

        using var store = new SaveCatalogStore<FileSlotEntry, FileSlotPayload>(fileStorage, "saves/catalog", codec);
        _ = await store.SaveSlotAsync(new FileSlotEntry("slot1", "saves/slot_1"), new FileSlotPayload("alive"))
            .ConfigureAwait(false);
        await fileStorage.WriteSnapshotAsync("saves/orphan_slot", new StorageSnapshot("dead"u8.ToArray()))
            .ConfigureAwait(false);

        var result = await store.SweepOrphanPayloadsAsync("saves").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(result.SweptKeys, Is.EqualTo((string[])["saves/orphan_slot"]));
            Assert.That(File.Exists(Path.Combine(_tempRoot, "saves", "orphan_slot.json")), Is.False);
            Assert.That(File.Exists(Path.Combine(_tempRoot, "saves", "slot_1.json")), Is.True);
            Assert.That(File.Exists(Path.Combine(_tempRoot, "saves", "catalog.json")), Is.True);
        });
    }
}
