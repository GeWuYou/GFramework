// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证 Wave 1 持久化增强：<see cref="AotJsonDocumentCodec" />、<see cref="CoalescedCheckpointSlot{T}" />、
///     <see cref="SaveMigrationGraph.TryPlan" /> 与同步原地迁移步骤，以及
///     <see cref="VersionedDocumentStoreOptions{T}" /> 的兼容读取版本反序列化后增量迁移快路径。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed partial class Wave1PersistenceTests
{
    private const string CheckpointKey = "user://wave1_checkpoint.json";

    /// <summary>
    ///     验证 <see cref="AotJsonDocumentCodec.WithRelaxedUtf8Escaping" /> 保留源配置、
    ///     不原地修改源选项并避免中文等非 ASCII 字符被转义为 <c>\uXXXX</c>。
    /// </summary>
    [Test]
    public void AotJsonDocumentCodec_WithRelaxedUtf8Escaping_Should_PreserveCjkAndNotMutateSource()
    {
        Assert.Throws<ArgumentNullException>(() => AotJsonDocumentCodec.WithRelaxedUtf8Escaping(null!));

        var source = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
        };
        var relaxed = AotJsonDocumentCodec.WithRelaxedUtf8Escaping(source);
        var context = new Wave1PersistenceJsonContext(relaxed);
        var (serializeUtf8, parseUtf8) = AotJsonDocumentCodec.CreateVersionedUtf8(
            context.CheckpointPayload,
            static doc => doc.SchemaVersion,
            currentVersion: 2);

        var bytes = serializeUtf8(new CheckpointPayload(2, "星尘堡垒", 120, 15));
        var utf8Text = Encoding.UTF8.GetString(bytes.Span);
        var parsed = parseUtf8(bytes);

        Assert.Multiple(() =>
        {
            Assert.That(source.Encoder, Is.Null);
            Assert.That(relaxed.Encoder, Is.Not.Null);
            Assert.That(relaxed.PropertyNamingPolicy, Is.EqualTo(JsonNamingPolicy.CamelCase));
            Assert.That(utf8Text, Does.Contain("星尘堡垒"));
            Assert.That(utf8Text, Does.Not.Contain("\\u"));
            Assert.That(parsed.Status, Is.EqualTo(DocumentLoadStatus.Valid));
            Assert.That(parsed.Value?.Label, Is.EqualTo("星尘堡垒"));
        });
    }

    /// <summary>
    ///     验证 <see cref="AotJsonDocumentCodec.CreateVersionedUtf8{T}" /> 在反序列化前通过根版本号预检拦截不兼容版本，
    ///     并对损坏载荷及业务校验异常返回 <see cref="DocumentLoadStatus.Corrupt" />。
    /// </summary>
    [Test]
    public void AotJsonDocumentCodec_CreateVersionedUtf8_Should_PrecheckVersionAndValidatePayload()
    {
        var context = CreateRelaxedContext();
        var (serializeUtf8, parseUtf8) = AotJsonDocumentCodec.CreateVersionedUtf8(
            context.CheckpointPayload,
            static doc => doc.SchemaVersion,
            currentVersion: 2,
            validate: static doc =>
            {
                if (doc.Score < 0)
                {
                    throw new InvalidDataException("Score cannot be negative.");
                }
            });

        // 未来 v99 字段结构已不兼容，但根版本预检必须先识别为 IncompatibleVersion 而非 Corrupt。
        var futureResult = parseUtf8(Encoding.UTF8.GetBytes("""{"schemaVersion":99,"score":{"incompatible":true}}"""));
        var escapedVersionResult = parseUtf8(Encoding.UTF8.GetBytes("""{"\u0073chemaVersion":99,"score":{"incompatible":true}}"""));
        var upperVersionResult = parseUtf8(Encoding.UTF8.GetBytes("""{"SCHEMAVERSION":99,"score":{"incompatible":true}}"""));
        var emptyResult = parseUtf8(Encoding.UTF8.GetBytes("   "));
        var badVersionType = parseUtf8(Encoding.UTF8.GetBytes("""{"schemaVersion":"two","label":"A","score":1}"""));
        var arrayRoot = parseUtf8(Encoding.UTF8.GetBytes("[]"));
        var negativeScore = parseUtf8(serializeUtf8(new CheckpointPayload(2, "Bad", -5, 0)));

        var validRaw = serializeUtf8(new CheckpointPayload(2, "Alpha", 42, 7)).ToArray();
        var bomResult = parseUtf8(PrependUtf8Bom(validRaw));

        Assert.Multiple(() =>
        {
            Assert.That(futureResult.Status, Is.EqualTo(DocumentLoadStatus.IncompatibleVersion));
            Assert.That(escapedVersionResult.Status, Is.EqualTo(DocumentLoadStatus.IncompatibleVersion));
            Assert.That(upperVersionResult.Status, Is.EqualTo(DocumentLoadStatus.IncompatibleVersion));
            Assert.That(emptyResult.Status, Is.EqualTo(DocumentLoadStatus.Corrupt));
            Assert.That(badVersionType.Status, Is.EqualTo(DocumentLoadStatus.Corrupt));
            Assert.That(arrayRoot.Status, Is.EqualTo(DocumentLoadStatus.Corrupt));
            Assert.That(negativeScore.Status, Is.EqualTo(DocumentLoadStatus.Corrupt));
            Assert.That(negativeScore.Error, Is.InstanceOf<InvalidDataException>());
            Assert.That(bomResult.Status, Is.EqualTo(DocumentLoadStatus.Valid));
            Assert.That(bomResult.Value, Is.EqualTo(new CheckpointPayload(2, "Alpha", 42, 7)));
        });
    }

    /// <summary>
    ///     验证 <see cref="AotJsonDocumentCodec.CreateVersionedUtf8{T}" /> 对非法参数执行显式守卫校验。
    /// </summary>
    [Test]
    public void AotJsonDocumentCodec_CreateVersionedUtf8_Should_ValidateArguments()
    {
        var context = CreateRelaxedContext();
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() =>
                AotJsonDocumentCodec.CreateVersionedUtf8<CheckpointPayload>(null!, static d => d.SchemaVersion, 1));
            Assert.Throws<ArgumentNullException>(() =>
                AotJsonDocumentCodec.CreateVersionedUtf8(context.CheckpointPayload, null!, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                AotJsonDocumentCodec.CreateVersionedUtf8(context.CheckpointPayload, static d => d.SchemaVersion, 0));
            Assert.Throws<ArgumentException>(() =>
                AotJsonDocumentCodec.CreateVersionedUtf8(context.CheckpointPayload, static d => d.SchemaVersion, 1, versionProperty: " "));
        });
    }

    /// <summary>
    ///     验证 <see cref="SaveMigrationGraph.TryPlan" /> 在可达、同版本、缺路径、歧义菱形与非法版本场景下均不抛出异常。
    /// </summary>
    [Test]
    public void SaveMigrationGraph_TryPlan_Should_ReturnBooleanWithoutThrowing()
    {
        var diamond = new SaveMigrationGraph()
            .WithInPlaceStep(1, 2, "v1->v2", static json => json)
            .WithInPlaceStep(2, 4, "v2->v4", static json => json)
            .WithInPlaceStep(1, 3, "v1->v3", static json => json)
            .WithInPlaceStep(3, 4, "v3->v4", static json => json);

        var okSame = diamond.TryPlan(2, 2, out var samePlan);
        var okDirect = diamond.TryPlan(1, 2, out var directPlan);
        var okExplicit = diamond.TryPlan(1, 4, out var explicitPlan, versionPath: [1, 3, 4]);
        var failAmbiguous = diamond.TryPlan(1, 4, out var ambiguousPlan);
        var failMissing = diamond.TryPlan(4, 1, out var missingPlan);
        var failInvalid = diamond.TryPlan(0, 2, out var invalidPlan);

        Assert.Multiple(() =>
        {
            Assert.That(okSame, Is.True);
            Assert.That(samePlan, Is.Empty);
            Assert.That(okDirect, Is.True);
            Assert.That(directPlan, Has.Count.EqualTo(1));
            Assert.That(okExplicit, Is.True);
            Assert.That(explicitPlan, Has.Count.EqualTo(2));
            Assert.That(failAmbiguous, Is.False);
            Assert.That(ambiguousPlan, Is.Empty);
            Assert.That(failMissing, Is.False);
            Assert.That(missingPlan, Is.Empty);
            Assert.That(failInvalid, Is.False);
            Assert.That(invalidPlan, Is.Empty);
        });
    }

    /// <summary>
    ///     验证同步原地迁移步骤在 <see cref="SaveMigrationGraph.ConvertInPlace" /> 中直接变更同一 <see cref="JsonObject" /> 引用。
    /// </summary>
    [Test]
    public void SaveMigrationGraph_ConvertInPlace_Should_MutateSameJsonObjectReference()
    {
        var graph = CreateInPlaceV1ToV3Graph();
        Assert.That(graph.TryPlan(1, 3, out var plan), Is.True);
        Assert.That(plan.All(static s => s.IsSynchronousInPlace), Is.True);

        var root = new JsonObject
        {
            ["schemaVersion"] = 1,
            ["title"] = "Outpost",
            ["score"] = 50,
        };
        var working = new SaveDataBlock { Version = 1, Data = root };
        var mutated = SaveMigrationGraph.ConvertInPlace(working, plan);

        Assert.Multiple(() =>
        {
            Assert.That(mutated, Is.SameAs(working));
            Assert.That(mutated.Data, Is.SameAs(root));
            Assert.That(mutated.Version, Is.EqualTo(3));
            Assert.That(mutated.Data["label"]?.GetValue<string>(), Is.EqualTo("Outpost"));
            Assert.That(mutated.Data["bonus"]?.GetValue<int>(), Is.EqualTo(25));
            Assert.That(mutated.Data.ContainsKey("title"), Is.False);
        });
    }

    /// <summary>
    ///     验证 <see cref="SaveMigrationGraph.ConvertInPlace" /> 在步骤版本链不连续时提前抛出异常，
    ///     不会先执行前置步骤而留下半迁移的脏文档。
    /// </summary>
    [Test]
    public void SaveMigrationGraph_ConvertInPlace_Should_RejectBrokenVersionChainWithoutPartialMutation()
    {
        var callbackCount = 0;
        var steps = new[]
        {
            SaveMigrationStep.InPlace(1, 2, "v1->v2", json =>
            {
                callbackCount++;
                json["mutated"] = true;
                return json;
            }),
            SaveMigrationStep.InPlace(3, 4, "v3->v4 disconnected", static json => json),
        };

        var working = new SaveDataBlock
        {
            Version = 1,
            Data = new JsonObject
            {
                ["score"] = 10,
            },
        };

        Assert.Throws<InvalidOperationException>(() => SaveMigrationGraph.ConvertInPlace(working, steps));
        Assert.Multiple(() =>
        {
            Assert.That(callbackCount, Is.Zero);
            Assert.That(working.Version, Is.EqualTo(1));
            Assert.That(working.Data.ContainsKey("mutated"), Is.False);
        });
    }

    /// <summary>
    ///     验证 <see cref="VersionedDocumentStore{T}" /> 通过同步原地迁移步骤将旧版文档升级至目标版本并保留磁盘指纹。
    /// </summary>
    [Test]
    public async Task VersionedDocumentStore_WithInPlaceMigrationSteps_Should_UpgradeAndPreserveFingerprintAsync()
    {
        var storage = new InMemoryStorage();
        var v1Snapshot = new StorageSnapshot(Encoding.UTF8.GetBytes("""{"schemaVersion":1,"title":"Citadel","score":88}"""));
        await storage.WriteSnapshotAsync("user://inplace.json", v1Snapshot).ConfigureAwait(false);

        var context = CreateRelaxedContext();
        var (serializeUtf8, parseUtf8) = AotJsonDocumentCodec.CreateVersionedUtf8(
            context.CheckpointPayload,
            static doc => doc.SchemaVersion,
            currentVersion: 3);

        using var store = VersionedDocumentStore.CreateUtf8(
            storage,
            "user://inplace.json",
            new VersionedDocumentStoreOptions<CheckpointPayload>
            {
                MigrationGraph = CreateInPlaceV1ToV3Graph(),
                TargetVersion = 3,
                VersionPropertyName = "schemaVersion",
            },
            serializeUtf8,
            parseUtf8);

        var loaded = await store.LoadAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(loaded.IsValid, Is.True);
            Assert.That(loaded.Fingerprint, Is.EqualTo(v1Snapshot.Fingerprint));
            Assert.That(loaded.Value, Is.EqualTo(new CheckpointPayload(3, "Citadel", 88, 25)));
        });
    }

    /// <summary>
    ///     验证 <see cref="SaveMigrationGraph.ConvertInPlace" /> 拒绝异步步骤，而 <see cref="SaveMigrationGraph.ConvertAsync" />
    ///     在混合步骤执行时仍保持源 <see cref="SaveDataBlock" /> 不可变。
    /// </summary>
    [Test]
    public async Task SaveMigrationGraph_MixedSteps_Should_RejectAsyncInConvertInPlaceAndIsolateSourceInConvertAsync()
    {
        var asyncStep = new SaveMigrationStep(
            2,
            3,
            "Async bump",
            static (block, _) =>
            {
                block.Version = 3;
                block.Data["bonus"] = 99;
                return Task.FromResult(block);
            });
        var graph = new SaveMigrationGraph([SaveMigrationStep.InPlace(1, 2, "Set label", static json =>
        {
            json["label"] = "Migrated";
            return json;
        }), asyncStep]);

        var plan = graph.Plan(1, 3);
        var original = new SaveDataBlock
        {
            Version = 1,
            Data = new JsonObject { ["score"] = 10 },
        };

        Assert.Throws<InvalidOperationException>(() => SaveMigrationGraph.ConvertInPlace(original, plan));

        var converted = await SaveMigrationGraph.ConvertAsync(original, plan).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(original.Version, Is.EqualTo(1));
            Assert.That(original.Data.ContainsKey("label"), Is.False);
            Assert.That(converted.Version, Is.EqualTo(3));
            Assert.That(converted.Data["label"]?.GetValue<string>(), Is.EqualTo("Migrated"));
            Assert.That(converted.Data["bonus"]?.GetValue<int>(), Is.EqualTo(99));
        });
    }

    /// <summary>
    ///     验证 <see cref="VersionedDocumentStoreOptions{T}.IsCompatibleReadVersion" /> 与
    ///     <see cref="VersionedDocumentStoreOptions{T}.PostDeserializeMigrate" /> 使纯增量字段升级跳过
    ///     <see cref="JsonNode" /> DOM 往返，并在不兼容旧版本上回退至迁移图处理。
    /// </summary>
    [Test]
    public async Task VersionedDocumentStore_CompatibleReadFastPath_Should_SkipDomMigrationAndFallbackForLegacyAsync()
    {
        var storage = new InMemoryStorage();
        var domCalls = 0;
        var postCalls = 0;
        using var store = CreateFastPathStore(storage, () => domCalls++, () => postCalls++);

        // 1. v2 命中兼容快路径：跳过 JsonNode DOM 迁移并调用 PostDeserializeMigrate。
        var v2Snap = new StorageSnapshot(Encoding.UTF8.GetBytes("""{"schemaVersion":2,"label":"Fast","score":30}"""));
        await storage.WriteSnapshotAsync("user://fastpath.json", v2Snap).ConfigureAwait(false);
        var loadedV2 = await store.LoadAsync().ConfigureAwait(false);

        // 2. 写回目标版本 v3 后再次加载：既不触发 DOM 迁移，也不重复触发 PostDeserializeMigrate。
        var saveV3 = await store.SaveGuardedAsync(loadedV2.Value!, loadedV2).ConfigureAwait(false);
        var loadedV3 = await store.LoadAsync().ConfigureAwait(false);

        // 3. v1 不在兼容读取范围内：回退到 MigrationGraph 执行完整 1->2->3 DOM 迁移。
        var v1Snap = new StorageSnapshot(Encoding.UTF8.GetBytes("""{"schemaVersion":1,"oldName":"Ancient","score":12}"""));
        await storage.WriteSnapshotAsync("user://fastpath.json", v1Snap).ConfigureAwait(false);
        var loadedV1 = await store.LoadAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(loadedV2.IsValid, Is.True);
            Assert.That(loadedV2.Fingerprint, Is.EqualTo(v2Snap.Fingerprint));
            Assert.That(loadedV2.Value, Is.EqualTo(new CheckpointPayload(3, "Fast", 30, 50)));
            Assert.That(saveV3.Succeeded, Is.True);
            Assert.That(loadedV3.IsValid, Is.True);
            Assert.That(loadedV1.IsValid, Is.True);
            Assert.That(loadedV1.Value, Is.EqualTo(new CheckpointPayload(3, "Ancient", 12, 777)));
            Assert.That(domCalls, Is.EqualTo(2));
            Assert.That(postCalls, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证 <see cref="CoalescedCheckpointSlot{T}" /> 的防抖步进、高优先级直通与 <c>FlushAsync</c> 语义。
    /// </summary>
    [Test]
    public async Task CoalescedCheckpointSlot_DebounceHighPriorityAndFlush_Should_WorkDeterministicallyAsync()
    {
        var storage = new InMemoryStorage();
        await using var slot = CreateCheckpointSlot(storage);

        var initialLoad = await slot.LoadAsync().ConfigureAwait(false);
        slot.MarkDirty();
        var tooEarly = await slot.StepAutosaveAsync(0.4, static () => new CheckpointPayload(2, "Step1", 10, 0))
            .ConfigureAwait(false);
        var dueSave = await slot.StepAutosaveAsync(0.7, static () => new CheckpointPayload(2, "Step1", 10, 0))
            .ConfigureAwait(false);

        slot.MarkDirty(highPriority: true);
        var highPrioSave = await slot.StepAutosaveAsync(0.05, static () => new CheckpointPayload(2, "Step2", 20, 1))
            .ConfigureAwait(false);

        slot.MarkDirty();
        var factoryCalls = 0;
        var flushed = await slot.FlushAsync(() =>
        {
            factoryCalls++;
            return new CheckpointPayload(2, "Flushed", 30, 2);
        }).ConfigureAwait(false);
        var cleanFlush = await slot.FlushAsync(() =>
        {
            factoryCalls++;
            return new CheckpointPayload(2, "Unused", 99, 0);
        }).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(initialLoad.Status, Is.EqualTo(DocumentLoadStatus.Missing));
            Assert.That(tooEarly, Is.False);
            Assert.That(dueSave, Is.True);
            Assert.That(highPrioSave, Is.True);
            Assert.That(flushed, Is.True);
            Assert.That(cleanFlush, Is.False);
            Assert.That(factoryCalls, Is.EqualTo(1));
            Assert.That(slot.IsDirty, Is.False);
            Assert.That(slot.Value?.Label, Is.EqualTo("Flushed"));
        });
    }

    /// <summary>
    ///     验证 <see cref="CoalescedCheckpointSlot{T}" /> 默认启用 <c>.bak</c>/<c>.corrupt</c> 侧车保护，
    ///     并在 <see cref="CoalescedCheckpointSlot{T}.ClearAsync" /> 后安全清理检查点状态。
    /// </summary>
    [Test]
    public async Task CoalescedCheckpointSlot_SidecarsAndClearAsync_Should_ProtectBackupAndResetSlotAsync()
    {
        var storage = new InMemoryStorage();
        await using var slot = CreateCheckpointSlot(storage);

        _ = await slot.LoadAsync().ConfigureAwait(false);
        slot.MarkDirty(highPriority: true);
        _ = await slot.StepAutosaveAsync(0.0, static () => new CheckpointPayload(2, "RunA", 10, 0)).ConfigureAwait(false);
        slot.MarkDirty(highPriority: true);
        _ = await slot.StepAutosaveAsync(0.0, static () => new CheckpointPayload(2, "RunB", 20, 1)).ConfigureAwait(false);

        var backupBeforeCorrupt = await slot.LoadBackupAsync().ConfigureAwait(false);
        await storage.WriteSnapshotAsync(CheckpointKey, new StorageSnapshot("{broken-json"u8.ToArray())).ConfigureAwait(false);
        var corruptLoad = await slot.LoadAsync().ConfigureAwait(false);
        var backupAfterCorrupt = await slot.LoadBackupAsync().ConfigureAwait(false);
        var cleared = await slot.ClearAsync(confirmRecovery: true).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(backupBeforeCorrupt.IsValid, Is.True);
            Assert.That(backupBeforeCorrupt.Value?.Label, Is.EqualTo("RunA"));
            Assert.That(corruptLoad.Status, Is.EqualTo(DocumentLoadStatus.Corrupt));
            Assert.That(storage.TryGetSnapshot(slot.CorruptSidecarKey, out _), Is.True);
            Assert.That(backupAfterCorrupt.IsValid, Is.True);
            Assert.That(backupAfterCorrupt.Value?.Label, Is.EqualTo("RunA"));
            Assert.That(cleared.Succeeded, Is.True);
            Assert.That(slot.Status, Is.EqualTo(DocumentLoadStatus.Missing));
            Assert.That(slot.IsDirty, Is.False);
        });
    }

    /// <summary>
    ///     验证 <see cref="CoalescedCheckpointSlot{T}.DisposeAsync" /> 排空待写快照后拒绝后续操作。
    /// </summary>
    [Test]
    public async Task CoalescedCheckpointSlot_DisposeAsync_Should_DrainPendingWritesAndRejectSubsequentCalls()
    {
        var storage = new InMemoryStorage();
        var slot = CreateCheckpointSlot(storage);
        _ = await slot.LoadAsync().ConfigureAwait(false);
        Assert.That(slot.TryEnqueueSave(new CheckpointPayload(2, "FinalSnapshot", 500, 9)), Is.True);

        await slot.DisposeAsync().ConfigureAwait(false);

        var raw = await storage.ReadSnapshotAsync(CheckpointKey).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(raw.ReadText(), Does.Contain("FinalSnapshot"));
            Assert.Throws<ObjectDisposedException>(() => slot.MarkDirty());
        });

        await Assert.ThrowsAsync<ObjectDisposedException>(() => slot.LoadAsync()).ConfigureAwait(false);
    }

    private static CoalescedCheckpointSlot<CheckpointPayload> CreateCheckpointSlot(InMemoryStorage storage)
    {
        var context = CreateRelaxedContext();
        var codec = AotJsonDocumentCodec.CreateVersionedUtf8(
            context.CheckpointPayload,
            static doc => doc.SchemaVersion,
            currentVersion: 2);
        var options = new CoalescedCheckpointSlotOptions<CheckpointPayload>
        {
            DebounceOptions = new AutoSaveDebounceOptions(IdleSeconds: 1.0, MinIntervalSeconds: 2.0, MaxDirtyAgeSeconds: 10.0),
        };
        return new CoalescedCheckpointSlot<CheckpointPayload>(storage, CheckpointKey, codec, options);
    }

    private static VersionedDocumentStore<CheckpointPayload> CreateFastPathStore(
        InMemoryStorage storage,
        Action onDomMigration,
        Action onPostMigrate)
    {
        var graph = new SaveMigrationGraph()
            .WithInPlaceStep(1, 2, "Legacy v1->v2 structural rename", json =>
            {
                onDomMigration();
                json["label"] = json["oldName"]?.GetValue<string>() ?? "Migrated";
                json.Remove("oldName");
                return json;
            })
            .WithInPlaceStep(2, 3, "Sentinel v2->v3 DOM step", json =>
            {
                onDomMigration();
                json["bonus"] = 777;
                return json;
            });

        var context = CreateRelaxedContext();
        var (serializeUtf8, parseUtf8) = AotJsonDocumentCodec.CreateVersionedUtf8(
            context.CheckpointPayload,
            static doc => doc.SchemaVersion,
            currentVersion: 3,
            isCompatibleVersion: static v => v is 2 or 3);

        var options = new VersionedDocumentStoreOptions<CheckpointPayload>
        {
            MigrationGraph = graph,
            TargetVersion = 3,
            VersionPropertyName = "schemaVersion",
            IsCompatibleReadVersion = static v => v == 2,
            PostDeserializeMigrate = (doc, sourceVersion) =>
            {
                onPostMigrate();
                return sourceVersion == 2
                    ? doc with
                    {
                        SchemaVersion = 3,
                        Bonus = 50,
                    }
                    : doc;
            },
        };

        return VersionedDocumentStore.CreateUtf8(storage, "user://fastpath.json", options, serializeUtf8, parseUtf8);
    }

    private static SaveMigrationGraph CreateInPlaceV1ToV3Graph() =>
        new SaveMigrationGraph()
            .WithInPlaceStep(1, 2, "Rename title to label", static json =>
            {
                json["label"] = json["title"]?.GetValue<string>() ?? "Untitled";
                json.Remove("title");
                return json;
            })
            .WithInPlaceStep(2, 3, "Add default bonus", static json =>
            {
                json["bonus"] = 25;
                return json;
            });

    private static byte[] PrependUtf8Bom(byte[] payload)
    {
        var withBom = new byte[3 + payload.Length];
        withBom[0] = 0xEF;
        withBom[1] = 0xBB;
        withBom[2] = 0xBF;
        Buffer.BlockCopy(payload, 0, withBom, 3, payload.Length);
        return withBom;
    }

    private static Wave1PersistenceJsonContext CreateRelaxedContext() =>
        new(AotJsonDocumentCodec.WithRelaxedUtf8Escaping(new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
        }));

    /// <summary>Wave 1 持久化测试使用的 AOT 友好版本化检查点载荷。</summary>
    internal sealed record CheckpointPayload(int SchemaVersion, string Label, int Score, int Bonus = 0);

    /// <summary>Wave 1 持久化测试专用的零反射源生成 JSON 上下文。</summary>
    [JsonSerializable(typeof(CheckpointPayload))]
    internal sealed partial class Wave1PersistenceJsonContext : JsonSerializerContext;
}
