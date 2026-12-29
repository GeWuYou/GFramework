---
title: "数据与版本化存档"
description: "用原子化、版本化的存档仓库与指纹守卫文档保护玩家进度，优雅处理版本迁移、模组数据块与损坏恢复。"
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["SaveRepository<TSaveData>", "SaveRepositoryOptions<TSaveData>", "SaveConfiguration", "SaveMigrationGraph", "SaveMigrationStep", "PreparedSave<TSaveData>", "ModSavePolicy", "VersionedDocumentStore<T>", "GuardedDocumentSlot<T>", "SaveCatalogStore<TEntry, TPayload>", "GuardedSaveWorkflow<TProfile, TCheckpoint>", "JsonSaveDocumentCodec", "UnifiedSettingsDataRepository", "DataRepository", "DataRepositoryOptions"]
difficulty: "intermediate"
---

# 数据与版本化存档 {#overview}

每个做过中大型游戏的开发者几乎都踩过同一个噩梦：玩家辛辛苦苦打了三十个小时，游戏在存盘瞬间崩溃或断电，下次启动时整个存档变成半截 JSON；又或者你发了一个大版本更新，重构了背包和任务结构，结果老玩家的旧档直接反序列化报错，甚至还没等玩家确认，启动代码就把旧档覆盖成了空的默认值。

GFramework 的数据层把“底层文件读写”（见[文件存储与快照](./storage.md)）与“上层版本化存档工作流”拆分开来。无论你只需要一个带并发防覆盖保护的单文件档案，还是需要支持多槽位、双向版本迁移、无损备份和模组数据块的完整存档系统，都可以只引入刚刚够用的那一档，而不必把整套复杂逻辑手写一遍。

## 何时使用与何时不要用 {#when-to-use}

先按你游戏里的真实场景选对工具，再决定是否需要完整存档仓库：

| 你的游戏场景 | 推荐类型 | 什么时候不要用它 |
| --- | --- | --- |
| 只需要保存一份轻量缓存或一次性导出文件 | `DataRepository` | 需要跨版本迁移、防并发覆写或留存无损备份时不要用 |
| 单个进度文件（如指挥官档案、局内断点、Rougelike 当前局），希望防止写坏与并发覆盖 | `VersionedDocumentStore<T>` / `GuardedDocumentSlot<T>` | 需要多槽位版本迁移图或模组存档隔离时升级到 `SaveRepository<TSaveData>` |
| 单个目录文件 + 多个独立槽位载荷，按槽位管理存档列表 | `SaveCatalogStore<TEntry, TPayload>` | 只需要单一文件时没必要多维护一层目录索引 |
| “长期主档案 + 局内频繁自动保存断点”双层结构 | `GuardedSaveWorkflow<TProfile, TCheckpoint>` | 没有“局内断点结算回写主档案”的玩法循环时不必引入 |
| 多槽位完整存档，要求升降级迁移图、提交前无损备份、内容包校验与模组数据块 | `SaveRepository<TSaveData>` | 只有两个字段的 Game Jam 原型完全没必要上完整迁移图 |
| 把音频、画面、按键等多份玩家偏好聚合进同一个设置文件 | `UnifiedSettingsDataRepository` | 玩家进度存档请用上面的文档或槽位仓库，不要塞进设置文件 |

## 多槽位版本化存档：`SaveRepository<TSaveData>` {#repository}

当你的游戏要正式发售并长期更新时，**不要让当前版本的游戏 DTO 背负历史版本的旧字段**。`SaveRepository<TSaveData>` 采用“文档优先”的设计：所有版本迁移都在反序列化为 `TSaveData` 之前、直接针对原始文档块（`SaveDataBlock`）完成，你的主模型永远只需要描述当前版本的业务结构。

组装 `SaveRepository<TSaveData>` 时，需要显式提供三件东西：

1. **支持 `IStorageBackup` 的底层存储**：例如 `FileStorage`、`GodotFileStorage` 或测试用的 `InMemoryStorage`。
2. **`SaveConfiguration`**：声明存档根目录（如 `"saves"`）、槽位前缀（如 `"slot_"`）和存档文件名（如 `"save.json"`）。
3. **`SaveRepositoryOptions<TSaveData>`**：`GameId` 和 `CurrentVersion` 为必填项（`required`），同时可配置零反射的 `Codec`、`Migrations` 迁移图、`Validate` 业务校验、可选的 `Content`（内容包快照策略）与 `ModPolicies`（模组存档策略）。

```csharp
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

using var storage = new FileStorage("GameData", new JsonSerializer(), ".json");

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

            return Task.FromResult(new SaveDataBlock
            {
                Version = 2,
                Data = json,
            });
        }),
]);

var options = new SaveRepositoryOptions<CampaignSaveData>
{
    GameId = "starlight-frontier",
    CurrentVersion = 2,
    Codec = JsonSaveDocumentCodec.Create(CampaignSaveJsonContext.Default),
    Migrations = migrations,
    Validate = static data =>
    {
        if (data.Chapter < 1)
            throw new InvalidDataException("Chapter 必须大于或等于 1。");
    },
};

var saves = new SaveRepository<CampaignSaveData>(
    storage,
    new SaveConfiguration { SaveRoot = "saves", SaveSlotPrefix = "slot_", SaveFileName = "save.json" },
    options);

await saves.SaveAsync(slot: 1, new CampaignSaveData { Chapter = 3, Gold = 450, Reputation = 12 })
    .ConfigureAwait(false);

public sealed class CampaignSaveData : IData
{
    public int Chapter { get; set; } = 1;
    public int Gold { get; set; }
    public int Reputation { get; set; }
}

[JsonSerializable(typeof(CampaignSaveData))]
internal sealed partial class CampaignSaveJsonContext : JsonSerializerContext;
```

::: tip 关于 `SaveMigrationGraph` 的路径选择
`SaveMigrationGraph` 只允许朝目标版本单调前进（升级只走升序边，降级只走降序边），并自动选择唯一的**最短路径**。如果你注册了多条等长分支路径，它会主动拒绝歧义，要求你在 `PrepareLoadAsync(slot, versionPath)` 中显式指定完整版本序列。升级边与降级边必须分开注册；如果某条升级边也会丢弃旧字段信息，记得把 `isLossy: true` 标出来，让读档流程强制弹窗请玩家确认。
:::

### 在 NativeAOT 与 IL 裁剪下使用 `JsonSaveDocumentCodec` {#aot-save-codec}

如果你计划发布 NativeAOT 或开启 IL 裁剪的包，务必通过 `JsonSaveDocumentCodec.Create(MySaveJsonContext.Default)`（传入源生成的 `JsonSerializerContext`）来构造编解码器。

一旦显式传入了 `IJsonTypeInfoResolver`，编解码器会严格通过 `JsonTypeInfo<T>` 序列化与反序列化，绝不静默回退到反射；若漏注册了某个存档 DTO，它会第一时间抛出 `InvalidOperationException`，让你在开发期就能暴露问题，而不是等到发布包上线才崩溃。

## 两阶段读档、迁移确认与无损备份 {#load}

老玩家最怕的不是“旧档需要迁移”，而是“迁移失败或降级丢失了某些 DLC 道具，原存档却已经被覆盖没了”。为此，`SaveRepository<TSaveData>` 把读档拆成了严格的**准备（Prepare）**与**提交（Commit）**两个阶段：准备阶段纯内存计算、零磁盘写入、不触碰游戏世界；只有等玩家确认并调用提交后，仓库才会先留存原始字节的无损备份，再原子替换槽位文件。

```mermaid
flowchart TD
    Exists["ExistsAsync(slot)"] -->|常规直读| Load["LoadAsync(slot)"]
    Load -->|版本与内容一致| World["直接用返回数据恢复游戏世界"]
    Load -->|抛出 SavePreparationRequiredException| Prep["PrepareLoadAsync(slot)"]
    Exists -->|推荐：主动预检| Prep
    Prep --> Candidate["PreparedSave（原指纹 + 候选字节 + Issues）"]
    Candidate --> Confirm{"RequiresConfirmation?"}
    Confirm -->|是：降级 / 有损迁移 / 缺失内容包修复| Prompt["向玩家展示 Issues 与 MigrationPath"]
    Prompt -->|玩家同意| CommitCheck{"RequiresCommit?"}
    Prompt -->|玩家取消| Abort["中止读档；磁盘原档分毫未动"]
    Confirm -->|否| CommitCheck
    CommitCheck -->|是| Commit["CommitPreparedAsync(slot, prepared)"]
    Commit --> Backup["校验原指纹 -> 写入无损备份 -> 原子替换槽位"]
    Backup --> World
    CommitCheck -->|否| World
    Restore["RestoreBackupAsync(slot, backupKey)"] -. "出问题时按原字节回滚" .-> Exists
```

实战中最稳妥的读档流程如下：

1. 在主菜单先用 `await saves.ExistsAsync(slot)` 决定是否点亮“继续游戏”按钮。
2. 玩家选择槽位时，直接调用 `var prepared = await saves.PrepareLoadAsync(slot)`（或先 `LoadAsync` 并在捕获 `SavePreparationRequiredException<TSaveData>` 时取出 `ex.Prepared`）。
3. 检查 `prepared.RequiresConfirmation`：如果为 `true`（例如版本降级、标记了 `isLossy: true` 的迁移，或缺少 DLC/内容包触发的修复），把 `prepared.Issues` 与 `prepared.MigrationPath` 展示在确认弹窗里，等玩家点头。
4. 检查 `prepared.RequiresCommit`：若需要写盘，调用 `var committed = await saves.CommitPreparedAsync(slot, prepared)`，并用 `committed.Data` 恢复游戏世界；否则直接使用 `prepared.Data`。
5. 若玩家事后想回退到迁移前的原始字节，可列出并调用 `RestoreBackupAsync(slot, backupKey)`，然后再按正常流程重新加载。

::: info `PreparedSave<TSaveData>.Data` 的隔离保护
每次读取 `prepared.Data` 都会返回一份独立克隆，防止你在预览界面里顺手改了对象属性，结果污染了稍后要提交的已验证候选字节。
:::

## 模组存档隔离与保留策略 {#mod-data}

<span id="模组数据"></span>

当玩家装了十几个模组、某天临时卸载了其中一个去排查冲突，再保存游戏时，最糟糕的体验就是“那个被临时禁用的模组存档全没了”。`SaveRepository<TSaveData>` 通过 `ModSavePolicy` 和 `ModSaveSession` 解决这一问题：

- **活跃模组声明策略**：在 `SaveRepositoryOptions<TSaveData>.ModPolicies` 中为每个已启用的模组注册 `new ModSavePolicy(modId, currentVersion, migrations)`，每个模组拥有独立的版本号和迁移图。
- **未启用模组自动保留**：读档时，当前未激活模组的数据块会以不透明原始块保留在 `prepared.ModState` 中，绝不会执行缺失模组的代码，也不会静默删掉它们的数据。
- **隔离写入范围**：开新档时调用 `saves.CreateModState()`；继续游戏时取用 `prepared.ModState`。每个活跃模组只通过分配给自己的 `ModSaveScope` 读写数据，彼此无法越界覆盖。
- **整份文档原子提交**：存盘时调用 `await saves.SaveDocumentAsync(slot, data, modState)`，把游戏主进度与全部模组数据块作为一个原子文档一起落盘。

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

- `Missing`：文件或目录不存在，可直接创建（当底层存储实现 `IExclusiveSnapshotStorage` 时，会自动采用操作系统级 `FileMode.CreateNew` 原子独占新建）。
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
                return DocumentParseResult<ProfileDoc>.Corrupt("档案内容为空。");
            if (doc.SchemaVersion != 1)
                return DocumentParseResult<ProfileDoc>.IncompatibleVersion($"不支持的版本: {doc.SchemaVersion}");
            return DocumentParseResult<ProfileDoc>.Valid(doc);
        }
        catch (JsonException ex)
        {
            return DocumentParseResult<ProfileDoc>.Corrupt(ex.Message);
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

- **`SaveCatalogStore<TEntry, TPayload>`**：把“槽位目录索引文档”和“多份独立槽位载荷”组合成事务语义。它强制要求每个 `slotId` 对应唯一的 `payloadKey`；如果写目录失败或被取消，会自动回滚内存目录项和旧载荷快照。支持设置 `OffloadSerialization = true`，将后台序列化透传至目录槽与全部独立载荷槽。
- **UTF-8 零中转编解码与单文件自动迁移**：`VersionedDocumentStore<T>` 与 `GuardedDocumentSlot<T>` 除了文本委托外，还提供直接接受 `IStorageBackup` 与 `Func<T, ReadOnlyMemory<byte>>` / `Func<ReadOnlyMemory<byte>, DocumentParseResult<T>>` 的构造重载，避免 UTF-16 与 `byte[]` 二次分配；同时可直接挂载可选 `SaveMigrationGraph`（与 `TargetVersion`、`VersionPropertyName`），在加载旧版本 JSON 文档时自动执行多跳迁移，并保留原磁盘指纹以支持受保护写回。
- **`GuardedSaveWorkflow<TProfile, TCheckpoint>`（接口注入与防抖重试）**：接受 `IGuardedDocumentSlot<T>` 抽象接口（同时保留具体 `GuardedDocumentSlot<T>` 构造重载与 `ProfileSlot`/`CheckpointSlot` 属性签名以完全兼容 `v4.0.0`，并额外提供 `ProfileDocumentSlot`/`CheckpointDocumentSlot` 访问自定义接口槽），专门服务于“局外永久档案 + 局内频繁自动保存断点”的 Roguelike / 战役结构。配置 `AutoSaveDebounceOptions(IdleSeconds, MinIntervalSeconds, MaxDirtyAgeSeconds)` 与 `CanSavePredicate` 后，每帧推进 `TryStepAutoSave` 即可实现空闲合并、最小写入间隔限流、最大脏龄防饥饿、修订号短路与失败自动恢复脏态重试；关键节点可通过 `TryFlushAutoSaveImmediate` 绕过防抖窗口立即落盘。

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
- **损坏设置文件的只读锁存**：给 `UnifiedSettingsDataRepository` 配置 `DataRepositoryOptions.LatchReadOnlyOnCorruptLoad = true` 后，一旦设置文件损坏，仓库会锁死为只读（`IsReadOnlyLatched == true`）并拒绝写入，直到玩家明确确认重置并调用 `ClearReadOnlyLatch(...)`（详见[玩家设置](./setting.md)）。

## 常见踩坑 {#common-pitfalls}

::: warning 坑 1：把损坏存档直接用默认值覆盖回去
很多新手看到 `LoadAsync` 解析失败，顺手就 `new SaveData()` 然后立刻 `SaveAsync`——如果只是玩家磁盘临时权限问题或新旧版本差异，这么做会把玩家几十小时的原始字节彻底抹掉。使用 `GuardedDocumentSlot<T>` 时，遇到 `Corrupt` 或 `IncompatibleVersion` 务必先弹窗给玩家看，只有玩家点确认后才传 `confirmRecovery: true`。
:::

- **坑 2：在不同地方各自 `new FileStorage(...)` 指向同一目录**
  `VersionedDocumentStore<T>` 的进程内按键串行闸门只在**共享同一个 `IStorage` 实例与相同键**时生效。请在组合根创建一份底层存储单例，并通过 `DocumentStorageExtensions.AddDocumentStorage(storage)` 同时注册为 `IStorage` 与 `IStorageBackup`。
- **坑 3：跨进程同时写同一个存档目录**
  仓库内置的槽位闸门和按键锁都是进程内同步原语（除 `Missing` 文档的操作系统级 `FileMode.CreateNew` 独占新建外）。如果你的游戏允许双开客户端共享同一个用户目录，仍需要外层进程间文件锁或为不同实例隔离目录。
- **坑 4：忘记在 `SaveRepositoryOptions<TSaveData>` 中配置零反射编解码器就发 AOT 包**
  默认的 `new JsonSaveDocumentCodec()` 在未配置 `TypeInfoResolver` 时会回退到反射序列化，发布裁剪/NativeAOT 包时可能运行期失败。请尽早切到 `JsonSaveDocumentCodec.Create(MyJsonContext.Default)`。

## 核心 API 速查 {#api-summary}

| 类型 | 命名空间 | 职责 |
| --- | --- | --- |
| `SaveRepository<TSaveData>` | `GFramework.Game.Data` | 多槽位版本化存档、迁移图执行、无损备份与模组数据块 |
| `SaveRepositoryOptions<TSaveData>` | `GFramework.Game.Data` | 声明 `GameId`、`CurrentVersion`、`Codec`、`Migrations`、`Validate`、`Content` 与 `ModPolicies` |
| `PreparedSave<TSaveData>` | `GFramework.Game.Data` | 零副作用预检结果，携带原始指纹、`Issues`、`MigrationPath`、`RequiresConfirmation` 与 `ModState` |
| `JsonSaveDocumentCodec` | `GFramework.Game.Data` | 严格 UTF-8 JSON 信封与 DTO 编解码器，支持注入 `IJsonTypeInfoResolver` 实现零反射 |
| `VersionedDocumentStore<T>` | `GFramework.Game.Data` | 带 SHA-256 指纹校验、可选后台 `OffloadSerialization` 的单文件文档仓库 |
| `GuardedDocumentSlot<T>` | `GFramework.Game.Data` | 有状态单槽包装，自动维护最近一次 `Observed` 指纹状态 |
| `SaveCatalogStore<TEntry, TPayload>` | `GFramework.Game.Data` | 目录索引文档 + 多槽位载荷文件的事务式管理 |
| `GuardedSaveWorkflow<TProfile, TCheckpoint>` | `GFramework.Game.Data` | 主档案 + 局内断点自动保存合并与代际安全结算 |

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title": "文件存储与快照", "description": "了解 FileStorage、严格 LSP 的 ScopedStorage 家族、IStorageBackup 与原子替换语义。", "href": "/game/storage", "badge": "存储"},
  {"title": "玩家设置管理", "description": "学习如何用 SettingsModel、SettingsSystem 与只读锁存管理偏好设置。", "href": "/game/setting", "badge": "设置"},
  {"title": "实现版本化存档教程", "description": "跟着实战步骤从零搭建多槽位存档、备份与读档流程。", "href": "/tutorials/save-system", "badge": "教程"},
  {"title": "迁移版本化存档教程", "description": "动手构建支持升级、降级与有损确认的完整存档迁移图。", "href": "/tutorials/data-migration", "badge": "教程"}
]' />
