---
title: "数据与版本化存档"
description: "用 SHA-256 指纹守卫 UTF-8 文档、SaveMigrationGraph、事务型 SaveCatalogStore、多槽位 GuardedSaveWorkflow 与零反射 JsonSaveDocumentCodec 保护玩家进度。"
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 10"
key_apis: ["VersionedDocumentStore<T>", "VersionedDocumentStoreOptions<T>", "AotJsonDocumentCodec", "CoalescedCheckpointSlot<T>", "GuardedDocumentSlot<T>", "SaveCatalogStore<TEntry, TPayload>", "GuardedSaveWorkflow", "GuardedSaveWorkflow<TProfile, TCheckpoint>", "SaveMigrationGraph", "SaveMigrationStep", "JsonSaveDocumentCodec", "UnifiedSettingsDataRepository", "DataRepositoryOptions"]
difficulty: "intermediate"
---

# 数据与版本化存档 {#overview}

每个做过中大型游戏的开发者几乎都踩过同一个噩梦：玩家辛辛苦苦打了三十个小时，游戏在存盘瞬间崩溃或断电，下次启动时整个存档变成半截 JSON；又或者你发了一个大版本更新，重构了背包和任务结构，结果老玩家的旧档直接反序列化报错，甚至还没等玩家确认，启动代码就把旧档覆盖成了空的默认值。

GFramework 的数据层把“底层文件读写”（见[文件存储与快照](./storage.md)）与“上层版本化存档工作流”拆分开来。无论你只需要一个带并发防覆盖保护的单文件档案，还是需要支持多槽位、双向版本迁移、无损备份和模组数据块的完整存档系统，都可以只引入刚刚够用的那一档，而不必把整套复杂逻辑手写一遍。

## 何时使用与何时不要用 {#when-to-use}

先按你游戏里的真实场景选对工具，再决定是否需要完整存档仓库：

| 你的游戏场景 | 推荐类型 | 什么时候不要用它 |
| --- | --- | --- |
| 单个进度文件（如指挥官档案、局内断点、Roguelike 当前局），希望防止写坏与并发覆盖 | `VersionedDocumentStore<T>` / `GuardedDocumentSlot<T>` | 需要多文件协同或结算清理时升级到 `SaveCatalogStore` 或 `GuardedSaveWorkflow` |
| 单个目录文件 + 多个独立槽位载荷，按槽位管理存档列表（支持 UTF-8 或文本委托） | `SaveCatalogStore<TEntry, TPayload>` | 只需要单一文件时没必要多维护一层目录索引 |
| 3 个以上异构命名槽位统一加载、损坏恢复巡检与两阶段清理结算 | `GuardedSaveWorkflow` | 需要代际自动存档防抖循环时使用 `GuardedSaveWorkflow<TProfile, TCheckpoint>` |
| “长期主档案 + 局内频繁自动保存断点”双层结构（支持额外注册附加命名槽位） | `GuardedSaveWorkflow<TProfile, TCheckpoint>` | 没有“局内断点结算回写主档案”的玩法循环时不必引入 |
| 版本化 JSON 文档信封、升降级迁移图与模组数据块 | `JsonSaveDocumentCodec` + `SaveMigrationGraph` | 只有两个字段的轻量原型完全没必要上完整迁移图 |
| 把音频、画面、按键等多份玩家偏好聚合进同一个单层 UTF-8 JSON 设置文件 | `UnifiedSettingsDataRepository` | 玩家进度存档请用上面的文档或工作流，不要塞进设置文件 |

## 文档优先的版本迁移：`JsonSaveDocumentCodec` 与 `SaveMigrationGraph` {#repository}

当你的游戏要正式发售并长期更新时，**不要让当前版本的游戏 DTO 背负历史版本的旧字段**。GFramework v5.0 将持久化统一收口至零反射 `JsonSaveDocumentCodec`（强制显式 `IJsonTypeInfoResolver` / `JsonTypeInfo<T>`）、`SaveMigrationGraph`、`VersionedDocumentStore<T>`、`SaveCatalogStore<TEntry, TPayload>` 与 `GuardedSaveWorkflow`（从旧版本升级请对照 [v5.0.0 迁移指南](../guides/migration-v5.md)）。

```csharp
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using GFramework.Game.Data;

var migrations = new SaveMigrationGraph([
    new SaveMigrationStep(
        fromVersion: 1,
        toVersion: 2,
        description: "将旧版 Coins 字段迁移为 Gold，并补齐初始声望值。",
        convertAsync: static (block, _) =>
        {
            var json = (JsonObject)block.Data.DeepClone();
            json["Gold"] = json["Coins"]?.GetValue<int>() ?? 0;
            json.Remove("Coins");
            json["Reputation"] = 0;
            return Task.FromResult(new SaveDataBlock { Version = 2, Data = json });
        }),
]);

// 在反序列化为当前 DTO 之前，先对原始 SaveDataBlock 执行规划与迁移
var oldBlock = new SaveDataBlock
{
    Version = 1,
    Data = new JsonObject { ["Chapter"] = 3, ["Coins"] = 150 },
};
var planned = migrations.Plan(fromVersion: 1, toVersion: 2);
var upgraded = await SaveMigrationGraph.ConvertAsync(oldBlock, planned).ConfigureAwait(false);
var current = JsonSaveDocumentCodec.DeserializeData(upgraded.Data, CampaignSaveJsonContext.Default.CampaignSaveData);

public sealed class CampaignSaveData
{
    public int Chapter { get; set; } = 1;
    public int Gold { get; set; }
    public int Reputation { get; set; }
}

[JsonSerializable(typeof(CampaignSaveData))]
internal sealed partial class CampaignSaveJsonContext : JsonSerializerContext;
```

::: tip 关于 `SaveMigrationGraph` 的路径选择
`SaveMigrationGraph` 只允许朝目标版本单调前进（升级只走升序边，降级只走降序边），并自动选择唯一的**最短路径**。需要无异常探查可达性时请调用 `TryPlan(fromVersion, toVersion, out var plan)`；对纯 `JsonObject` 原地变更优先注册同步原地步骤（`SaveMigrationStep.InPlace(...)` 或 `WithInPlaceStep(...)`），可避免每步 `Task` 分配与多余深拷贝。若存在多条等长分支，请在 `Plan`/`TryPlan` 中传入显式 `versionPath`；升级边与降级边需分开注册，有损升级请标注 `isLossy: true`。
:::

### 在 NativeAOT 与 IL 裁剪下使用 `JsonSaveDocumentCodec` {#aot-save-codec}

自 v5.0 起，`JsonSaveDocumentCodec` **彻底移除所有反射回退**——所有构造函数均要求显式传入 `IJsonTypeInfoResolver`（如源生成 `JsonSerializerContext`）或带解析器的 `JsonSerializerOptions`，同时提供直接接受 `JsonTypeInfo<T>` 的 `SerializeData<T>` 与 `DeserializeData<T>` 重载。若漏注册某个存档 DTO，开发期即立刻抛出 `InvalidOperationException`，绝不拖到发布包才崩溃。

## 多槽位协同与恢复巡检：`GuardedSaveWorkflow` {#load}

非泛型 `GuardedSaveWorkflow` 支持通过 `RegisterSlot<T>(slotId, slot)` 动态注册任意数量的异构命名 `IGuardedDocumentSlot<T>`，提供统一的顺序批量加载（`LoadAllAsync`）、跨槽位恢复巡检（`AnyRequiresRecovery` / `SlotsRequiringRecovery`）、按键串行安全保存/删除（`SaveSlotAsync<T>` / `DeleteSlotAsync`），以及两阶段结算（`SettleAsync<TPrimary>(primarySlotId, primaryData, clearSlotIds)`）与失败清理重试（`RetryPendingCleanupsAsync`）。

## 模组数据块 {#mod-data}

<span id="模组数据"></span>

`SaveDocument.Mods` 在文档信封中与 `SaveDocument.Game`、`SaveDocument.Content` 并列存储每个模组的 `SaveDataBlock`，使支持模组的游戏可以在禁用某个模组后将其数据块作为不透明 JSON 原样保留，而不执行禁用模组的代码。

## 单文件版本化文档与损坏恢复 {#versioned-document-store}

如果你的游戏不需要多槽位迁移图，只需要保护一份核心进度文件（如局外解锁档案或当前局断点），直接用 `VersionedDocumentStore<T>` 或它的有状态封装 `GuardedDocumentSlot<T>` 会轻快得多。它通过显式传入 `serialize` / `parse` 委托天然支持 `System.Text.Json` 源生成，并用 **SHA-256 指纹**把“并发覆写”和“覆盖损坏存档”拦在门外。

```mermaid
flowchart TD
    Load["LoadAsync()"] --> Status{"DocumentLoadStatus"}
    Status -->|Missing| Create["SaveAsync(value) -> 原子独占新建"]
    Status -->|Valid| Save["SaveAsync(value) -> SHA-256 指纹校验"]
    Status -->|Corrupt / IncompatibleVersion| Prompt["保留原文件，弹窗请求玩家确认重置"]
    Prompt -->|玩家确认| Recover["SaveAsync(value, confirmRecovery: true)"]
    Status -->|ReadFailed| Retry["提示 I/O 错误并重试读取"]
    Create --> Outcome{"DocumentSaveStatus"}
    Save --> Outcome
    Recover --> Outcome
    Outcome -->|Saved| Refresh["自动刷新最新观察指纹"]
    Outcome -->|Conflict| Reload["检测到并发改动 -> 重新加载"]
    Outcome -->|WriteFailed| Err["提示写入失败"]
```

读取结果被清晰地划分为五种 `DocumentLoadStatus`，让你无需靠捕获一堆杂乱异常去猜文件到底怎么了：

- `Missing`：文件或目录不存在，可直接创建（通过 `IStorage.TryCreateSnapshotAsync` 借助操作系统级 `FileMode.CreateNew` 原子独占新建）。
- `Valid`：校验通过，拿到业务对象 `Value` 与当前 SHA-256 `Fingerprint`。
- `IncompatibleVersion`：文件版本高于或低于当前支持的格式；磁盘原文件完整保留，未经 `confirmRecovery: true` 绝不覆盖。
- `Corrupt`：文件为空、JSON 截断或违反结构约束；磁盘原文件完整保留，供玩家导出排查或手动确认重置。
- `ReadFailed`：底层权限不足或磁盘 I/O 失败，必须先重试 `LoadAsync`。

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;

var storage = new InMemoryStorage();
using var slot = new GuardedDocumentSlot<ProfileDoc>(
    storage,
    "profile/campaign.json",
    static doc => JsonSerializer.Serialize(doc, ProfileJsonContext.Default.ProfileDoc),
    static raw =>
    {
        try
        {
            var doc = JsonSerializer.Deserialize(raw, ProfileJsonContext.Default.ProfileDoc);
            if (doc is null)
                return DocumentParseResult.Corrupt<ProfileDoc>("档案内容为空。");
            if (doc.SchemaVersion != 1)
                return DocumentParseResult.IncompatibleVersion<ProfileDoc>($"不支持的版本: {doc.SchemaVersion}");
            return DocumentParseResult.Valid(doc);
        }
        catch (JsonException ex)
        {
            return DocumentParseResult.Corrupt<ProfileDoc>(ex.Message);
        }
    });

var loaded = await slot.LoadAsync().ConfigureAwait(false);
if (loaded.RequiresRecoveryConfirmation)
{
    // 只有玩家在 UI 里明确点击“重置损坏档案”后，才传入 confirmRecovery: true
    await slot.SaveAsync(new ProfileDoc(), confirmRecovery: true).ConfigureAwait(false);
}
else if (loaded.CanWriteWithoutConfirmation)
{
    var profile = loaded.Value ?? new ProfileDoc();
    profile.UnlockedStages += 1;
    await slot.SaveAsync(profile).ConfigureAwait(false);
}

public sealed class ProfileDoc
{
    public int SchemaVersion { get; set; } = 1;
    public int UnlockedStages { get; set; } = 1;
}

[JsonSerializable(typeof(ProfileDoc))]
internal sealed partial class ProfileJsonContext : JsonSerializerContext;
```

### 进阶组合：`SaveCatalogStore` 与 `GuardedSaveWorkflow` {#catalog-and-guarded-workflow}

- **`SaveCatalogStore<TEntry, TPayload>`**：把“槽位目录索引文档”和“多份独立槽位载荷”组合成事务语义，同时支持零 UTF-16 中转的 `ReadOnlyMemory<byte>` 构造重载与文本委托重载。它强制要求每个 `slotId` 对应唯一的 `payloadKey`；如果写目录失败或被取消，会自动回滚内存目录项和旧载荷快照。支持设置 `OffloadSerialization = true`，将后台序列化透传至目录槽与全部独立载荷槽。
- **UTF-8 零中转编解码、AOT 助手与纯增量版本快路径**：将 `AotJsonDocumentCodec.CreateVersionedUtf8<T>`（配合 `AotJsonDocumentCodec.WithRelaxedUtf8Escaping` 避免中文转义膨胀）接入 `VersionedDocumentStore<T>` 或 `GuardedDocumentSlot<T>`，即可在全量反序列化前执行零分配根版本号预检。对于仅新增字段的向后兼容版本升级，配置 `VersionedDocumentStoreOptions<T>.IsCompatibleReadVersion` 与 `PostDeserializeMigrate` 可直接跳过 `JsonNode` DOM 往返，同时保留 `SaveMigrationGraph` 应对结构性变更。
- **开箱即用检查点门面（`CoalescedCheckpointSlot<T>`）**：将 `IStorage`、`VersionedDocumentStore<T>`、`GuardedDocumentSlot<T>`、防抖最新优先合并写入与 `.bak`/`.corrupt` 侧车保护整合进单一 `IAsyncDisposable` 门面，提供 `IsDirty`、`MarkDirty(bool highPriority)`、`LoadAsync`、`StepAutosaveAsync`、`FlushAsync` 与 `ClearAsync`。
- **`GuardedSaveWorkflow` 与 `GuardedSaveWorkflow<TProfile, TCheckpoint>`**：非泛型 `GuardedSaveWorkflow` 支持任意数量的异构命名槽位；双槽 `GuardedSaveWorkflow<TProfile, TCheckpoint>`（同时支持通过 `RegisterSlot<T>` 注册附加命名槽位）专门服务于“局外永久档案 + 局内频繁自动保存断点”的 Roguelike / 战役结构。配置 `AutoSaveDebounceOptions(IdleSeconds, MinIntervalSeconds, MaxDirtyAgeSeconds)` 与 `CanSavePredicate` 后，每帧推进 `TryStepAutoSave` 即可实现空闲合并、最小写入间隔限流、最大脏龄防饥饿、修订号短路与失败自动恢复脏态重试；关键节点可通过 `TryFlushAutoSaveImmediate` 绕过防抖窗口立即落盘。

### 纯域层防抖策略（`DirtyFlushDebouncePolicy`） {#dirty-flush-debounce-policy}

当你的纯 C# 核心模拟或领域层受分层约束（`GF_Arch_001`）不引用 `GFramework.Game` 时，可直接引入 `GeWuYou.GFramework.Gameplay.Common`（`GFramework.Gameplay.Common.Persistence`）中的 `DirtyFlushDebouncePolicy` 与 `DirtyFlushDebounceOptions`，以零引擎、零 DI 依赖的方式驱动空闲合并、最小间隔限流、最大脏龄防饥饿与失败重试状态机：

```csharp
using GFramework.Gameplay.Common.Persistence;

var policy = new DirtyFlushDebouncePolicy(
    new DirtyFlushDebounceOptions(IdleSeconds: 2.0, MinIntervalSeconds: 5.0, MaxDirtyAgeSeconds: 30.0));

policy.MarkDirty(revision: 42);
if (policy.ShouldFlush(deltaSeconds: 2.1) && policy.TryReserveFlush(out var rev))
{
    var saved = TryPersistSnapshot(rev);
    if (saved)
        policy.NotifyFlushSucceeded(rev);
    else
        policy.NotifyFlushFailed(rev); // 若尚未被更新修订覆盖，自动恢复脏态以供重试
}
```

```csharp
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;

var storage = new InMemoryStorage();
var migrations = new SaveMigrationGraph(
[
    new SaveMigrationStep(1, 2, "补充默认积分字段", static (block, _) =>
    {
        var next = block.Clone();
        next.Version = 2;
        next.Data["score"] = 0;
        return Task.FromResult(next);
    }),
]);

using var profileSlot = new GuardedDocumentSlot<ProfileDoc>(
    storage,
    "profile.json",
    SerializeProfileUtf8,
    ParseProfileUtf8,
    migrationGraph: migrations);
using var checkpointSlot = new GuardedDocumentSlot<RunCheckpoint>(
    storage,
    "checkpoint.json",
    SerializeCheckpointUtf8,
    ParseCheckpointUtf8);

using var workflow = new GuardedSaveWorkflow<ProfileDoc, RunCheckpoint>(
    profileSlot,
    checkpointSlot,
    new AutoSaveDebounceOptions(IdleSeconds: 2.0, MinIntervalSeconds: 5.0, MaxDirtyAgeSeconds: 30.0),
    canSavePredicate: () => !isTransitioningScene);

await workflow.LoadAllAsync().ConfigureAwait(false);
workflow.MarkAutoSaveDirty(revision: state.Revision);

// 在游戏循环中推进防抖步进；写盘失败或冲突时会自动保留脏标记供下次重试
if (workflow.TryStepAutoSave(deltaSeconds, () => state.CaptureCheckpoint(), out var saveTask))
{
    await saveTask.ConfigureAwait(false);
}

// 关键事件（如击败首领或切出游戏）可绕过防抖窗口立即落盘
if (workflow.TryFlushAutoSaveImmediate(() => state.CaptureCheckpoint(), out var urgentTask, revision: state.Revision))
{
    await urgentTask.ConfigureAwait(false);
}
```

- **大存档后台序列化**：如果单份存档体积较大、在主线程序列化会掉帧，可将 `VersionedDocumentStore<T>.OffloadSerialization = true`（或 `GuardedDocumentSlot<T>.OffloadSerialization = true` / `SaveCatalogStore<,>.OffloadSerialization = true`），把序列化委托放到后台线程池执行（前提是你传进去的对象在保存完成前不会被主线程继续改动）。
- **损坏设置文件的只读锁存**：给 `UnifiedSettingsDataRepository` 配置 `DataRepositoryOptions.LatchReadOnlyOnCorruptLoad = true` 后，一旦设置文件损坏，仓库会锁死为只读（`IsReadOnlyLatched == true`）并拒绝写入，直到玩家明确确认重置并调用 `await ClearReadOnlyLatchAsync(...)`（详见[玩家设置](./setting.md)）。

## 合并后台写入、侧车保护与目录维护 {#coalescing-and-maintenance}

当背包变更、养成属性或高频局内进度短时间内连续触发保存时，可以用 `CoalescingDocumentWriter<T>` 把突发写入汇聚到单一的“最新快照优先（latest-wins）”后台通道中，既避免频繁写盘抖动，又不丢失最终状态：

```csharp
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;

using var slot = new GuardedDocumentSlot<ProfileDoc>(
    storage,
    "profile.json",
    SerializeProfileUtf8,
    ParseProfileUtf8)
{
    PreserveBackupSnapshot = true,
    PreserveCorruptSnapshot = true,
};

// 首次写入前必须先加载并校验槽位状态，让 GuardedDocumentSlot 建立当前指纹基线
var loadResult = await slot.LoadAsync().ConfigureAwait(false);
if (loadResult.Status is not (DocumentLoadStatus.Valid or DocumentLoadStatus.Missing))
{
    throw new InvalidOperationException($"档案槽位状态为 {loadResult.Status}，恢复确认前不可启动后台自动保存。");
}

await using var writer = CoalescingDocumentWriter.ForSlot(
    slot,
    onWriteError: ex => logger.LogWarning(ex, "后台档案保存失败。"));

// 始终传入不可变或深拷贝快照；尚未开始落盘的中间状态会自动合并为最新一份
writer.Enqueue(state.CaptureImmutableProfileSnapshot());

// 切场景或退出前等待截至当前的所有入队写入落盘
await writer.FlushPendingWritesAsync().ConfigureAwait(false);
```

- **快照所有权与优雅停机**：传入 `Enqueue` 的对象必须不可变或已独立深拷贝，避免主线程后续修改与后台序列化并发竞争。退出流程中调用 `await writer.DisposeAsync()` 可优雅排空最后一份待写快照（若未配置 `onWriteError` 回调，未观测的最终写入异常会在 `DisposeAsync` 中抛出）；同步 `Dispose()` 会立即取消在途写入而不阻塞 UI 线程。
- **可选 `.bak` 与 `.corrupt` 侧车保护**：在 `VersionedDocumentStore<T>` 或 `GuardedDocumentSlot<T>` 上开启 `PreserveBackupSnapshot` 与 `PreserveCorruptSnapshot` 后，覆盖前会尽力保留最近一次有效副本到 `<key>.bak`（可通过 `LoadBackupAsync` 读取），遇到损坏字节时会尽力留存到 `<key>.corrupt`，且侧车写入失败不会阻断主流程回退。
- **多槽位目录维护（`SaveCatalogStore<TEntry, TPayload>`）**：
  - 使用 `SaveCatalogStoreCodec.CreateJsonEnvelopeUtf8(...)` 可在目录 JSON 中保存可选 `SaveCatalogHeader`（`FormatVersion`、`ActiveSlotId`、`UpdatedAtUtc`、`Metadata`），同时向后兼容旧版裸数组目录。
  - 通过 `UpdateEntryMetadataAsync`（严格按序校验载荷键不可改名或仅改大小写）与 `UpdateCatalogHeaderAsync` 仅更新目录索引，无需重写大体积载荷文件。
  - 通过 `MaxEntries`、`IsPinnedPredicate` 与 `EvictionOrderComparer` 配置自动或显式（`ApplyRetentionAsync`）保留淘汰；配置 `PayloadMigrationGraph` + `PayloadTargetVersion` 在读档时透明迁移槽位载荷；调用 `SweepOrphanPayloadsAsync`（清理前会在并发锁下重新刷新存储目录，且在目录损坏时拒绝清理）安全回收孤立载荷文件。

## 常见踩坑 {#common-pitfalls}

::: warning 坑 1：把损坏存档直接用默认值覆盖回去
很多新手看到 `LoadAsync` 解析失败，顺手就 `new SaveData()` 然后立刻 `SaveAsync`——如果只是玩家磁盘临时权限问题或新旧版本差异，这么做会把玩家几十小时的原始字节彻底抹掉。使用 `GuardedDocumentSlot<T>` 时，遇到 `Corrupt` 或 `IncompatibleVersion` 务必先弹窗给玩家看，只有玩家点确认后才传 `confirmRecovery: true`。
:::

- **坑 2：在不同地方各自 `new FileStorage(...)` 指向同一目录**
  `VersionedDocumentStore<T>` 的进程内按键串行闸门只在**共享同一个 `IStorage` 实例与相同键**时生效。请在组合根创建一份底层存储单例，并通过 `DocumentStorageExtensions.AddDocumentStorage(storage)` 注册为 `IStorage`。
- **坑 3：跨进程同时写同一个存档目录**
  仓库内置的槽位闸门和按键锁都是进程内同步原语（除 `Missing` 文档的操作系统级 `FileMode.CreateNew` 独占新建外）。如果你的游戏允许双开客户端共享同一个用户目录，仍需要外层进程间文件锁或为不同实例隔离目录。

## 核心 API 速查 {#api-summary}

| 类型 | 命名空间 | 职责 |
| --- | --- | --- |
| `JsonSaveDocumentCodec` | `GFramework.Game.Data` | 严格 UTF-8 JSON 信封与 DTO 编解码器，强制零反射 `IJsonTypeInfoResolver` / `JsonTypeInfo<T>` |
| `AotJsonDocumentCodec` | `GFramework.Game.Data` | 面向源生成 `JsonTypeInfo<T>` 的零反射 UTF-8 根版本预检编解码工厂与宽松中文转义工具 |
| `SaveMigrationGraph` | `GFramework.Game.Data` | 单调最短路径的存档结构升级/降级规划（`Plan` / `TryPlan`）与异步/同步原地转换器 |
| `VersionedDocumentStore<T>` | `GFramework.Game.Data` | 带 SHA-256 指纹校验、`VersionedDocumentStoreOptions<T>` 兼容读取快路径、可选 `SaveMigrationGraph` 与后台 `OffloadSerialization` 的单文件存储 |
| `GuardedDocumentSlot<T>` | `GFramework.Game.Data` | 有状态单槽包装，自动维护最近一次 `Observed` 指纹状态及可选 `.bak`/`.corrupt` 侧车副本 |
| `CoalescedCheckpointSlot<T>` | `GFramework.Game.Data` | 封装防抖最新优先合并写入与 `.bak`/`.corrupt` 侧车保护的一体化 `IAsyncDisposable` 检查点门面 |
| `CoalescingDocumentWriter<T>` | `GFramework.Game.Data` | 单通道最新快照优先的后台合并写入器，支持 `FlushPendingWritesAsync` 与优雅 `DisposeAsync` 排空 |
| `SaveCatalogStore<TEntry, TPayload>` | `GFramework.Game.Data` | 内置并发门控的多槽位目录存储器，支持 `SaveCatalogHeader`、仅元数据更新、固定槽位保留淘汰、载荷迁移图与孤立文件清理 |
| `GuardedSaveWorkflow` | `GFramework.Game.Data` | 通用多槽位异构文档守卫工作流，支持统一加载、恢复巡检与两阶段结算 |
| `GuardedSaveWorkflow<TProfile, TCheckpoint>` | `GFramework.Game.Data` | 主档案 + 局内断点自动保存合并、代际安全结算与附加命名槽位 |

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title": "文件存储与快照", "description": "了解全异步 FileStorage、ScopedStorage、StorageSnapshot 与原子替换语义。", "href": "/game/storage", "badge": "存储"},
  {"title": "玩家设置管理", "description": "学习如何用 SettingsModel、SettingsSystem 与只读锁存管理偏好设置。", "href": "/game/setting", "badge": "设置"},
  {"title": "实现版本化存档教程", "description": "跟着实战步骤从零搭建多槽位存档、备份与读档流程。", "href": "/tutorials/save-system", "badge": "教程"},
  {"title": "迁移版本化存档教程", "description": "动手构建支持升级、降级与有损确认的完整存档迁移图。", "href": "/tutorials/data-migration", "badge": "教程"}
]' />
