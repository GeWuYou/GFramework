---
title: "数据与版本化存档"
description: "选择合适的数据仓库，使用 SHA-256 指纹保护单文件文档，并通过准备/确认/提交两阶段安全迁移槽位存档。"
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["VersionedDocumentStore<T>", "GuardedDocumentSlot<T>", "SaveCatalogStore<TEntry, TPayload>", "GuardedSaveWorkflow<TProfile, TCheckpoint>", "SaveRepository<TSaveData>", "PreparedSave<TSaveData>", "DataRepository", "UnifiedSettingsDataRepository", "DataRepositoryOptions", "ModSavePolicy", "DocumentStorageExtensions"]
difficulty: "intermediate"
---

# 数据与版本化存档 {#overview}

GFramework 将底层键/文件 I/O（见[文件存储](./storage.md)）与上层数据仓库分离，不同子系统只需按需选择版本校验、并发冲突防护与备份恢复能力。

| 任务 | 仓库 | 适用场景 |
| --- | --- | --- |
| 读写一份独立对象 | `DataRepository` | 轻量缓存或无需版本迁移的单对象记录 |
| 读写带 SHA-256 指纹保护的单文件版本化文档 | `VersionedDocumentStore<T>` / `GuardedDocumentSlot<T>` | 战役进度、指挥官档案、局内断点存档（支持 `System.Text.Json` 源生成零反射委托） |
| 将多个设置分区写入同一文件 | `UnifiedSettingsDataRepository` | 配合[玩家设置](./setting.md)聚合所有偏好分区 |
| 使用槽位、版本迁移、备份、内容包快照与模组数据块 | `SaveRepository<TSaveData>` | 完整多槽位存档系统与升降级/缺包恢复 |

## 单文件版本化文档 {#versioned-document-store}

当子系统以单文件持久化版本化文档并希望使用显式 `serialize` / `parse` 委托（天然适配 `System.Text.Json` 源生成、零反射）时，使用 `VersionedDocumentStore<T>`。底层传入任意同时实现 `IStorageBackup` 的存储（如 `FileStorage`、`GodotFileStorage` 或 `InMemoryStorage`）。

```mermaid
flowchart TD
    Load["LoadAsync()"] --> Status{"DocumentLoadStatus"}
    Status -->|Missing| Create["SaveGuardedAsync(value, observed) -> 原子独占新建"]
    Status -->|Valid| Save["SaveGuardedAsync(value, observed) -> SHA-256 指纹校验"]
    Status -->|Corrupt / IncompatibleVersion| Prompt["保留原文件并提示玩家确认"]
    Prompt -->|confirmRecovery = true| Recover["SaveGuardedAsync(value, observed, confirmRecovery: true)"]
    Status -->|ReadFailed| Retry["上报 I/O 错误并重试读取"]
    Create --> Outcome{"DocumentSaveStatus"}
    Save --> Outcome
    Recover --> Outcome
    Outcome -->|Saved| Update["更新并保留最新指纹"]
    Outcome -->|Conflict| Reload["检测到并发改动 -> 重新加载并确认"]
    Outcome -->|WriteFailed| Err["上报写入错误"]
```

`LoadAsync` 将读取结果明确划分为五种 `DocumentLoadStatus`：

- `Missing`：目标文件或父目录不存在，可直接新建。
- `Valid`：读取、解析与版本校验通过，返回业务 `Value` 与 SHA-256 `Fingerprint`。
- `IncompatibleVersion`：已读取文件但模式版本不兼容；原文件完整保留并返回 `Fingerprint`，覆盖重建必须经显式确认。
- `Corrupt`：内容为空、语法损坏或违反结构约束；原文件完整保留并返回 `Fingerprint`。
- `ReadFailed`：底层 I/O 或权限错误导致未能读取字节。

将原始 `DocumentLoadResult<T>` 传给 `SaveGuardedAsync`（或向 `SaveAsync` 传入 `expectedFingerprint`）可避免静默覆盖并发改动（返回 `DocumentSaveStatus.Conflict`）：

- 同一进程内共享**同一个 `IStorage` 实例与相同键**的 `VersionedDocumentStore<T>` 会自动共享按键串行闸门。
- 当底层存储同时实现 `IExclusiveSnapshotStorage`（如 `FileStorage`、`GodotFileStorage`、`InMemoryStorage`）时，`SaveGuardedAsync` 对 `Missing` 文档采用原子独占新建（`TryCreateSnapshotAsync` / `FileMode.CreateNew`）。
- 需要在宿主线程内持续维护单个受保护槽位时，可直接组合有状态的 `GuardedDocumentSlot<T>`，统一跟踪最新 `Observed` 结果并在 `LoadAsync`、`SaveAsync` 与 `DeleteObservedAsync` 成功后自动刷新指纹。
- 面向大体积存档文档时，可启用 `VersionedDocumentStore<T>.OffloadSerialization = true`，将序列化委托卸载到后台线程池执行（调用方需保证对象在序列化完成前不再被并发修改）。

### 目录索引槽位存储与受保护结算工作流 {#catalog-and-guarded-workflow}

- **`SaveCatalogStore<TEntry, TPayload>`**：基于 `GuardedDocumentSlot<T>` 维护一个目录索引文档与多份独立槽位载荷文件：
  - 首次读写时自动加载已有目录；强制保证不同 `slotId` 绑定各自唯一的规范化 `payloadKey`，防止多槽位误写同一载荷文件。
  - `SaveSlotAsync` / `DeleteSlotAsync` 默认要求健康目录（受损或不兼容目录需显式传入 `confirmRecovery: true`）；写入目录失败或取消时自动回滚内存目录项与旧载荷快照，切换 `payloadKey` 后尽力清理被取代的旧载荷文件。
  - 通过 `SaveCatalogSlotLoadResult<TEntry, TPayload>` 与 `SaveCatalogSlotStatus` 明确区分缺失、有效、载荷损坏或版本不兼容。
- **`GuardedSaveWorkflow<TProfile, TCheckpoint>`**：协调“主档案 + 局内断点”两层 `GuardedDocumentSlot` 文档的读写：
  - `EnqueueAutoSave` 合并高频断点保存请求并顺序排空，避免重入与失败任务污染后续保存；`BeginSessionAsync` 递增断点代际使旧局队列自动失效。
  - `SettleAsync` 返回 `GuardedSettlementResult`，先以指纹守卫提交主档案，再按会话代数清理已结算断点；若断点删除因瞬时 I/O 错误失败，会保留待清理状态并在 `RetryPendingCheckpointCleanupAsync` 时核验指纹后补删，避免误删新一局的新断点。
- **损坏设置文件只读锁存**：为 `UnifiedSettingsDataRepository` 配置 `DataRepositoryOptions.LatchReadOnlyOnCorruptLoad = true` 后，若文件或任一设置分区损坏导致读取失败，仓库会进入只读锁存（`IsReadOnlyLatched == true`）并拒绝写入（抛出 `InvalidOperationException`），保护磁盘上的受损文件不被默认值覆盖；经玩家确认重置后，调用 `ClearReadOnlyLatch(reloadFromStorage: true)` 重新加载，或传 `false` 显式允许以当前内存值重置覆写。

```csharp
using System.Text.Json;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;

using var storage = new InMemoryStorage();
using var slot = new GuardedDocumentSlot<ProfileDoc>(
    storage,
    "profile/campaign.json",
    static doc => JsonSerializer.Serialize(doc, ProfileJsonContext.Default.ProfileDoc),
    static raw => ParseProfile(raw));

var loaded = await slot.LoadAsync().ConfigureAwait(false);
if (loaded.RequiresRecoveryConfirmation)
{
    // 覆盖受损或不兼容旧档前先获得玩家明确确认。
    var recovered = await slot.SaveAsync(new ProfileDoc(), confirmRecovery: true).ConfigureAwait(false);
}
else if (loaded.CanWriteWithoutConfirmation)
{
    var current = loaded.Value ?? new ProfileDoc();
    current.Chapter += 1;
    var saved = await slot.SaveAsync(current).ConfigureAwait(false);
}
```

可通过 `DocumentStorageExtensions.AddDocumentStorage(storage)` 将调用方持有的存储单例同时注册为 `IStorage` 与 `IStorageBackup`，确保容器内所有文档存储共享同一把进程内按键闸门。

::: warning 跨进程并发边界
按键串行闸门仅对**同一进程内共享同一 `IStorage` 实例**的协调器生效。除 `Missing` 文档的操作系统级独占新建外，跨进程或绕过协调器的写入仍需外层文件锁协调。
:::

## 存档仓库 {#repository}

当游戏需要多槽位存档、版本迁移图、提交前无损备份、内容包快照或模组存档块时，使用 `SaveRepository<TSaveData>`：

1. 在组合根提供支持 `IStorageBackup` 的存储（例如 `FileStorage` 或 `GodotFileStorage`）。
2. 通过 `SaveConfiguration` 配置存档根目录与槽位命名约定。
3. 通过 `SaveRepositoryOptions<TSaveData>` 配置 `GameId`、`CurrentVersion`、`ISaveDocumentCodec`、`SaveMigrationGraph`、校验逻辑及可选的 `ContentSaveOptions` / `ModSavePolicy`。
4. 让当前版本的游戏快照 DTO（`TSaveData`）实现 `IData`。历史版本迁移在反序列化为 `TSaveData` 之前作用于原始文档块，因此当前 DTO 无需背负历史遗留字段。

### 在 NativeAOT 与裁剪环境下使用 `JsonSaveDocumentCodec` {#aot-save-codec}

在启用 IL 裁剪或 NativeAOT 发布时，向 `JsonSaveDocumentCodec` 传入源生成的 `JsonSerializerContext`（实现了 `IJsonTypeInfoResolver`）或配置了 `TypeInfoResolver` 的 `JsonSerializerOptions`，使存档 DTO 严格通过 `JsonTypeInfo<T>` 完成零反射序列化与反序列化：

```csharp
using System.Text.Json.Serialization;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;

public sealed class CampaignSaveData : IData
{
    public int Chapter { get; set; }
    public int Gold { get; set; }
}

[JsonSerializable(typeof(CampaignSaveData))]
internal sealed partial class CampaignSaveJsonContext : JsonSerializerContext;

var options = new SaveRepositoryOptions<CampaignSaveData>
{
    GameId = "my-game",
    CurrentVersion = 1,
    Codec = JsonSaveDocumentCodec.Create(CampaignSaveJsonContext.Default),
};
```

当使用显式 `IJsonTypeInfoResolver`（或配置了 `TypeInfoResolver` / `TypeInfoResolverChain` 的 `JsonSerializerOptions`）构造编解码器时，未注册的存档载荷类型会立即抛出 `InvalidOperationException`，而不会静默回退到反射。

## 读取与确认 {#load}

当槽位存在版本迁移或内容包差异时，`SaveRepository<TSaveData>` 强制执行纯函数两阶段读档，确保在玩家确认前绝不修改原文件或污染活动世界：

```mermaid
flowchart TD
    Exists["ExistsAsync(slot)"] -->|直接读取| Load["LoadAsync(slot)"]
    Load -->|无需迁移与修复| World["用返回数据恢复游戏世界"]
    Load -->|抛出 SavePreparationRequiredException| Prep["PrepareLoadAsync(slot)"]
    Exists -->|主动预检| Prep
    Prep --> Candidate["PreparedSave (原始指纹 + 候选字节)"]
    Candidate --> CheckConfirm{"RequiresConfirmation?"}
    CheckConfirm -->|是: 降级 / 有损迁移 / 内容修复| UI["向玩家展示 Issues 与 MigrationPath"]
    UI -->|玩家批准| CheckCommit{"RequiresCommit?"}
    UI -->|玩家取消| Keep["中止读档；原文件保持原样"]
    CheckConfirm -->|否| CheckCommit
    CheckCommit -->|是| Commit["CommitPreparedAsync(slot, prepared)"]
    Commit --> Backup["写入无损备份 + 原子替换槽位"]
    Backup --> World
    CheckCommit -->|否| World
    Rollback["RestoreBackupAsync(slot, backupKey)"] -. "恢复历史备份字节" .-> Exists
```

- 使用 `ExistsAsync(slot)` 判断是否展示“继续游戏”入口。
- 对可直接读取的槽位调用 `LoadAsync(slot)`；若检测到需要迁移或修复，将抛出携带候选结果的 `SavePreparationRequiredException<TSaveData>`。
- 也可以直接调用 `PrepareLoadAsync(slot)` 获取不可变的 `PreparedSave<TSaveData>`，零副作用地查看 `Issues`、`MigrationPath`、`RequiresConfirmation` 与 `RequiresCommit`。
- 当 `RequiresConfirmation` 为 `true`（降级、有损转换或内容修复）时，必须先获得玩家明确确认。
- 当 `RequiresCommit` 为 `true` 时，调用 `CommitPreparedAsync(slot, prepared)`：仓库会校验源指纹未被外部改动、保留原始字节的无损备份，再原子替换槽位；成功后再用 `SaveCommitResult<TSaveData>` 返回的数据恢复游戏世界。
- 需要回滚时，调用 `RestoreBackupAsync` 恢复选定备份，然后按正常流程重新加载该槽位。

## 模组存档 {#mod-data}

<span id="模组数据"></span>

为需要随存档持久化数据的活跃代码模组配置 `ModSavePolicy`：

1. 开新档时调用 `saveRepository.CreateModState()` 创建空的 `ModSaveSession` 草稿。
2. 继续游戏时，从 `PreparedSave<TSaveData>` 取出 `prepared.ModState`；当前未启用模组的不透明数据块会被自动保留，而不会被静默清除。
3. 为每个启用模组分配独立的 `ModSaveScope`，防止模组互相覆盖数据块。
4. 存盘时调用 `SaveDocumentAsync(slot, data, modState)`，将游戏主数据与模组草稿作为一个原子文档写入槽位。

## 核心 API 与契约

| 类型 | 命名空间 | 职责 | 线程与所有权 |
| --- | --- | --- | --- |
| `VersionedDocumentStore<T>` | `GFramework.Game.Data` | 带 SHA-256 指纹守卫、可选后台 `OffloadSerialization` 与显式编解码的单文件读写删 | 同 `(IStorage, key)` 共享进程内按键锁；调用方持有 `IStorage` |
| `GuardedDocumentSlot<T>` | `GFramework.Game.Data` | 有状态单槽包装，自动维护 `Observed` 指纹状态 | 在宿主线程串行调用；`Dispose()` 仅关闭存储访问句柄 |
| `SaveCatalogStore<TEntry, TPayload>` | `GFramework.Game.Data` | 基于版本化文档的多槽位目录索引与载荷事务管理 | 强制槽位载荷键唯一，失败时自动回滚目录与旧载荷快照 |
| `GuardedSaveWorkflow<TProfile, TCheckpoint>` | `GFramework.Game.Data` | 主档案 + 局内断点合并自动保存与代际受保护双阶段结算 | 支持高频合并排空、结算校验与挂起断点补偿清理 |
| `SaveRepository<TSaveData>` | `GFramework.Game.Data` | 多槽位版本化存档、迁移图、内容修复与无损备份 | 按槽位异步串行化；一个存档根目录对应单一仓库 |
| `JsonSaveDocumentCodec` | `GFramework.Game.Data` | 严格 UTF-8 JSON 信封与 DTO 编解码器，支持注入 `IJsonTypeInfoResolver` / `JsonSerializerOptions` | 选项冻结后无状态且线程安全；NativeAOT / 裁剪构建请传入 `JsonSerializerContext` |
| `PreparedSave<TSaveData>` | `GFramework.Game.Data` | 不可变审批候选，包含原始指纹、`Issues`、`MigrationPath` 与 `ModState` | 读取 `Data` 返回独立克隆；提交时仅写入内部已验字节 |
| `UnifiedSettingsDataRepository` | `GFramework.Game.Data` | 将多个 `ISettingsData` 分区合并存储于单个文件，支持 `LatchReadOnlyOnCorruptLoad` | 配合 `SettingsModel<TRepository>` 使用 |

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "实现存档教程", "description": "从零搭建多槽位存档、备份与读档流程。", "href": "/tutorials/save-system", "badge": "教程"},
  {"title": "双向迁移教程", "description": "构建支持升级、降级与有损确认的存档迁移图。", "href": "/tutorials/data-migration", "badge": "教程"},
  {"title": "文件存储", "description": "了解 FileStorage、InMemoryStorage、IStorageBackup 与原子替换语义。", "href": "/game/storage", "badge": "存储"},
  {"title": "玩家设置", "description": "管理 AudioSettings、GraphicsSettings 与高频修改的合并落盘。", "href": "/game/setting", "badge": "设置"}
]' />
